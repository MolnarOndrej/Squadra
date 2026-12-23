using System;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>Tilt, lift, counter the lift through the other face, and level out.</summary>
    internal sealed class DartHop
    {
        readonly FlightState start;
        readonly FlightState end;
        readonly double duration;
        readonly double tilt;
        readonly double pulse;
        readonly double limit;
        readonly Vector2 peak;
        readonly Vector2 launch;
        readonly Vector2 brake;
        readonly FlightTurn depart;
        readonly FlightTurn redirect;
        readonly FlightTurn arrive;
        readonly Quaternion first;
        readonly Quaternion last;

        public bool Squeezed { get; }
        public double StopAt => duration - tilt - pulse;

        public DartHop(FlightState start, FlightState end, double seconds, FlightSettings settings)
        {
            this.start = start;
            this.end = end;
            duration = seconds;
            limit = settings.ThrusterAcceleration;
            Vector2 displacement = end.Position - start.Position - end.Velocity * (float)seconds;
            Vector2 relative = start.Velocity - end.Velocity;

            // A retimed Dart may be very close and still fast. Leave enough distance
            // to stop after tilting, even when that means compressing both actions.
            double along = Vector2.Dot(relative, displacement);
            double crossing = along > 0 ? displacement.LengthSquared() / along : double.PositiveInfinity;
            tilt = Math.Min(Math.Min(seconds / 5, settings.FlipSeconds / 3), crossing / 3);
            double travel = seconds - 2 * tilt;
            // With incoming motion the two impulses can point along different axes.
            double longest = Math.Min(travel * (relative == Vector2.Zero ? 0.5 : 0.4), 2 * (crossing - tilt));
            pulse = Math.Min(longest, settings.SettleSeconds);
            peak = Speed(pulse);
            if (Math.Max((peak - start.Velocity).Length(), (end.Velocity - peak).Length()) > limit * pulse)
            {
                pulse = longest;
                peak = Speed(pulse);
            }
            launch = (peak - start.Velocity) / (float)pulse;
            brake = (end.Velocity - peak) / (float)pulse;
            first = FlightTurn.AimTop(end.Rotation, launch);
            last = FlightTurn.AimTop(end.Rotation, -brake);
            depart = new FlightTurn(start.Rotation, first);
            redirect = new FlightTurn(first, last);
            arrive = new FlightTurn(last, end.Rotation);
            Squeezed = Math.Max(launch.Length(), brake.Length()) > limit + 1e-6;

            Vector2 Speed(double ramp) => end.Velocity +
                (displacement - relative * (float)(tilt + ramp / 2)) / (float)(travel - ramp);
        }

        public FlightSample Sample(double time, double heat)
        {
            double left = duration - time;
            Vector2 position;
            Vector2 velocity;
            Vector2 acceleration = default;
            Quaternion rotation;
            DartThrust thrust;
            if (time < tilt)
            {
                position = start.Position + start.Velocity * (float)time;
                velocity = start.Velocity;
                rotation = depart.Sample(time, tilt, out thrust);
            }
            else if (time < tilt + pulse)
            {
                double t = time - tilt;
                acceleration = launch;
                position = start.Position + start.Velocity * (float)time + launch * (float)(t * t / 2);
                velocity = start.Velocity + launch * (float)t;
                rotation = first;
                thrust = new DartThrust(launch.Length() / limit, 0, 0);
            }
            else if (time < StopAt)
            {
                double middle = tilt + pulse / 2;
                position = start.Position + start.Velocity * (float)middle + peak * (float)(time - middle);
                velocity = peak;
                rotation = redirect.Sample(time - tilt - pulse, StopAt - tilt - pulse, out thrust);
            }
            else if (left > tilt)
            {
                double t = left - tilt;
                acceleration = brake;
                position = end.Position - end.Velocity * (float)left + brake * (float)(t * t / 2);
                velocity = end.Velocity - brake * (float)t;
                rotation = last;
                thrust = new DartThrust(-brake.Length() / limit, 0, 0);
            }
            else
            {
                position = end.Position - end.Velocity * (float)left;
                velocity = end.Velocity;
                rotation = arrive.Sample(tilt - left, tilt, out thrust);
            }
            return new FlightSample(new FlightState(position, rotation, velocity), FlightPhase.Hop, acceleration, thrust, heat);
        }
    }
}
