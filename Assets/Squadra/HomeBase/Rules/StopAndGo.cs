using System;

namespace Squadra.HomeBase
{
    /// <summary>
    /// The timetable of whatever goes from stop to stop, the tram as well as somebody on foot: it sets off gently, comes
    /// to a halt as gently, and waits. Worked out from the time alone, so everything on one timetable keeps its distance
    /// for ever.
    /// </summary>
    public readonly struct StopAndGo
    {
        readonly double ride;
        readonly double wait;

        /// <param name="rideSeconds">From one stop to the next.</param>
        /// <param name="waitSeconds">At every stop.</param>
        public StopAndGo(float rideSeconds, float waitSeconds)
        {
            if (rideSeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(rideSeconds));
            if (waitSeconds < 0f) throw new ArgumentOutOfRangeException(nameof(waitSeconds));

            ride = rideSeconds;
            wait = waitSeconds;
        }

        /// <summary>
        /// Where it is on a line of <paramref name="stops"/> stops that starts over after the last: a whole number while
        /// it waits, and never <paramref name="stops"/> itself.
        /// </summary>
        public float At(double seconds, int stops)
        {
            double legs = Math.Max(seconds, 0.0) / (ride + wait);
            double leg = Math.Floor(legs);
            double gone = Math.Min((legs - leg) * (ride + wait) / ride, 1.0);
            double at = leg % stops + gone * gone * (3.0 - 2.0 * gone);
            return at >= stops ? 0f : (float)at;
        }
    }
}
