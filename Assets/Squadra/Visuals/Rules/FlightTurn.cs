using System;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>A change of attitude using only torques about axes in the hull plane.</summary>
    internal readonly struct FlightTurn
    {
        readonly Quaternion start;
        readonly Quaternion middle;
        readonly Quaternion end;
        readonly Vector3 axis;
        readonly double angle;
        readonly double roll;

        public double Radians => angle + Math.Abs(roll);

        public FlightTurn(Quaternion start, Quaternion end)
        {
            this.start = start;
            this.end = end;
            Quaternion delta = Quaternion.Normalize(Quaternion.Conjugate(start) * end);
            if (delta.W < -1e-6f) delta = Quaternion.Negate(delta);

            // Factor out a final roll so the first rotation has no local Z component.
            // A level heading change thus turns the Dart over before righting it.
            roll = Math.Abs(delta.Z) < 1e-6f ? 0 : 2 * Math.Atan2(-delta.Z, delta.Y);
            if (roll > Math.PI) roll -= 2 * Math.PI;
            if (roll < -Math.PI) roll += 2 * Math.PI;
            Quaternion tilt = delta * Quaternion.CreateFromAxisAngle(Vector3.UnitX, (float)-roll);
            if (tilt.W < -1e-6f) tilt = Quaternion.Negate(tilt);
            axis = new Vector3(tilt.X, tilt.Y, 0);
            angle = 2 * Math.Atan2(axis.Length(), tilt.W);
            if (axis.LengthSquared() < 1e-12f)
            {
                axis = Vector3.UnitX;
                angle = 0;
            }
            else axis = Vector3.Normalize(axis);
            middle = start * Quaternion.CreateFromAxisAngle(axis, (float)angle);
        }

        // Tilt the ship until its top points along the required push. The axis
        // is the cross product of local top (-Z) and the desired direction.
        public static Quaternion AimTop(Quaternion level, Vector2 push)
        {
            if (push == Vector2.Zero) return level;
            Vector3 local = Vector3.Transform(new Vector3(push, 0), Quaternion.Conjugate(level));
            Vector3 axis = Vector3.Normalize(new Vector3(local.Y, -local.X, 0));
            return level * Quaternion.CreateFromAxisAngle(axis, MathF.PI / 2);
        }

        public Quaternion Sample(double time, double seconds, out DartThrust thrust)
        {
            thrust = default;
            if (time >= seconds || Radians == 0) return end;
            double first = seconds * angle / Radians;
            if (time < first) return Spin(start, axis, angle, time, first, out thrust);
            return Spin(middle, Vector3.UnitX, roll, time - first, seconds - first, out thrust);
        }

        static Quaternion Spin(Quaternion from, Vector3 axis, double radians, double time, double seconds,
            out DartThrust thrust)
        {
            double ramp = Math.Min(0.18, seconds / 3);
            double rate = radians / (seconds - ramp);
            double left = seconds - time;
            double impulse = time < ramp ? 1 : left < ramp ? -1 : 0;
            double force = impulse * Math.Clamp(rate / ramp * (0.18 * 0.82 / Math.PI), -1, 1);
            thrust = new DartThrust(0, axis.X * force, axis.Y * force);
            double travelled = time < ramp ? rate * time * time / (2 * ramp)
                : left < ramp ? radians - rate * left * left / (2 * ramp) : rate * (time - ramp / 2);
            return Quaternion.Normalize(from * Quaternion.CreateFromAxisAngle(axis, (float)travelled));
        }
    }
}
