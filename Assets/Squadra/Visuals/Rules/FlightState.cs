using System;
using System.Numerics;

namespace Squadra.Visuals
{
    public readonly struct FlightState
    {
        public readonly Vector2 Position;
        public readonly Vector2 Velocity;
        readonly Quaternion rotation;

        // A default state is level and facing +X.
        public Quaternion Rotation => rotation == default ? Quaternion.Identity : rotation;
        public Vector3 Nose => Vector3.Transform(Vector3.UnitX, Rotation);
        public Vector3 Top => Vector3.Transform(-Vector3.UnitZ, Rotation);

        public FlightState(Vector2 position, double heading, Vector2 velocity = default)
        {
            if (!Finite(position.X) || !Finite(position.Y)) throw new ArgumentOutOfRangeException(nameof(position));
            if (!Finite(velocity.X) || !Finite(velocity.Y)) throw new ArgumentOutOfRangeException(nameof(velocity));
            if (!Finite(heading)) throw new ArgumentOutOfRangeException(nameof(heading));
            Position = position;
            Velocity = velocity;
            rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, (float)heading);
        }

        internal FlightState(Vector2 position, Quaternion rotation, Vector2 velocity)
        {
            Position = position;
            Velocity = velocity;
            this.rotation = rotation;
        }

        static bool Finite(double value) => !double.IsInfinity(value) && !double.IsNaN(value);
    }
}
