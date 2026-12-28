namespace Squadra.HomeBase
{
    /// <summary>
    /// One burn of a Dart's engine: it swells, dies down again, and leaves the Dart faster by a given speed. How far that
    /// carries it follows from the push, so a flame is never seen without the speed it gives. The other way round in time
    /// it is a burn that brings a coasting Dart to a stop.
    /// </summary>
    readonly struct EngineBurn
    {
        readonly double seconds;
        readonly double speed;

        /// <param name="speed">What it adds, in units a second.</param>
        public EngineBurn(double seconds, double speed)
        {
            this.seconds = seconds;
            this.speed = speed;
        }

        /// <summary>The flame, from 0 to 1 in the middle of the burn.</summary>
        public float PushAt(double time)
        {
            double share = time / seconds;
            return share > 0.0 && share < 1.0 ? (float)(4.0 * share * (1.0 - share)) : 0f;
        }

        /// <summary>How far it has carried the Dart, that long after the burn began.</summary>
        public double Flown(double time)
        {
            if (time <= 0.0) return 0.0;
            if (time >= seconds) return speed * (time - 0.5 * seconds);

            double share = time / seconds;
            return speed * seconds * share * share * share * (1.0 - 0.5 * share);
        }
    }
}
