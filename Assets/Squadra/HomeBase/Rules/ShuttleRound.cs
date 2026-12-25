using System;

namespace Squadra.HomeBase
{
    /// <summary>The timetable of a shuttle that keeps coming to the same pad.</summary>
    public readonly struct ShuttleRound
    {
        readonly double away;
        readonly double fly;
        readonly double hover;
        readonly double stand;

        /// <param name="awaySeconds">Out of sight between two visits.</param>
        /// <param name="flySeconds">In to the pad, and as long out again.</param>
        /// <param name="hoverSeconds">Down onto the pad, and as long up again.</param>
        /// <param name="standSeconds">On the pad.</param>
        public ShuttleRound(float awaySeconds, float flySeconds, float hoverSeconds, float standSeconds)
        {
            if (awaySeconds < 0f) throw new ArgumentOutOfRangeException(nameof(awaySeconds));
            if (flySeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(flySeconds));
            if (hoverSeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(hoverSeconds));
            if (standSeconds < 0f) throw new ArgumentOutOfRangeException(nameof(standSeconds));

            away = awaySeconds;
            fly = flySeconds;
            hover = hoverSeconds;
            stand = standSeconds;
        }

        public float Length => (float)(away + 2.0 * (fly + hover) + stand);

        /// <summary>How far into the round it touches down.</summary>
        public double LandsAt => away + fly + hover;

        /// <summary>What it does at a time, and how far it has got with that, from 0 to 1.</summary>
        public ShuttleState At(double seconds, out float share)
        {
            double left = seconds % Length;
            if (left < 0.0) left += Length;

            if (Within(ref left, away, out share)) return ShuttleState.Away;
            if (Within(ref left, fly, out share)) return ShuttleState.Coming;
            if (Within(ref left, hover, out share)) return ShuttleState.Landing;
            if (Within(ref left, stand, out share)) return ShuttleState.Standing;
            if (Within(ref left, hover, out share)) return ShuttleState.Lifting;

            share = (float)Math.Min(left / fly, 1.0);
            return ShuttleState.Leaving;
        }

        static bool Within(ref double left, double length, out float share)
        {
            share = length > 0.0 ? (float)(left / length) : 1f;
            if (left < length) return true;

            left -= length;
            return false;
        }
    }
}
