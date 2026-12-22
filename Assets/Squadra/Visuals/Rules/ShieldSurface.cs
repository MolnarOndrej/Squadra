using System;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// An energy shield's surface, an ellipsoid round the middle of what it guards, and where a shot meets it. Points
    /// and directions are in the shield's own space.
    /// </summary>
    public sealed class ShieldSurface
    {
        // A shot whose line passes the shield by, as when what it guards was only leaving the line as it struck, meets
        // it this far out toward the edge it passed, as a share of the way, so the impact still faces the shot.
        const float Edge = 0.92f;

        readonly Vector3 half;

        /// <summary>A shield <paramref name="size"/> across, up and along.</summary>
        public ShieldSurface(Vector3 size)
        {
            if (!(size.X > 0) || !(size.Y > 0) || !(size.Z > 0))
                throw new ArgumentOutOfRangeException(nameof(size), size, "A shield has some size every way.");
            half = size * 0.5f;
        }

        /// <summary>Half the shield's size across, up and along.</summary>
        public Vector3 Half => half;

        /// <summary>How far from its middle the surface lies, all round, on average.</summary>
        public float Radius => (half.X + half.Y + half.Z) / 3f;

        /// <summary>How far from its middle the surface lies toward <paramref name="direction"/>, of any length but none.</summary>
        public float ReachToward(Vector3 direction)
        {
            return direction.Length() / (direction / half).Length();
        }

        /// <summary>
        /// Where a shot coming from <paramref name="direction"/>, along the line through <paramref name="through"/>,
        /// first meets the surface.
        /// </summary>
        public Vector3 Contact(Vector3 through, Vector3 direction)
        {
            // Measured in half-sizes the shield is a ball of radius 1 and the shot's line is still a line.
            Vector3 from = Vector3.Normalize(direction / half);
            Vector3 point = through / half;
            Vector3 across = point - from * Vector3.Dot(point, from);
            float off = across.Length();
            if (off > Edge)
            {
                across *= Edge / off;
                off = Edge;
            }

            return (across + from * MathF.Sqrt(1f - off * off)) * half;
        }
    }
}
