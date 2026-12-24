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
        /// <summary>The radius of its bends.</summary>
        public const float Radius = 0.66f;

        /// <summary>The mean speed, and how much faster than that they charge and slower they wheel.</summary>
        public const float Speed = 1.95f;
        public const float Rush = 0.2f;

        /// <summary>How far the two sides pass beside each other.</summary>
        public const float Apart = 0.3f;

        readonly Vector2 middle;
        readonly Vector2 outward;
        readonly Vector2 flank;

        /// <summary>Half the length of its straights.</summary>
        public float Half { get; }

        public float Lap => 4f * Half + 2f * MathF.PI * Radius;

        public float LapSeconds => Lap / Speed;

        /// <param name="middle">The middle of the first charge.</param>
        /// <param name="outward">The way the defenders charge, of length 1.</param>
        /// <param name="half">Half the length of its straights.</param>
        /// <param name="toLeft">Whether the defenders wheel to their left. The others wheel to the same flank.</param>
        public BattleOval(Vector2 middle, Vector2 outward, float half, bool toLeft)
        {
            Half = half;
            this.middle = middle;
            this.outward = outward;
            flank = toLeft ? new Vector2(-outward.Y, outward.X) : new Vector2(outward.Y, -outward.X);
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
            y += defends ? -0.5f * Apart : 0.5f * Apart;
            position = middle + x * forward + y * flank;
            ahead = along * forward + across * flank;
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
