using System;

namespace Squadra.HomeBase
{
    /// <summary>
    /// The timetable of a light that spreads from a point, fades as it gets far, and starts over after a pause: one pulse
    /// at a time, or a few in a row like the shots of a burst.
    /// </summary>
    public readonly struct PulseRound
    {
        // A pulse keeps its full strength for this share of its way.
        const float FullUntil = 0.7f;

        readonly float speed;
        readonly float reach;
        readonly double every;
        readonly int burst;

        /// <param name="speed">Units a second.</param>
        /// <param name="reach">How far a pulse gets, in units.</param>
        /// <param name="everySeconds">From one burst to the next; longer where the burst itself takes longer.</param>
        /// <param name="burst">How many pulses follow each other at once.</param>
        public PulseRound(float speed, float reach, float everySeconds, int burst)
        {
            if (speed <= 0f) throw new ArgumentOutOfRangeException(nameof(speed));
            if (reach <= 0f) throw new ArgumentOutOfRangeException(nameof(reach));
            if (burst < 1) throw new ArgumentOutOfRangeException(nameof(burst));

            this.speed = speed;
            this.reach = reach;
            this.burst = burst;
            every = Math.Max(everySeconds, burst * (reach / speed));
        }

        /// <summary>How long one pulse is on its way.</summary>
        public float PulseSeconds => reach / speed;

        /// <summary>How long all the pulses of one burst are on their way.</summary>
        public float BurstSeconds => burst * PulseSeconds;

        /// <summary>How long the burst of a moment still runs: 0 in the pause between two bursts.</summary>
        public float LeftAt(double seconds)
        {
            double at = Math.Max(seconds, 0.0);
            return (float)Math.Max(BurstSeconds - (at - Math.Floor(at / every) * every), 0.0);
        }

        /// <summary>How far the pulse of a moment has got, and how strong it is: 0 in the pause between two bursts.</summary>
        /// <returns>The number of that pulse, counted from the start.</returns>
        public int At(double seconds, out float front, out float strength)
        {
            double at = Math.Max(seconds, 0.0);
            double round = Math.Floor(at / every);
            double left = at - round * every;
            int shot = Math.Min((int)(left / PulseSeconds), burst - 1);
            front = Math.Min((float)(left - shot * (double)PulseSeconds) * speed, reach);
            float faded = Math.Max(front / reach - FullUntil, 0f) / (1f - FullUntil);
            strength = 1f - faded * faded * (3f - 2f * faded);
            return (int)round * burst + shot;
        }
    }
}
