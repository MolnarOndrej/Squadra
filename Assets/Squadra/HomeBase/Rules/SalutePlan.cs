namespace Squadra.HomeBase
{
    /// <summary>How a squadron flies its salute (<see cref="SalutePass"/>), in units and seconds.</summary>
    public sealed class SalutePlan
    {
        /// <summary>An odd number, so that the arrow has as many on either side of its leader.</summary>
        public int Darts = 5;

        /// <summary>From each Dart of an arm to the next one out: behind it, beside it, and above it.</summary>
        public float Behind = 0.95f;
        public float Beside = 0.68f;
        public float Above = 0.04f;

        /// <summary>At which they coast in.</summary>
        public float Speed = 3.1f;

        /// <summary>How far they lean into the bend, in degrees.</summary>
        public float Bank = 52f;

        /// <summary>Those one further out lean this much later than their leader, so the arrow lives and yet stays one.</summary>
        public float Cascade = 0.05f;

        /// <summary>When all their engines burn, for how long, and how much faster they are after it.</summary>
        public float BurnsAt = 6.7f;
        public float BurnSeconds = 2.4f;
        public float BurnSpeed = 5f;
    }
}
