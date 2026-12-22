using System;

namespace Squadra.Training
{
    /// <summary>
    /// Whether the base lets the player take out a Dart for one training. Failing it grounds them from that training
    /// alone: no new run of it starts before the wait is over, and then another Dart is theirs to fly. Each training
    /// keeps a wait of its own, so the others stay open. It is told the time, in seconds of a clock of its owner's that
    /// neither stands still nor turns back, so the wait goes on whatever the player does meanwhile. A player who has not
    /// failed yet may fly.
    /// </summary>
    public sealed class Grounding
    {
        // Subtracting two clock times can come out a hair over a whole second, which must not count as one more.
        const double Rounding = 1e-6;

        double length;
        double endsAt = double.NegativeInfinity;

        /// <summary>The player has failed at <paramref name="now"/> and is grounded for <paramref name="seconds"/>.</summary>
        public void Begin(double now, double seconds)
        {
            length = Math.Max(0d, seconds);
            endsAt = now + length;
        }

        /// <summary>
        /// The whole seconds left at <paramref name="now"/>, a started one counting as whole: 0 once the player may fly,
        /// and not before.
        /// </summary>
        public int SecondsLeft(double now)
        {
            double left = endsAt - now - Rounding;
            return left > 0d ? (int)Math.Ceiling(left) : 0;
        }

        /// <summary>How much of the wait has passed at <paramref name="now"/>, from 0 to 1.</summary>
        public double Passed(double now)
        {
            if (SecondsLeft(now) == 0) return 1d;

            return Math.Min(1d, Math.Max(0d, 1d - (endsAt - now) / length));
        }
    }
}
