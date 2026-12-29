using System;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// The way the two sides of a battle fly: two loops side by side along its front that cross in the middle, as one
    /// flight flies them. The defenders always charge outwards through the crossing and the attackers inwards, by turns
    /// on the one branch and the other. So they meet head-on, and every flight breaks to the left after one charge and to
    /// the right after the next. The loops slowly turn about the crossing, so that nobody flies its own old line again.
    /// Distances count from the middle of the first charge, which begins with a straight run in from wherever a flight
    /// comes.
    /// </summary>
    public readonly struct BattleLoops
    {
        /// <summary>How much faster than the mean speed they charge, and slower they fly at the far end of a loop.</summary>
        public const float Rush = 0.12f;

        /// <summary>
        /// How far beside each other the two sides fly in the loops, and how near they come where they charge: there each
        /// has its nose on the other.
        /// </summary>
        public const float Apart = 0.28f;
        public const float Near = 0.2f;

        // How far beyond the straight middle of a branch they draw near and apart again.
        const float Eases = 0.7f;

        // How far each branch leans over from the way out, in radians: wide enough apart that two of a side who follow each
        // other are clear of each other, and flat enough that the loops turn no sharper than they have to.
        const float Leans = MathF.PI / 6f;
        static readonly float Across = MathF.Sin(Leans);
        static readonly float Out = MathF.Cos(Leans);

        // How far the loops turn to either side in all, at which part of a swing they are as the battle begins, and how
        // much of one passes in a second. While a battle usually lasts they turn the same way all the time.
        const float SwingsBy = 0.42f;
        const float SwingBegins = -0.78f;
        const float PerSecond = 0.25f;

        readonly Vector2 outward;
        readonly float half;
        readonly float starts;
        readonly float line;
        readonly float swings;
        readonly bool mirrored;

        /// <summary>Where the branches cross: the middle of every charge.</summary>
        public Vector2 Middle { get; }

        /// <summary>The way out from the world, half way between the two branches, as they were laid out.</summary>
        public Vector2 Outward => outward;

        /// <summary>The radius of the loops.</summary>
        public float Radius { get; }

        /// <summary>The mean speed.</summary>
        public float Speed { get; }

        /// <summary>Half the length of the straight middle of a branch.</summary>
        public float Half => half;

        /// <summary>Once round both loops.</summary>
        public float Lap => 4f * half + 4f * (MathF.PI - Leans) * Radius;

        public float LapSeconds => Lap / Speed;

        /// <param name="middle">Where the branches cross.</param>
        /// <param name="outward">The way out from the world, of length 1.</param>
        /// <param name="radius">The radius of the loops.</param>
        /// <param name="speed">The mean speed.</param>
        /// <param name="toLeft">Whether they turn to the left at first, seen from above.</param>
        public BattleLoops(Vector2 middle, Vector2 outward, float radius, float speed, bool toLeft) : this()
        {
            Middle = middle;
            Radius = radius;
            Speed = speed;
            half = radius * Across / Out;
            swings = toLeft ? SwingsBy : -SwingsBy;
            this.outward = outward;
        }

        BattleLoops(in BattleLoops loops, float starts, bool mirrored, float line)
        {
            this = loops;
            this.starts = starts;
            this.mirrored = mirrored;
            this.line = line;
        }

        /// <summary>The same loops as one flight flies them.</summary>
        /// <param name="starts">When it is at the middle of its first charge, in seconds since the battle began.</param>
        /// <param name="mirrored">Whether it makes that charge on the branch that leans to the left of the way out.</param>
        /// <param name="line">How far to its left it keeps all the way, so that not all of a side fly on one rail.</param>
        public BattleLoops For(float starts, bool mirrored, float line = 0f) => new BattleLoops(this, starts, mirrored, line);

        /// <summary>Where a flight of a side is, and the way it flies there.</summary>
        public void At(float distance, bool defends, out Vector2 position, out Vector2 ahead)
        {
            // Seen with x to the right of the way out, and y outwards. Each half of a lap is the other one in a mirror, and
            // the attackers fly the way of the defenders backwards.
            float off = distance;
            bool flipped = mirrored;
            if (distance >= -half)
            {
                float charges = MathF.Floor(2f * distance / Lap + 0.5f);
                off -= 0.5f * Lap * charges;
                flipped ^= ((int)charges & 1) != 0;
            }
            float to = defends ? 1f : -1f, far = MathF.Abs(off);
            float x, y, wayX = Across, wayY = Out;
            if (far <= half || distance < -half)
            {
                x = off * Across;
                y = off * Out;
            }
            else
            {
                float round = MathF.PI - Leans - (far - half) / Radius;
                wayX = MathF.Sin(round);
                wayY = -MathF.Cos(round);
                float side = MathF.Sign(off);
                x = side * (Radius / Out - Radius * wayY);
                y = side * Radius * wayX;
            }
            x *= flipped ? -to : to;
            y *= to;
            wayX *= flipped ? -to : to;
            wayY *= to;

            // Everyone keeps to its own right, and less so where it charges.
            const float Nearer = 0.5f * (Apart - Near);
            float ease = half + Eases, aside = 0.5f * Apart - line, leans = 0f;
            if (far < ease)
            {
                float share = off / ease, rest = 1f - share * share;
                aside -= Nearer * rest * rest;
                leans = 4f * Nearer / ease * share * rest;
            }
            x += aside * wayY;
            y -= aside * wayX;
            float aheadX = wayX + leans * wayY, aheadY = wayY - leans * wayX;

            float swing = SwingBegins + PerSecond * (starts + distance / Speed);
            float turned = swings * MathF.Sin(swing), turns = swings * PerSecond / Speed * MathF.Cos(swing);
            aheadX -= turns * y;
            aheadY += turns * x;
            float cos = MathF.Cos(turned), sin = MathF.Sin(turned);
            var up = new Vector2(cos * outward.X - sin * outward.Y, sin * outward.X + cos * outward.Y);
            var right = new Vector2(up.Y, -up.X);
            position = Middle + x * right + y * up;
            ahead = Vector2.Normalize(aheadX * right + aheadY * up);
        }

        /// <summary>How far along it a flight is some time after the middle of its first charge.</summary>
        public float Along(float seconds)
        {
            float swing = 4f * MathF.PI / LapSeconds;
            return Speed * seconds + Rush / swing * MathF.Sin(swing * seconds);
        }

        /// <summary>When it is that far along: the other way round.</summary>
        public float After(float distance)
        {
            float seconds = distance / Speed;
            for (int i = 0; i < 4; i++) seconds -= (Along(seconds) - distance) / SpeedAfter(seconds);
            return seconds;
        }

        /// <summary>How fast it flies there.</summary>
        public float SpeedAfter(float seconds) => Speed + Rush * MathF.Cos(4f * MathF.PI / LapSeconds * seconds);
    }
}
