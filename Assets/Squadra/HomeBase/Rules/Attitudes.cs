using System;
using System.Numerics;

namespace Squadra.HomeBase
{
    /// <summary>
    /// How a Dart lies, told in the terms its flight is planned in. Angles are in radians: a heading counts clockwise seen
    /// from above, from +Z toward +X, a climb raises the nose and a bank lowers the right wing.
    /// </summary>
    public static class Attitudes
    {
        public static Quaternion Of(double heading, double climb, double bank)
        {
            return About(Vector3.UnitY, heading) * About(Vector3.UnitX, -climb) * About(Vector3.UnitZ, -bank);
        }

        public static Quaternion About(Vector3 axis, double angle)
        {
            return new Quaternion(axis * (float)Math.Sin(0.5 * angle), (float)Math.Cos(0.5 * angle));
        }

        public static double HeadingOf(Vector3 way) => Math.Atan2(way.X, way.Z);

        public static double ClimbOf(Vector3 way) => Math.Atan2(way.Y, Math.Sqrt((double)way.X * way.X + (double)way.Z * way.Z));

        /// <summary>The turn from one attitude to another a moment later, in radians about each of the first one's axes.</summary>
        public static Vector3 Turned(Quaternion from, Quaternion to)
        {
            Quaternion turn = Quaternion.Conjugate(from) * to;
            var axis = new Vector3(turn.X, turn.Y, turn.Z);
            // The same turn can be told with either sign; near rest the sine of half the angle is half the angle.
            return axis * (turn.W < 0f ? -2f : 2f);
        }
    }
}
