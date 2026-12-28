using System;
using System.Numerics;

namespace Squadra.HomeBase
{
    /// <summary>
    /// The way a squadron coasts: straight on, one long gentle bend, and straight on again. It is given by three points,
    /// where it starts, the corner the bend cuts, and where it ends. The bend sets in and lets go as gradually as a Dart
    /// leans into it, so nothing about the way ever jumps. Worked out once; asking for a point allocates nothing.
    /// </summary>
    public sealed class SquadronWay
    {
        const int Steps = 256;

        readonly Vector3 start;
        readonly Vector3 ahead;
        readonly Vector3 aside;
        readonly Vector3 after;
        readonly NozzleMove lean;
        readonly double straight;
        readonly double bend;
        readonly double turning;
        readonly double full;
        // The bend itself from its beginning, for a length of 1: how far on, how far aside, and how much it has turned.
        readonly double[] on = new double[Steps + 1];
        readonly double[] off = new double[Steps + 1];
        readonly double[] turned = new double[Steps + 1];

        /// <param name="bend">The length of the bend; less where the three points lie too close for it.</param>
        /// <param name="lean">How long it takes the bend to set in, and to let go.</param>
        /// <param name="burst">The part of that at either end of it in which the nozzles fire.</param>
        public SquadronWay(Vector3 from, Vector3 corner, Vector3 to, float bend, float lean, float burst)
        {
            float first = Vector3.Distance(from, corner);
            float last = Vector3.Distance(corner, to);
            if (!(first > 0f) || !(last > 0f)) throw new ArgumentException("The three points of a way lie apart.");
            if (!(bend > 0f)) throw new ArgumentOutOfRangeException(nameof(bend));

            start = from;
            ahead = (corner - from) / first;
            Vector3 beyond = (to - corner) / last;
            float along = Vector3.Dot(ahead, beyond);
            Vector3 across = beyond - ahead * along;
            if (along < -0.9f) throw new ArgumentException("A way can't turn back on itself.", nameof(to));

            turning = Math.Atan2(across.Length(), along);
            aside = across.Length() > 1e-6f ? Vector3.Normalize(across) : Vector3.Zero;
            Side = Math.Sign(ahead.Z * beyond.X - ahead.X * beyond.Z);

            this.bend = bend;
            this.lean = Lean(bend, lean, burst);
            double reach = LayBend();
            double most = Math.Min(first, last) / reach;
            if (bend > most)
            {
                // A shorter bend leans over less of it, so it is laid again.
                this.bend = most * 0.98;
                this.lean = Lean((float)this.bend, lean, burst);
                reach = LayBend();
            }

            full = 1.0 / Shape(0.5 * this.bend);
            straight = first - reach * this.bend;
            Length = (float)(first + last + (1.0 - 2.0 * reach) * this.bend);
            after = start + ahead * (float)(straight + on[Steps] * this.bend) + aside * (float)(off[Steps] * this.bend);
        }

        public float Length { get; }

        /// <summary>1 for a bend to the right, -1 for one to the left.</summary>
        public int Side { get; }

        public float BendStart => (float)straight;

        public float BendEnd => (float)(straight + bend);

        /// <param name="distance">How far along; before the start and past the end it goes straight on.</param>
        /// <param name="way">Which way it goes there, one unit long.</param>
        public void At(double distance, out Vector3 point, out Vector3 way)
        {
            double at = distance - straight;
            if (at <= 0.0)
            {
                point = start + ahead * (float)distance;
                way = ahead;
                return;
            }

            if (at >= bend)
            {
                way = Way(turning);
                point = after + way * (float)(at - bend);
                return;
            }

            double step = at / bend * Steps;
            int i = Math.Min((int)step, Steps - 1);
            double share = step - i;
            way = Way(turned[i] + (turned[i + 1] - turned[i]) * share);
            // Between two points it follows the directions at both, so that it bends there too.
            double a = share * share * (3.0 - 2.0 * share);
            double b = share * (1.0 - share) * (1.0 - share) / Steps;
            double c = share * share * (share - 1.0) / Steps;
            double x = on[i] + (on[i + 1] - on[i]) * a + Math.Cos(turned[i]) * b + Math.Cos(turned[i + 1]) * c;
            double y = off[i] + (off[i + 1] - off[i]) * a + Math.Sin(turned[i]) * b + Math.Sin(turned[i + 1]) * c;
            point = start + ahead * (float)(straight + x * bend) + aside * (float)(y * bend);
        }

