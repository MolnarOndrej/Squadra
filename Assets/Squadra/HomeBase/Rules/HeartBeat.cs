using System;

namespace Squadra.HomeBase
{
    /// <summary>
    /// The timetable of the base's heart, the reactor under the citadel: a slow swell of light runs down it, then out along
    /// the roads to the platforms, and the base rests until the next one. Always the same, like breath.
    /// </summary>
    public readonly struct HeartBeat
    {
        // The light on the roads keeps its full strength for this share of its way.
        const double FullUntil = 0.55;

        readonly double every;
        readonly double down;
        readonly double speed;
        readonly double reach;

        /// <param name="everySeconds">From one beat to the next; longer where the beat itself takes longer.</param>
        /// <param name="downSeconds">How long the light takes down the heart.</param>
        /// <param name="speed">On the roads, in units a second.</param>
        /// <param name="reach">How far the roads carry it, in units.</param>
        public HeartBeat(float everySeconds, float downSeconds, float speed, float reach)
        {
            if (!(downSeconds > 0f)) throw new ArgumentOutOfRangeException(nameof(downSeconds));
            if (!(speed > 0f)) throw new ArgumentOutOfRangeException(nameof(speed));
            if (!(reach > 0f)) throw new ArgumentOutOfRangeException(nameof(reach));

            down = downSeconds;
            this.speed = speed;
            this.reach = reach;
            every = Math.Max(everySeconds, down + this.reach / this.speed);
        }

        /// <summary>From one beat to the next.</summary>
        public double Seconds => every;

        /// <summary>Where the light of a moment is. Before 0 the heart rests.</summary>
        /// <param name="sunk">How far down the heart it has got, from 0 to 1. It stays at 1 while it is on the roads.</param>
        /// <param name="swell">How strongly the heart itself glows with it, from 0 to 1.</param>
        /// <param name="front">How far out on the roads it has got, in units.</param>
        /// <param name="strength">How strong it is there, from 0 to 1.</param>
        public void At(double seconds, out float sunk, out float swell, out float front, out float strength)
        {
            sunk = swell = front = strength = 0f;
            if (seconds < 0.0) return;

            double at = seconds % every;
            double share = at / down;
            sunk = (float)Math.Min(share, 1.0);
            // Up as it sinks, and out again within as long.
            swell = (float)(share < 1.0 ? Smooth(share) : 1.0 - Smooth(Math.Min(share - 1.0, 1.0)));
            double gone = (at - down) * speed;
            if (gone <= 0.0 || gone >= reach) return;

            front = (float)gone;
            strength = (float)(1.0 - Smooth(Math.Max(gone / reach - FullUntil, 0.0) / (1.0 - FullUntil)));
        }

        static double Smooth(double share) => share * share * (3.0 - 2.0 * share);
    }
}
