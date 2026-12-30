using System;

namespace Squadra.Warp
{
    /// <summary>
    /// The course of one Dart's warp, worked out from the time alone, so that it can be slowed, held, played from any moment
    /// or run backward. The shaders show what this says; how the light itself moves is theirs.
    /// </summary>
    public readonly struct WarpJump
    {
        // The engine is wide open well before the jump, and cut as everything draws tight.
        const double FlameOpens = 0.12;
        const double FlameFull = 0.55;

        // How long the hull takes to turn to light once it is drawn out.
        const double Kindling = 0.1;

        readonly WarpTiming timing;
        readonly WarpWay way;

        public WarpJump(WarpTiming timing, WarpWay way)
        {
            this.timing = timing;
            this.way = way;
        }

        /// <param name="since">Seconds since this Dart's jump, negative before it.</param>
        public WarpMoment At(double since)
        {
            double before = timing.Before(way);
            bool shown = since > -before && since < timing.Wake;
            double gather = since < 0.0 ? Ease((since + before) / (before - 0.5 * timing.Hush)) : 0.0;
            double hush = since < 0.0 ? Ease((since + timing.Hush) / timing.Hush) : 0.0;
            return way == WarpWay.Leaving ? Leaving(since, gather, hush, shown) : Arriving(since, gather, hush, shown);
        }

        WarpMoment Leaving(double since, double gather, double hush, bool shown)
        {
            double share = (since + timing.Gather) / timing.Gather;
            double flame = Ease((share - FlameOpens) / (FlameFull - FlameOpens)) * (1.0 - hush);
            double light = Ease((since + WarpTiming.DrawsAhead) / Kindling);
            bool hull = since < Kindling - WarpTiming.DrawsAhead;
            return new WarpMoment(way, since, (float)gather, (float)hush, since < 0.0 ? (float)flame : 0f, (float)light, hull, shown);
        }

        // The other way round: it comes as light, and turns back into a hull that still glows for a while.
        WarpMoment Arriving(double since, double gather, double hush, bool shown)
        {
            double whole = WarpTiming.DrawsAhead;
            double light = since < whole ? 1.0 : 1.0 - Ease((since - whole) / timing.Cool);
            return new WarpMoment(way, since, (float)gather, (float)hush, 0f, (float)light, since >= whole, shown);
        }

        // Smoothly from 0 to 1, and no further.
        static double Ease(double share)
        {
            double x = Math.Clamp(share, 0.0, 1.0);
            return x * x * (3.0 - 2.0 * x);
        }
    }
}
