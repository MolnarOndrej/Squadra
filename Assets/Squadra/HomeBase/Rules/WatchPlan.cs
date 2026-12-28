using System.Numerics;

namespace Squadra.HomeBase
{
    /// <summary>
    /// What the pair of Darts on watch is to do on a round (<see cref="WatchRound"/>). Seconds, units, and degrees: a heading
    /// counts clockwise seen from above, from +Z toward +X, and a climb raises the nose.
    /// </summary>
    public sealed class WatchPlan
    {
        /// <summary>The middle between their two spots, at the height a Dart stands at.</summary>
        public Vector3 Spot;

        /// <summary>From one Dart's middle to the other's, side by side.</summary>
        public float Apart = 0.72f;

        /// <summary>Where their noses point as they stand.</summary>
        public float Heading = 145f;

        /// <summary>The second Dart repeats what the first does this much later.</summary>
        public float Cascade = 0.12f;

        /// <summary>One burst of the nozzles, for any of their moves.</summary>
        public float Burst = 0.42f;

        public float Rise = 0.9f;
        public float RiseSeconds = 3f;

        /// <summary>They turn before they have quite stopped rising, and sink before they have quite stopped turning.</summary>
        public float Overlap = 0.7f;

        public float TurnSeconds = 2.2f;

        /// <summary>How far they lean into a turn over their platform.</summary>
        public float Lean = 16f;

        public float LeaveHeading = 196f;
        public float LeaveClimb = -13f;
        /// <summary>Still, with their noses where they are to go, before they burn.</summary>
        public float PauseSeconds = 0.3f;

        public float BurnSeconds = 1.5f;
        public float LeaveSpeed = 3.6f;
        public float LeaveDistance = 26f;

        /// <summary>From their setting off to their being in sight again.</summary>
        public float ComesAfter = 70f;

        /// <summary>Which way they fly as they come home.</summary>
        public float ComeHeading = 19f;
        public float ComeClimb = 10f;
        public float ComeSpeed = 2.4f;
        public float ComeDistance = 20f;
        /// <summary>Over onto their backs and half round: slow enough to follow with the eye.</summary>
        public float FlipSeconds = 3.6f;

        /// <summary>Tail first and still, before they brake.</summary>
        public float SteadySeconds = 0.25f;

        public float BrakeSeconds = 2f;
        public float SinkSeconds = 3f;

        /// <summary>How long they stand before they set off again.</summary>
        public float StandSeconds = 37.5f;
    }
}
