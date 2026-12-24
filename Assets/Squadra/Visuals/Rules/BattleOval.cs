using System;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// The oval two sides fly in a battle, in opposite directions: they charge at each other on one straight, wheel to
    /// the same flank and meet head-on again on the other. The one side's oval lies a little further out than the
    /// other's, so that they pass beside each other. Distances along it count from the middle of the first charge,
    /// which begins with a straight run in from wherever a flight comes.
    /// </summary>
    public readonly struct BattleOval
    {
        /// <summary>How much faster than the mean speed they charge, and slower they wheel.</summary>
        public const float Rush = 0.2f;

        /// <summary>
        /// How far beside each other the two sides fly in the bends, and how near they come where they charge: there each
        /// has its nose on the other.
        /// </summary>
        public const float Apart = 0.46f;
        public const float Near = 0.24f;

        // So far into the bends they draw near and apart again.
        const float Eases = 0.65f;

        // Wheeling, a side has to cross the lane on which the other one comes. It is through after this much to the side.
        const float Crossing = 0.45f;

        readonly Vector2 outward;
        readonly Vector2 flank;

        /// <summary>The middle of the first charge.</summary>
        public Vector2 Middle { get; }

        /// <summary>Half the length of its straights.</summary>
        public float Half { get; }

        /// <summary>The radius of its bends.</summary>
        public float Radius { get; }

        /// <summary>The mean speed.</summary>
        public float Speed { get; }

        public float Lap => 4f * Half + 2f * MathF.PI * Radius;

        public float LapSeconds => Lap / Speed;

        /// <summary>
        /// How long after a flight the next one is to follow. Those who follow each other like that wheel through the
        /// gaps between the enemies who still come at them: they cross their lane just between two of them.
        /// </summary>
        public float Follows { get; }

        /// <param name="middle">The middle of the first charge.</param>
        /// <param name="outward">The way the defenders charge, of length 1.</param>
        /// <param name="half">Half the length of its straights.</param>
        /// <param name="radius">The radius of its bends.</param>
        /// <param name="speed">The mean speed.</param>
        /// <param name="toLeft">Whether the defenders wheel to their left. The others wheel to the same flank.</param>
        /// <param name="follows">How long after a flight the next one is to follow, where that is not left to the oval.</param>
        public BattleOval(Vector2 middle, Vector2 outward, float half, float radius, float speed, bool toLeft, float follows = 0f)
        {
            Middle = middle;
            Half = half;
            Radius = radius;
            Speed = speed;
            this.outward = outward;
            flank = toLeft ? new Vector2(-outward.Y, outward.X) : new Vector2(outward.Y, -outward.X);
            Follows = follows;
            if (follows > 0f) return;
            float turned = MathF.Acos(MathF.Max(-1f, 1f - Crossing / radius));
            Follows = (After(half + radius * turned) + After(half + radius * MathF.Sin(turned))) / 2.5f;
        }

        /// <summary>Where a side is on the oval, and the way it flies there.</summary>
        public void At(float distance, bool defends, out Vector2 position, out Vector2 ahead)
        {
            Vector2 forward = defends ? outward : -outward;
            float x, y, along = 1f, across = 0f;
            float round = distance;
            if (round > Half) round -= Lap * MathF.Floor((round + Half) / Lap);
            if (round <= Half)
            {
                x = round;
                y = 0f;
            }
            else if (round <= Half + MathF.PI * Radius)
            {
                float turned = (round - Half) / Radius;
                along = MathF.Cos(turned);
                across = MathF.Sin(turned);
                x = Half + Radius * across;
                y = Radius * (1f - along);
            }
            else if (round <= 3f * Half + MathF.PI * Radius)
            {
                along = -1f;
                x = 2f * Half + MathF.PI * Radius - round;
                y = 2f * Radius;
            }
            else
            {
                float turned = (round - 3f * Half) / Radius;
                along = MathF.Cos(turned);
                across = MathF.Sin(turned);
                x = -Half + Radius * across;
                y = Radius * (1f - along);
            }
            // How far it is from the middle of the nearer straight.
            float off = round > 0.75f * Lap ? round - Lap : round > 0.25f * Lap ? round - 0.5f * Lap : round;
            float ease = Half + Eases, aside = 0.5f * Apart, leans = 0f;
            if (MathF.Abs(off) < ease)
            {
                float share = off / ease, rest = 1f - share * share;
                aside -= 0.5f * (Apart - Near) * rest * rest;
                leans = 2f * (Apart - Near) / ease * share * rest;
            }
            float to = defends ? -1f : 1f;
            position = Middle + x * forward + (y + to * aside) * flank;
            ahead = Vector2.Normalize(along * forward + (across + to * leans) * flank);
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
