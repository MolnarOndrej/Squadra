using System;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>A straight trip in the destination's moving frame. Only planning allocates.</summary>
    public sealed class DartTrip
    {
        readonly FlightSettings settings;
        readonly FlightState start;
        readonly FlightState end;
        readonly int dart;
        readonly double heatSeconds;
        readonly double initialHeat;
        readonly double align;
        readonly double entry;
        readonly double turn;
        readonly double flip;
        readonly double burn;
        readonly double glide;
        readonly double window;
        readonly double coast;
        readonly FlightTurn entryTurn;
        readonly FlightTurn launchTurn;
        readonly FlightTurn overturn;
        readonly FlightTurn arrival;
        readonly Quaternion entryPose;
        readonly Quaternion course;
        readonly Quaternion backwards;
        readonly DartHop hop;
        readonly Vector2 peak;
        readonly Vector2 drift;
        readonly Vector2 origin;

        public double Duration { get; }
        public bool IsHop => hop != null;
        public bool Squeezed { get; }
        // A hop has no main-drive phase boundaries.
        public double BurnAt => IsHop ? Duration : entry + turn;
        public double FlipAt => IsHop ? Duration : BurnAt + burn + coast;
        public double BrakeAt => IsHop ? Duration : FlipAt + flip;
        public double FaceAt => IsHop ? Duration : BrakeAt + burn;

        /// <param name="glide">
        /// The speed it still has at the end, against the destination. It then brakes only down to that, and turns
        /// nose first while it glides in. A hop always comes to rest.
        /// </param>
        public DartTrip(FlightState start, FlightState end, double seconds, FlightSettings settings,
            int dart = 0, double heatSeconds = 2.5, double glide = 0)
            : this(start, end, seconds, settings, dart, heatSeconds, glide, 0) { }

        DartTrip(FlightState start, FlightState end, double seconds, FlightSettings settings,
            int dart, double heatSeconds, double glide, double initialHeat)
        {
            if (!(glide >= 0 && glide < double.PositiveInfinity)) throw new ArgumentOutOfRangeException(nameof(glide));
            if (!(seconds > 0 && seconds <= float.MaxValue)) throw new ArgumentOutOfRangeException(nameof(seconds));
            if (!(heatSeconds > 0 && heatSeconds < double.PositiveInfinity)) throw new ArgumentOutOfRangeException(nameof(heatSeconds));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.dart = dart;
            this.start = start;
            this.end = end;
            this.heatSeconds = heatSeconds;
            this.initialHeat = initialHeat;
            Duration = seconds;

            // Cancel relative motion on departure. At arrival the same frame is moving with the slot.
            Vector2 relative = start.Velocity - end.Velocity;
            entryPose = FlightTurn.AimTop(end.Rotation, -relative);
            entryTurn = new FlightTurn(start.Rotation, entryPose);
            align = relative == Vector2.Zero ? 0 : settings.FlipSeconds / 2;
            entry = align + relative.Length() / settings.ThrusterAcceleration;
            origin = start.Position + relative * (float)((align + entry) / 2);
            Vector2 run = end.Position - end.Velocity * (float)seconds - origin;
            double distance = run.Length();
            course = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.Atan2(run.Y, run.X));
            Vector2 axis = distance > 0 ? run / (float)distance : Vector2.UnitX;
            backwards = course * new Quaternion(0, 1, 0, 0);
            launchTurn = new FlightTurn(entry > 0 ? entryPose : start.Rotation, course);
            turn = launchTurn.Radians / Math.PI * settings.TurnSeconds;
            overturn = new FlightTurn(course, backwards);
            arrival = new FlightTurn(backwards, end.Rotation);
            flip = settings.FlipSeconds;
            // Gliding in faster than it flies on average would leave nothing to brake.
            this.glide = Math.Min(glide, 0.8 * distance / seconds);
            // The final pitch uses the whole arrival window, including the former upright stop, unless it glides in.
            window = this.glide > 0 ? settings.GlideSeconds : settings.ArrivalSeconds;
            double available = seconds - entry - turn - flip - window;
            double hopSpeed = 2 * settings.SettleDistance / settings.ArrivalSeconds;

            // The area under the velocity graph is the distance. Lengthening the two ramps
            // trades coast for gentler acceleration, down to the no-coast profile.
            double maximum = Math.Max(0, available / 2);
            double preferred = settings.BurnSeconds * (1 + settings.Stagger * Offset(dart));
            double minimum = Math.Max(0, (available - settings.CoastShare * seconds) / 2);
            burn = Math.Min(maximum, Math.Max(minimum, preferred));
            if (available >= settings.BurnSeconds && distance > hopSpeed * seconds)
            {
                double fast = PeakSpeed(burn);
                if (fast > settings.Acceleration * burn)
                {
                    burn = maximum;
                    fast = PeakSpeed(burn);
                }

                // If neither drive can meet the deadline, keep the full manoeuvre when
                // there is room to turn. A squeezed hop still uses the positioning thrusters alone.
                double hopLimit = settings.ThrusterAcceleration * seconds * seconds / 4;
                if (fast <= settings.Acceleration * burn || distance > hopLimit)
                {
                    Squeezed = fast > settings.Acceleration * burn;
                    coast = available - 2 * burn;
                    peak = axis * (float)fast;
                    drift = axis * (float)this.glide;
                    return;
                }
            }

            hop = new DartHop(start, end, seconds, settings);
            Squeezed = hop.Squeezed;

            // Equal launch and brake ramps together cover one ramp at peak speed. A brake that ends in a glide is
            // as long and gentler, and covers more.
            double PeakSpeed(double ramp) =>
                (distance - this.glide * (window + ramp / 2)) / (available + flip - ramp);
        }

        static double Offset(int index)
        {
            if (index == 0) return 0;
            uint hash = unchecked((uint)index * 2654435761u);
            return 2.0 * hash / uint.MaxValue - 1;
        }

        public DartTrip Retime(double now, double remaining) => Retime(now, remaining, end);

        /// <summary>A moving destination can supply its new arrival pose when the deadline changes.</summary>
        public DartTrip Retime(double now, double remaining, FlightState destination)
        {
            FlightSample current = Sample(now);
            return new DartTrip(current.State, destination, remaining, settings, dart, heatSeconds, glide, current.Heat);
        }

        public FlightSample Sample(double time)
        {
            if (!(time >= 0 && time < double.PositiveInfinity)) throw new ArgumentOutOfRangeException(nameof(time));
            double heat = Math.Max(0, initialHeat - time / heatSeconds);
            if (!IsHop && time >= BurnAt)
            {
                double last = time < BrakeAt ? BurnAt + burn : FaceAt;
                double lit = time < BrakeAt ? BurnAt : BrakeAt;
                double warming = (time - lit) / Math.Min(0.06, burn / 2);
                heat = Math.Max(heat, Math.Min(warming, Math.Clamp(1 - (time - last) / heatSeconds, 0, 1)));
            }
            if (time >= Duration)
                return new FlightSample(new FlightState(end.Position, end.Rotation, end.Velocity + drift), heat: heat);
            if (IsHop) return hop.Sample(time, heat);

            Vector2 frame = end.Velocity * (float)time;
            Vector2 position = origin + frame;
            Vector2 velocity = end.Velocity;
            Vector2 acceleration = default;
            Quaternion rotation = course;
            DartThrust thrust = default;
            double main = 0;
            FlightPhase phase;
            if (time < align)
            {
                phase = FlightPhase.Turn;
                rotation = entryTurn.Sample(time, align, out thrust);
                position = start.Position + start.Velocity * (float)time;
                velocity = start.Velocity;
            }
            else if (time < entry)
            {
                phase = FlightPhase.Hop;
                rotation = entryPose;
                double t = time - align;
                acceleration = (end.Velocity - start.Velocity) / (float)(entry - align);
                position = start.Position + start.Velocity * (float)time + acceleration * (float)(t * t / 2);
                velocity = start.Velocity + acceleration * (float)t;
                thrust = new DartThrust(1, 0, 0);
            }
            else if (time < BurnAt)
            {
                phase = FlightPhase.Turn;
                rotation = launchTurn.Sample(time - entry, turn, out thrust);
            }
            else if (time < BurnAt + burn)
            {
                phase = FlightPhase.Burn;
                double t = time - BurnAt;
                acceleration = peak / (float)burn;
                position += acceleration * (float)(t * t / 2);
                velocity += acceleration * (float)t;
                main = Envelope(t, burn);
            }
            else if (time < BrakeAt)
            {
                phase = FlightPhase.Coast;
                position += peak * (float)(time - BurnAt - burn / 2);
                velocity += peak;
                if (time >= FlipAt)
                {
                    phase = FlightPhase.Flip;
                    rotation = overturn.Sample(time - FlipAt, flip, out thrust);
                }
            }
            else
            {
                // Brake to rest in the slot's frame, or to the glide. The final turn changes only attitude.
                velocity += drift;
                position = end.Position - velocity * (float)(Duration - time);
                if (time < FaceAt)
                {
                    phase = FlightPhase.Brake;
                    rotation = backwards;
                    double t = FaceAt - time;
                    acceleration = (drift - peak) / (float)burn;
                    velocity -= acceleration * (float)t;
                    position += acceleration * (float)(t * t / 2);
                    main = Envelope(t, burn);
                }
                else
                {
                    phase = FlightPhase.FaceForward;
                    rotation = arrival.Sample(time - FaceAt, glide > 0 ? flip : window, out thrust);
                }
            }

            if (main > 0)
            {
                double load = Math.Min(1, acceleration.Length() / settings.Acceleration);
                thrust = new DartThrust(0, 0, 0, main * load);
            }
            return new FlightSample(new FlightState(position, rotation, velocity), phase, acceleration, thrust, heat);
        }

        static double Envelope(double t, double duration) =>
            Math.Min(1, Math.Min(t, duration - t) / Math.Min(0.09, duration / 3));
    }
}
