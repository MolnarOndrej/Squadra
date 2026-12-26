using System.Numerics;

namespace Squadra.HomeBase
{
    /// <summary>Where one of the porter's two containers is at a moment.</summary>
    public readonly struct CargoPose
    {
        public CargoPose(Vector3 position, float heading, bool aboard)
        {
            Position = position;
            Heading = heading;
            Aboard = aboard;
        }

        /// <summary>The middle of its underside.</summary>
        public Vector3 Position { get; }

        /// <summary>In degrees, clockwise seen from above, from +Z toward +X.</summary>
        public float Heading { get; }

        /// <summary>It lies on the shuttle and moves with it; position and heading are those it has while the shuttle stands.</summary>
        public bool Aboard { get; }
    }
}
