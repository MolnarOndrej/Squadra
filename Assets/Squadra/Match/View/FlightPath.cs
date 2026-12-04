using UnityEngine;

namespace Squadra
{
    /// <summary>The visible flight between two orbits. Travel time is measured between world centers.</summary>
    readonly struct FlightPath
    {
        public FlightPath(WorldView source, WorldView target)
        {
            Vector2 delta = target.Position - source.Position;
            Direction = delta.sqrMagnitude > 1e-6f ? delta.normalized : Vector2.right;
            Start = source.Position + Direction * source.OrbitRadius;
            End = target.Position - Direction * target.OrbitRadius;
        }

        public Vector2 Direction { get; }
        public Vector2 Start { get; }
        public Vector2 End { get; }
    }
}
