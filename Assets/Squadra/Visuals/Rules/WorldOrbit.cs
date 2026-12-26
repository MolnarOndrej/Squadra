using System;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// The plane a world's Darts orbit in, seen from above the map: a circle around the world turned by its
    /// lean and closed to its opening, the height of the ellipse over its width. A place in it is an angle and
    /// a distance from the world, measured in the plane as if it lay flat on the map. How far a Dart is
    /// <c>laid</c> into the plane goes from 0, flat on the map as in a battle, to 1, in orbit; unfolding from one
    /// to the other a Dart passes the plane's long axis, clear of the world, to get from behind it to the front.
    /// Angles are in radians, counter-clockwise on the map. The view looks along +Z.
    /// </summary>
    public readonly struct WorldOrbit
    {
        readonly float opening;
        readonly float tilt;
        readonly float cos;
        readonly float sin;

        /// <summary>The plane's tilt away from the map shown by a hull, as a share of the whole.</summary>
        const float HullShare = 0.5f;

        public WorldOrbit(float opening, float lean)
        {
            if (!(opening > 0f && opening <= 1f)) throw new ArgumentOutOfRangeException(nameof(opening));
            if (!float.IsFinite(lean)) throw new ArgumentOutOfRangeException(nameof(lean));
            this.opening = opening;
            Lean = lean;
            tilt = MathF.Acos(opening);
            cos = MathF.Cos(lean);
            sin = MathF.Sin(lean);
        }

        /// <summary>The direction of the orbit's long axis on the map.</summary>
        public float Lean { get; }

        /// <summary>Where a place in the plane is seen, as an offset from the world.</summary>
        public Vector2 Seen(Vector2 place, float laid)
        {
            float squeeze = 1f - Opening(laid);
            if (squeeze == 0f) return place;
            // Only the distance from the long axis is foreshortened.
            float across = (place.Y * cos - place.X * sin) * squeeze;
            return new Vector2(place.X + across * sin, place.Y - across * cos);
        }

        /// <summary>The place in the plane seen at an offset from the world.</summary>
        public Vector2 PlaceAt(Vector2 seen, float laid)
        {
            float open = Opening(laid);
            if (open == 1f) return seen;
            float across = (seen.Y * cos - seen.X * sin) * (1f / open - 1f);
            return new Vector2(seen.X - across * sin, seen.Y + across * cos);
        }

        /// <summary>True on the half of the orbit beyond the world, which is seen above the long axis.</summary>
        public bool Behind(Vector2 place, float laid)
        {
            return Opening(laid) < 1f && place.Y * cos - place.X * sin > 0f;
        }

        /// <summary>
        /// The heading on the map of a direction in the plane. It never jumps: a direction turning steadily
        /// gives a heading that turns with it, at most a quarter turn apart.
        /// </summary>
        public float Heading(float direction, float laid)
        {
            float open = Opening(laid);
            return open == 1f ? direction : Squeezed(direction, open);
        }

        /// <summary>The direction in the plane that is seen as a heading on the map, the other way round.</summary>
        public float Direction(float heading, float laid)
        {
            float open = Opening(laid);
            return open == 1f ? heading : Squeezed(heading, 1f / open);
        }

        /// <summary>
        /// A hull's attitude with its nose along a heading on the map. It leans half as far as the plane: in the
        /// plane itself a Dart in front of its world would be a sliver, and flat on the map it would only slide by.
        /// </summary>
        public Quaternion Pose(float heading, float laid)
        {
            float lean = tilt * laid * HullShare;
            if (lean == 0f) return Quaternion.CreateFromAxisAngle(Vector3.UnitZ, heading);
            float inHull = Squeezed(heading, 1f / MathF.Cos(lean)) - Lean;
            return Quaternion.CreateFromAxisAngle(Vector3.UnitZ, Lean)
                * Quaternion.CreateFromAxisAngle(Vector3.UnitX, lean)
                * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, inHull);
        }

        /// <summary>
        /// How a move of length 1 straight out of the plane is seen on the map, for one to the side a hull's top
        /// points to: away from the orbit's long axis, upwards.
        /// </summary>
        public Vector2 Rise(float laid)
        {
            float open = Opening(laid);
            return new Vector2(-sin, cos) * MathF.Sqrt(MathF.Max(0f, 1f - open * open));
        }

        /// <summary>How far below the world an orbit of a radius reaches on the map.</summary>
        public float LowestReach(float radius, float laid)
        {
            float open = Opening(laid);
            return open == 1f ? radius : radius * MathF.Sqrt(sin * sin + open * open * cos * cos);
        }

        float Opening(float laid)
        {
            return laid >= 1f ? opening : laid <= 0f ? 1f : MathF.Cos(tilt * laid);
        }

        float Squeezed(float direction, float share)
        {
            float along = MathF.Cos(direction - Lean);
            float across = MathF.Sin(direction - Lean);
            return direction + MathF.Atan2((share - 1f) * along * across, along * along + share * across * across);
        }
    }
}
