using System;

namespace Squadra.HomeBase
{
    /// <summary>
    /// How a builder drone gets from one place to another without anybody feeling a jolt: it sets off and stops with no
    /// jump in its push, longest under way where the way is longest.
    /// </summary>
    public static class GentleFlight
    {
        const float LeastSeconds = 0.9f;
        const float UnitsPerSecond = 0.62f;

        public static float SecondsFor(float distance) => LeastSeconds + Math.Max(distance, 0f) / UnitsPerSecond;

        /// <param name="share">How much of its time has gone, from 0 to 1.</param>
        /// <param name="push">How hard it is pushed ahead there, from 1 as it sets off to -1 as it brakes.</param>
        /// <returns>How much of its way it has gone, from 0 to 1.</returns>
        public static float At(float share, out float push)
        {
            float t = Math.Min(Math.Max(share, 0f), 1f);
            // The hardest push, at a bit over a fifth of the time, is 10 / sqrt(3).
            push = t * (1f - t) * (1f - 2f * t) * 60f * 0.17320508f;
            return t * t * t * (10f + t * (6f * t - 15f));
        }
    }
}
