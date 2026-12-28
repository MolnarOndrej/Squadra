using System.Numerics;

namespace Squadra.HomeBase
{
    /// <summary>
    /// What the porter drone is to do while a shuttle stands on its pad (<see cref="PorterRound"/>). Units, seconds, and
    /// headings in degrees, clockwise seen from above, from +Z toward +X. Points of a container are the middle of its
    /// underside, those of the porter its own middle.
    /// </summary>
    public sealed class PorterPlan
    {
        /// <summary>Where the porter waits between two shuttles, and which way it looks.</summary>
        public Vector3 Perch;
        public float PerchHeading;

        /// <summary>Where a container lies on the shuttle's back as the shuttle stands, and which way the shuttle does.</summary>
        public Vector3 Shuttle;
        public float ShuttleHeading;

        /// <summary>The two places in the stock. A container always goes to the one the last but one stood on.</summary>
        public Vector3 FirstPlace;
        public Vector3 SecondPlace;
        public float StockHeading;

        /// <summary>How high its way from the shuttle to the stock arches over the higher of its ends.</summary>
        public float Arch = 1.3f;

        /// <summary>To where that way swings out before it reaches the stock, round what stands beside it.</summary>
        public Vector3 Swing;

        /// <summary>How high it rises over the short ways: from its perch and back to it, and from one container to the other.</summary>
        public float Hop = 0.3f;

        /// <summary>The porter's middle over the underside of the container it holds.</summary>
        public float Hang = 0.2f;

        /// <summary>From the shuttle's touching down.</summary>
        public float WaitSeconds = 0.3f;
        public float FetchSeconds = 2f;
        public float GripSeconds = 0.6f;
        public float CarrySeconds = 7f;
        public float LetGoSeconds = 0.4f;
        public float StepSeconds = 1.6f;
        public float ReturnSeconds = 2.8f;
    }
}
