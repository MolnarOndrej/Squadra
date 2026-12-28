using System.Numerics;

namespace Squadra.HomeBase
{
    /// <summary>Where the porter drone is at a moment, and how it flies.</summary>
    public readonly struct PorterPose
    {
        public PorterPose(Vector3 position, float heading, Vector3 push, float idle)
        {
            Position = position;
            Heading = heading;
            Push = push;
            Idle = idle;
        }

        public Vector3 Position { get; }

        /// <summary>In degrees, clockwise seen from above, from +Z toward +X.</summary>
        public float Heading { get; }

        /// <summary>Which way it is pushed along its way, up to 1 long; it leans that way.</summary>
        public Vector3 Push { get; }

        /// <summary>1 while it waits on its perch, 0 while it is at work.</summary>
        public float Idle { get; }
    }
}
