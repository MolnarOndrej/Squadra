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

        // The part of the hush in which it falls. For the rest of it everything is dark and still.
        const double HushFalls = 0.45;

        // How long the hull takes to turn to light: at the jump it is nothing else.
        const double Kindling = WarpTiming.DrawsAhead;

        // A Dart that has arrived burns its engine once its hull has cooled, for a while and not at full.
        const double Lights = 0.75;
        const double LightsUp = 0.3;
        const double Burns = 0.45;

        readonly WarpTiming timing;
        readonly WarpWay way;
        readonly double cruise;

        /// <param name="cruise">
        /// How hard the engine burns on its way, before the Dart leaves and after it has arrived: from 0, for one that
        /// drifts, to 1.
        /// </param>
        public WarpJump(WarpTiming timing, WarpWay way, double cruise = 0.0)
        {
            this.timing = timing;
            this.way = way;
            this.cruise = Math.Clamp(cruise, 0.0, 1.0);
        }

        /// <param name="since">Seconds since this Dart's jump, negative before it.</param>
        public WarpMoment At(double since)
        {
            double before = timing.Before(way);
            bool shown = since > -before && since < timing.Wake;
            double gather = since < 0.0 ? Ease((since + before) / (before - timing.Hush)) : 0.0;
            double hush = since < 0.0 ? Ease((since + timing.Hush) / (HushFalls * timing.Hush)) : 0.0;
            return way == WarpWay.Leaving ? Leaving(since, gather, hush, shown) : Arriving(since, gather, hush, shown);
        }

        WarpMoment Leaving(double since, double gather, double hush, bool shown)
        {
            double share = (since + timing.Gather) / timing.Gather;
            double flame = Math.Max(cruise, Ease((share - FlameOpens) / (FlameFull - FlameOpens))) * (1.0 - hush);
            double light = Ease((since + WarpTiming.DrawsAhead) / Kindling);
            bool hull = since < 0.0;
            return new WarpMoment(way, since, (float)gather, (float)hush, since < 0.0 ? (float)flame : 0f, (float)light, hull, shown);
        }

        // The other way round: it comes as light, and turns back into a hull that still glows for a while.
        WarpMoment Arriving(double since, double gather, double hush, bool shown)
        {
            double whole = WarpTiming.DrawsAhead;
            double light = since < whole ? 1.0 : 1.0 - Ease((since - whole) / timing.Cool);
            double dims = Lights + LightsUp;
            double dimmed = Ease((since - dims) / Math.Max(timing.Wake - dims, 0.01));
            double flame = Ease((since - Lights) / LightsUp) * (Math.Max(Burns, cruise) * (1.0 - dimmed) + cruise * dimmed);
            return new WarpMoment(way, since, (float)gather, (float)hush, (float)flame, (float)light, since >= whole, shown);
        }

        // Smoothly from 0 to 1, and no further.
        static double Ease(double share)
        {
            double x = Math.Clamp(share, 0.0, 1.0);
            return x * x * (3.0 - 2.0 * x);
        }
    }
}
