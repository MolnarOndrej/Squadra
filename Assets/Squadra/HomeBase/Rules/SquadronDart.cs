using System.Numerics;

namespace Squadra.HomeBase
{
    /// <summary>
    /// One Dart of a squadron at one moment: where it is, how it lies and what pushes it. Its nose points along its own +Z
    /// and its top along +Y. The pushes are shares of the strongest one, from -1 to 1, as its three nozzles take them.
    /// </summary>
    public readonly struct SquadronDart
    {
        public readonly Vector3 Position;
        public readonly Quaternion Attitude;

        /// <summary>1, or less while it grows out of a speck far away or shrinks into one; 0 when it isn't there.</summary>
        public readonly float Size;

        /// <summary>The engine, from 0, dark, to 1.</summary>
        public readonly float Main;

        /// <summary>The push toward its top.</summary>
        public readonly float Lift;

        /// <summary>The push that raises its right wing.</summary>
        public readonly float Roll;

        /// <summary>The push that raises its nose.</summary>
        public readonly float Pitch;

        public SquadronDart(Vector3 position, Quaternion attitude, float size, float main = 0f, float lift = 0f, float roll = 0f,
            float pitch = 0f)
        {
            Position = position;
            Attitude = attitude;
            Size = size;
            Main = main;
            Lift = lift;
            Roll = roll;
            Pitch = pitch;
        }

        public bool Shown => Size > 0f;

        public Vector3 Nose => Vector3.Transform(Vector3.UnitZ, Attitude);

        public Vector3 Top => Vector3.Transform(Vector3.UnitY, Attitude);
    }
}
