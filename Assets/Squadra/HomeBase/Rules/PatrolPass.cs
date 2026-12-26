using System;
using System.Numerics;

namespace Squadra.HomeBase
{
    /// <summary>
    /// A squadron coasting past the base in echelon, its engines dark. Its leader flies the way; each of the others keeps
    /// its place behind, beside and a step above the one ahead, so that they lie wing to wing in the bend, and repeats the
    /// leader's lean and bursts a moment after that one, so an even wave runs back through the formation. No Dart does
    /// anything of its own. Worked out from the time alone.
    /// </summary>
    public sealed class PatrolPass
    {
        // A Dart grows out of a speck, and shrinks into one, over this part of its way at either end.
        const double Growing = 2.5;

        readonly SquadronWay way;
        readonly double speed;
        readonly double behind;
        readonly double beside;
        readonly double above;
        readonly double cascade;
        readonly double bank;

        /// <param name="count">How many Darts.</param>
        /// <param name="speed">Units a second, the same all the way.</param>
        /// <param name="behind">How far each flies behind the one ahead.</param>
        /// <param name="beside">How far to the outside of the bend.</param>
        /// <param name="above">And how far above it.</param>
        /// <param name="cascade">Seconds after which each repeats what the one ahead does.</param>
        /// <param name="bank">How far they lean into the bend, in degrees.</param>
        public PatrolPass(SquadronWay way, int count, float speed, float behind, float beside, float above, float cascade,
            float bank)
        {
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            if (!(speed > 0f)) throw new ArgumentOutOfRangeException(nameof(speed));
            if (behind < 0f) throw new ArgumentOutOfRangeException(nameof(behind));
            if (cascade < 0f) throw new ArgumentOutOfRangeException(nameof(cascade));

            this.way = way ?? throw new ArgumentNullException(nameof(way));
            Count = count;
            this.speed = speed;
            this.behind = behind;
            this.beside = beside * -way.Side;
            this.above = above;
            this.cascade = cascade;
            this.bank = bank * Math.PI / 180.0;
        }

        public int Count { get; }

        /// <summary>From the first Dart's coming to the last one's being gone.</summary>
        public float Seconds => (float)((way.Length + (Count - 1) * behind) / speed);

        /// <param name="dart">0 for the leader.</param>
        /// <param name="seconds">Since the squadron came.</param>
        public SquadronDart At(int dart, double seconds)
        {
            if (dart < 0 || dart >= Count) throw new ArgumentOutOfRangeException(nameof(dart));

            double flown = speed * seconds - behind * dart;
            double size = Math.Min(Math.Min(flown, way.Length - flown) / Growing, 1.0);
            if (size <= 0.0) return default;

            // It leans as the leader did a moment ago, wherever this one is by now.
            way.Lie(flown, speed * (seconds - cascade * dart), bank, out Vector3 point, out Vector3 right, out Quaternion attitude,
                out float lift, out float roll);
            Vector3 place = point + right * (float)(beside * dart) + Vector3.UnitY * (float)(above * dart);
            return new SquadronDart(place, attitude, (float)(size * size * (3.0 - 2.0 * size)), lift: lift, roll: roll);
        }
    }
}
