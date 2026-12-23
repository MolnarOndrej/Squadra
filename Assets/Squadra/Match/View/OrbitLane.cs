namespace Squadra
{
    /// <summary>
    /// One of the circles the Darts parked at a world fly in, as <see cref="DartFormations"/> lays them out.
    /// Angles are in radians, counter-clockwise in the plane of the orbit.
    /// </summary>
    readonly struct OrbitLane
    {
        public readonly int Count;
        public readonly float Radius;
        /// <summary>How fast its places circle the world, per second.</summary>
        public readonly float Speed;
        /// <summary>How far they have come since the match began.</summary>
        public readonly float Turn;
        /// <summary>How far a Dart may keep from its even spacing, so that a small fleet doesn't look drilled.</summary>
        public readonly float Spread;
        public readonly bool Low;

        public OrbitLane(int count, float radius, float speed, float turn, float spread, bool low)
        {
            Count = count;
            Radius = radius;
            Speed = speed;
            Turn = turn;
            Spread = spread;
            Low = low;
        }
    }
}