        /// <summary>How sharply it bends there, from 0 on the straights to 1 in the middle of the bend.</summary>
        public double BendAt(double distance) => Shape(distance - straight) * full;

        /// <summary>
        /// How hard the nozzles lean a Dart there: 1 as they set it leaning into the bend, -1 as they stop that, and the
        /// other way round where the bend ends.
        /// </summary>
        public double LeaningAt(double distance)
        {
            double at = distance - straight;
            return lean.PushAt(at) - lean.PushAt(at - (bend - lean.Seconds));
        }

        /// <summary>
        /// How a Dart lies on the way at a distance, its nose the way it goes, leaning into the bend as far as one does at
        /// <paramref name="leaningAt"/>, and what its nozzles do for that. They lean by those at the wings. As the bend
        /// begins all three push up into it, and as it ends down, out of it.
        /// </summary>
        /// <param name="leaningAt">Another distance than the first for a Dart that leans with its leader.</param>
        /// <param name="bank">How far it leans in the middle of the bend, in radians.</param>
        /// <param name="right">Level, to the right of the way.</param>
        public void Lie(double distance, double leaningAt, double bank, out Vector3 point, out Vector3 right, out Quaternion attitude,
            out float lift, out float roll)
        {
            At(distance, out point, out Vector3 nose);
            right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, nose));
            attitude = Attitudes.Of(Attitudes.HeadingOf(nose), Attitudes.ClimbOf(nose), bank * Side * BendAt(leaningAt));
            double leaning = LeaningAt(leaningAt);
            double begins = leaningAt < 0.5 * (BendStart + BendEnd) ? 1.0 : -1.0;
            lift = (float)(begins * Math.Max(0.0, begins * leaning));
            roll = (float)(-Side * leaning);
        }

        double Shape(double at) => lean.At(at) - lean.At(at - (bend - lean.Seconds));

        static NozzleMove Lean(float bend, float lean, float burst)
        {
            float over = Math.Min(lean, 0.5f * bend);
            return new NozzleMove(over, Math.Min(burst, 0.5f * over));
        }

        // Adds the bend up in small steps, and gives how far before the corner it begins, for a length of 1.
        double LayBend()
        {
            double sum = 0.0;
            for (int i = 0; i < Steps; i++) sum += Sharpness(i);
            for (int i = 0; i < Steps; i++)
            {
                double from = turned[i];
                double by = turning * Sharpness(i) / sum;
                turned[i + 1] = from + by;
                on[i + 1] = on[i] + (Math.Cos(from) + 4.0 * Math.Cos(from + 0.5 * by) + Math.Cos(from + by)) / (6.0 * Steps);
                off[i + 1] = off[i] + (Math.Sin(from) + 4.0 * Math.Sin(from + 0.5 * by) + Math.Sin(from + by)) / (6.0 * Steps);
            }

            // Both ends lie as far from the corner, since the bend is the same from either side.
            return Math.Sqrt(on[Steps] * on[Steps] + off[Steps] * off[Steps]) / (2.0 * Math.Cos(0.5 * turning));
        }

        double Sharpness(int step) => Shape((step + 0.5) / Steps * bend);

        Vector3 Way(double angle) => ahead * (float)Math.Cos(angle) + aside * (float)Math.Sin(angle);
    }
}
