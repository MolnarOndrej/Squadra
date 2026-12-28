using System.Numerics;

namespace Squadra.HomeBase
{
    /// <summary>A point of a building's plan where an armor plate goes, and how a builder drone hovers before it.</summary>
    public readonly struct WorkPoint
    {
        /// <summary>The middle of the plate a drone holds: this far before its own middle, and this far below.</summary>
        public const float HoldsAhead = 0.225f;
        public const float HoldsBelow = 0.03f;

        // How far it backs off as it follows its torch.
        const float Back = 0.02f;

        readonly Vector3 outward;
        readonly Vector3 up;
        readonly Vector3 across;

        /// <param name="middle">The plate's middle.</param>
        /// <param name="outward">Out of the building, of length 1.</param>
        /// <param name="up">Up along the building, of length 1 and square to <paramref name="outward"/>.</param>
        public WorkPoint(Vector3 middle, Vector3 outward, Vector3 up)
        {
            Middle = middle;
            this.outward = outward;
            this.up = up;
            across = Vector3.Cross(up, outward);
            Stand = middle + outward * HoldsAhead + up * HoldsBelow;
        }

        public Vector3 Middle { get; }

        /// <summary>Where the drone's middle is while it holds the plate in its place.</summary>
        public Vector3 Stand { get; }

        /// <summary>Where it looks.</summary>
        public Vector3 Front => -outward;

        /// <summary>How far it has moved from there, once it follows its torch along a seam (<see cref="PlateSeam"/>).</summary>
        public Vector3 Follow(int seam, float along)
        {
            Vector2 follow = PlateSeam.Follow(seam, along);
            return across * follow.X + up * follow.Y + outward * Back;
        }

        /// <summary>The room it needs for one seam.</summary>
        public WorkRoom Room(int seam) => new WorkRoom(Stand, Stand + Follow(seam, 0f), Stand + Follow(seam, 1f));
    }
}
