using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>How a Dart moves at a world at one moment. Angles are in radians, the roll in degrees.</summary>
    public struct OrbitingDart
    {
        /// <summary>Its place around the world, in the plane of the orbit.</summary>
        public float Angle;
        public float Radius;

        /// <summary>How fast the angle grows, per second.</summary>
        public float Speed;

        /// <summary>How far it is laid into the plane, as in <see cref="WorldOrbit"/>.</summary>
        public float Laid;

        /// <summary>The way it faces on the map.</summary>
        public float Heading;
        public float Roll;

        /// <summary>How far beside its place it is seen.</summary>
        public Vector2 Sway;
    }
}
