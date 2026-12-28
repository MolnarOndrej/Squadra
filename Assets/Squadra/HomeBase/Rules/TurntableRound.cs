using System;

namespace Squadra.HomeBase
{
    /// <summary>
    /// A turntable that shows what stands on it from another side now and then: it rests, turns, rests and turns back. It
    /// can be asked to set off, which only cuts its rest short, so it never jumps and never turns faster.
    /// </summary>
    public sealed class TurntableRound
    {
        readonly double degrees;
        readonly double turn;
        readonly double rest;
        double clock;

        /// <param name="degrees">How far it turns before it turns back.</param>
        /// <param name="turnSeconds">For one way.</param>
        /// <param name="restSeconds">At either end.</param>
        /// <param name="rested">How much of its first rest is already over.</param>
        public TurntableRound(float degrees, float turnSeconds, float restSeconds, float rested = 0f)
        {
            if (turnSeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(turnSeconds));
            if (restSeconds < 0f) throw new ArgumentOutOfRangeException(nameof(restSeconds));
            if (rested < 0f || rested > restSeconds) throw new ArgumentOutOfRangeException(nameof(rested));

            this.degrees = degrees;
            turn = turnSeconds;
            rest = restSeconds;
            clock = rested;
        }

        double Half => rest + turn;

        /// <summary>How far it is turned, in degrees.</summary>
        public float Angle
        {
            get
            {
                double share = Math.Clamp((clock % Half - rest) / turn, 0.0, 1.0);
                double turned = share * share * (3.0 - 2.0 * share);
                return (float)(degrees * (clock < Half ? turned : 1.0 - turned));
            }
        }

        public void Advance(double seconds)
        {
            if (seconds < 0.0) throw new ArgumentOutOfRangeException(nameof(seconds));

            clock = (clock + seconds) % (2.0 * Half);
        }

        /// <summary>Lets it turn now if it rests. If it turns already, it just goes on.</summary>
        public void SetOff()
        {
            double begun = clock < Half ? 0.0 : Half;
            if (clock - begun < rest) clock = begun + rest;
        }
    }
}
