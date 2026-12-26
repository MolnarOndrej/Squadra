using System;

namespace Squadra.HomeBase
{
    /// <summary>
    /// How something weightless is moved from one rest to another by its nozzles: one short burst sets it going, it drifts,
    /// and a burst as short the other way stops it. Every small move of a Dart near the base goes like this, a turn or a
    /// lean as well as rising off its spot, so what its nozzles show is what moves it.
    /// </summary>
    public readonly struct NozzleMove
    {
        readonly double seconds;
        readonly double burst;

        /// <param name="seconds">The whole move.</param>
        /// <param name="burst">Each of the two bursts; at most half of the move.</param>
        public NozzleMove(float seconds, float burst)
        {
            if (!(seconds > 0f)) throw new ArgumentOutOfRangeException(nameof(seconds));
            if (!(burst > 0f) || burst > 0.5f * seconds) throw new ArgumentOutOfRangeException(nameof(burst));

            this.seconds = seconds;
            this.burst = burst;
        }

        public float Seconds => (float)seconds;

        /// <summary>How far it has got, from 0 to 1; at rest before its start and after its end.</summary>
        public double At(double time)
        {
            if (time <= 0.0) return 0.0;
            if (time >= seconds) return 1.0;

            double speed = 1.0 / (seconds - burst);
            if (time < burst) return speed * SpeedingUp(time);
            if (time > seconds - burst) return 1.0 - speed * SpeedingUp(seconds - time);
            return speed * (time - 0.5 * burst);
        }

        /// <summary>How hard the nozzles push it on, from 1 through 0 as it drifts to -1 as they stop it.</summary>
        public double PushAt(double time)
        {
            if (time <= 0.0 || time >= seconds) return 0.0;
            if (time < burst) return Math.Sin(Math.PI * time / burst);
            return time > seconds - burst ? -Math.Sin(Math.PI * (seconds - time) / burst) : 0.0;
        }

        // The way made while the push swells and dies down like half a wave, up to a speed of 1.
        double SpeedingUp(double time) => 0.5 * (time - burst / Math.PI * Math.Sin(Math.PI * time / burst));
    }
}
