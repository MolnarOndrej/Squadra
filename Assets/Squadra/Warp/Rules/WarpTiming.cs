using System;

namespace Squadra.Warp
{
    /// <summary>
    /// How long each part of a warp lasts, in seconds round the jump, which is the moment a Dart pierces space. Before it
    /// space gathers to a point ahead of the nose, and everything holds still for a blink, the hush. After it the light
    /// that is left behind fades.
    /// </summary>
    public readonly struct WarpTiming
    {
        /// <summary>
        /// How long before the jump the nose starts to be drawn out, and how long the whole Dart takes to be gone. The
        /// shaders draw it by the same numbers (<c>Warp.hlsl</c>).
        /// </summary>
        public const double DrawsAhead = 0.06;

        /// <inheritdoc cref="DrawsAhead"/>
        public const double DrawSeconds = 0.38;

        /// <param name="gather">From the first thread of light to the jump of a Dart that leaves.</param>
        /// <param name="herald">The same where one is about to arrive.</param>
        /// <param name="hush">The last part of either, when everything draws tight.</param>
        /// <param name="wake">From the jump until nothing is left to see.</param>
        /// <param name="cool">How long the hull of a Dart that has arrived takes to stop glowing.</param>
        public WarpTiming(double gather, double herald, double hush, double wake, double cool)
        {
            Gather = Positive(gather, nameof(gather));
            Herald = Positive(herald, nameof(herald));
            Hush = Positive(hush, nameof(hush));
            Wake = Positive(wake, nameof(wake));
            Cool = Positive(cool, nameof(cool));
            if (hush >= Math.Min(gather, herald)) throw new ArgumentOutOfRangeException(nameof(hush), hush, "The hush is the end of the gathering.");
            if (hush < DrawsAhead) throw new ArgumentOutOfRangeException(nameof(hush), hush, "The nose is drawn out as the hush ends.");
        }

        public double Gather { get; }
        public double Herald { get; }
        public double Hush { get; }
        public double Wake { get; }
        public double Cool { get; }

        /// <summary>How long before the jump the first light shows.</summary>
        public double Before(WarpWay way) => way == WarpWay.Leaving ? Gather : Herald;

        static double Positive(double value, string name)
        {
            if (!(value > 0.0) || double.IsInfinity(value))
                throw new ArgumentOutOfRangeException(name, value, "A time is a finite number greater than zero.");
            return value;
        }
    }
}
