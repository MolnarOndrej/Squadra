using System;
using System.Numerics;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    public class DartTripTests
    {
        readonly FlightSettings Settings = new FlightSettings();

        DartTrip Run(float distance, double seconds, int dart = 0) =>
            new DartTrip(default, new FlightState(new Vector2(distance, 0), 0), seconds, Settings, dart);

        [TestCase(8, 8, false, true, false)]
        [TestCase(3, 3, false, false, false)]
        [TestCase(0.1f, 1, true, false, false)]
        [TestCase(1, 0.02, true, false, true)]
        [TestCase(800, 4, false, false, true)]
        public void Sequence_and_limits(float distance, double seconds, bool hop, bool coast, bool squeezed)
        {
            DartTrip trip = Run(distance, seconds);
            Assert.AreEqual(hop, trip.IsHop);
            Assert.AreEqual(squeezed, trip.Squeezed);
            bool coastSeen = false;
            for (int i = 0; i < 1000; i++)
            {
                FlightSample sample = trip.Sample(seconds * (i + 0.5) / 1000);
                if (sample.Phase == FlightPhase.Coast) coastSeen = true;
                bool main = sample.Phase == FlightPhase.Burn || sample.Phase == FlightPhase.Brake;
                Assert.AreEqual(main, sample.Thrust.Main > 0);
                if (hop) Assert.IsFalse(main);
                if (!squeezed)
                    Assert.LessOrEqual(sample.Acceleration.Length(), (main ? Settings.Acceleration : Settings.ThrusterAcceleration) + 1e-5);
                if (sample.Acceleration != Vector2.Zero) CheckDirection(sample);
            }
            Assert.AreEqual(coast, coastSeen);
            FlightState end = trip.Sample(seconds).State;
            Assert.AreEqual(new Vector2(distance, 0), end.Position);
            Assert.AreEqual(Vector2.Zero, end.Velocity);
            Assert.AreEqual(Vector3.UnitX, end.Nose);
            Near(end, trip.Sample(seconds * (1 - 1e-9)).State);
        }

        static void CheckDirection(FlightSample sample)
        {
            Vector3 push = sample.Thrust.Main > 0 ? sample.State.Nose : sample.State.Top * Math.Sign(sample.Thrust.Lift);
            Assert.AreEqual(1, Vector3.Dot(push, Vector3.Normalize(new Vector3(sample.Acceleration, 0))), 1e-5);
        }

        static void Near(FlightState a, FlightState b)
        {
            Assert.Less(Vector2.Distance(a.Position, b.Position), 0.0002);
            Assert.Less(Vector2.Distance(a.Velocity, b.Velocity), 0.0002);
            Assert.AreEqual(1, Math.Abs(Quaternion.Dot(a.Rotation, b.Rotation)), 1e-5);
        }

        [Test]
        public void Moving_places_and_phase_boundaries_are_continuous()
        {
            var start = new FlightState(new Vector2(4, 5), -1, new Vector2(0, 0.3f));
            var end = new FlightState(new Vector2(10, -1), 0.25, new Vector2(-0.2f, 0));
            var trip = new DartTrip(start, end, 8, Settings);
            Assert.IsFalse(trip.IsHop);
            Near(start, trip.Sample(0).State);
            Near(end, trip.Sample(8).State);
            foreach (double time in new[] { (start.Velocity - end.Velocity).Length() / Settings.ThrusterAcceleration,
                trip.BurnAt, trip.BurnAt + Settings.BurnSeconds, trip.FlipAt, trip.BrakeAt, trip.FaceAt, 8 })
                Near(trip.Sample(time - 1e-6).State, trip.Sample(time + 1e-6).State);
        }

        [TestCase(0.2, 9)]
        [TestCase(5.3, 5)]
        [TestCase(3, 2)]
        [TestCase(5.5, 0.01)]
        [TestCase(6.6, 1)]
        public void Retiming_keeps_motion_and_heat(double now, double remaining)
        {
            DartTrip trip = Run(8, 8);
            DartTrip next = trip.Retime(now, remaining);
            Near(trip.Sample(now).State, next.Sample(0).State);
            Assert.AreEqual(trip.Sample(now).Heat, next.Sample(0).Heat, 1e-6);
            Near(trip.Sample(8).State, next.Sample(remaining * (1 - 1e-9)).State);
            if (remaining < 0.1) Assert.IsTrue(next.Squeezed);
        }

        [Test]
        public void Independent_of_frame_steps_and_staggered_by_dart()
        {
            DartTrip first = Run(8, 8, 1);
            DartTrip second = Run(8, 8, 2);
            DartTrip again = Run(8, 8, 1);
            Assert.AreNotEqual(first.FlipAt, second.FlipAt);
            for (int i = 0; i < 600; i++) first.Sample(i / 100.0);
            Assert.AreEqual(again.Sample(6), first.Sample(6));
            Near(first.Sample(8).State, second.Sample(8).State);
        }

        [Test]
        public void Dark_coast_and_opposed_turn_impulses()
        {
            DartTrip trip = Run(8, 8);
            Assert.AreEqual(0, trip.Sample(1).Thrust.Main);
            Assert.Greater(trip.Sample(1).Heat, 0);
            Assert.AreEqual(0, trip.Sample(4).Heat);
            Assert.Greater(trip.Sample(trip.FlipAt + 0.05).Thrust.Pitch, 0);
            Assert.AreEqual(0, trip.Sample(trip.FlipAt + 0.5).Thrust.Pitch);
            Assert.Less(trip.Sample(trip.BrakeAt - 0.05).Thrust.Pitch, 0);
            Assert.Less(trip.Sample(trip.FlipAt + 0.5).State.Nose.Z, -0.99);
            Assert.Greater(trip.Sample(8).State.Nose.X, 0.99);
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void Main_brake_stops_at_the_slot_before_one_uninterrupted_half_turn(int sign)
        {
            var velocity = new Vector2(0.1f, 0.2f);
            var slot = velocity * 8 + Vector2.UnitX * (8 * sign);
            double heading = sign > 0 ? 0 : Math.PI;
            var trip = new DartTrip(new FlightState(Vector2.Zero, heading, velocity),
                new FlightState(slot, heading, velocity), 8, Settings);
            Assert.IsFalse(trip.IsHop);
            FlightSample brake = trip.Sample(trip.FaceAt - 0.01);
            Assert.Greater(brake.Thrust.Main, 0);
            Assert.Less(brake.Acceleration.X * sign, 0);
            Assert.Greater((brake.State.Velocity.X - velocity.X) * sign, 0);
            CheckDirection(brake);

            double turn = trip.Duration - trip.FaceAt;
            Assert.Less(trip.Sample(trip.FaceAt + 0.05).Thrust.Pitch, 0);
            Assert.Greater(trip.Sample(trip.Duration - 0.05).Thrust.Pitch, 0);
            float previous = -2f;
            for (int i = 0; i < 100; i++)
            {
                double time = trip.FaceAt + turn * i / 100;
                FlightSample sample = trip.Sample(time);
                Assert.AreEqual(FlightPhase.FaceForward, sample.Phase);
                Assert.AreEqual(velocity, sample.State.Velocity);
                Assert.Less(Vector2.Distance(slot - velocity * (float)(8 - time), sample.State.Position), 1e-5);
                Assert.AreEqual(Vector2.Zero, sample.Acceleration);
                Assert.AreEqual(0, sample.Thrust.Main);
                Assert.AreEqual(0, sample.Thrust.Lift);
                Assert.AreEqual(0, sample.Thrust.Roll, 1e-6);
                float forward = sample.State.Nose.X * sign;
                Assert.Greater(forward, previous);
                previous = forward;
            }
            FlightSample halfway = trip.Sample(trip.FaceAt + turn / 2);
            Assert.Less(halfway.State.Nose.Z, -0.999);
            Assert.AreEqual(0, halfway.Thrust.Pitch);
            Assert.AreEqual(1, trip.Sample(8).State.Nose.X * sign, 1e-6);
        }

        [TestCase(8, 6, 1)]
        [TestCase(8, 5, 1.2)]
        [TestCase(4, 4, 0.6)]
        public void It_can_glide_in_nose_first_instead_of_stopping(float distance, double seconds, double glide)
        {
            var trip = new DartTrip(default, new FlightState(new Vector2(distance, 0), 0), seconds, Settings, 3, glide: glide);
            Assert.IsFalse(trip.IsHop);
            Assert.IsFalse(trip.Squeezed);
            Assert.AreEqual(seconds - Settings.GlideSeconds, trip.FaceAt, 1e-9);
            float last = float.PositiveInfinity;
            for (double time = trip.FlipAt; time < seconds; time += 0.01)
            {
                FlightSample sample = trip.Sample(time);
                Assert.LessOrEqual(sample.State.Velocity.X, last + 1e-5f, "it speeds up again");
                Assert.GreaterOrEqual(sample.State.Velocity.X, (float)glide - 1e-4f);
                last = sample.State.Velocity.X;
                if (sample.Acceleration != Vector2.Zero) CheckDirection(sample);
                if (time < trip.FaceAt) continue;
                Assert.AreEqual(glide, sample.State.Velocity.X, 1e-5);
                if (time >= trip.FaceAt + Settings.FlipSeconds) Assert.AreEqual(1, sample.State.Nose.X, 1e-5);
            }
            foreach (double time in new[] { trip.FlipAt, trip.BrakeAt, trip.FaceAt, trip.FaceAt + Settings.FlipSeconds, seconds })
                Near(trip.Sample(time - 1e-6).State, trip.Sample(time + 1e-6).State);
            Assert.AreEqual(new Vector2(distance, 0), trip.Sample(seconds).State.Position);
        }

        [Test]
        public void It_never_glides_in_faster_than_it_can_brake_from()
        {
            var trip = new DartTrip(default, new FlightState(new Vector2(8, 0), 0), 8, Settings, glide: 50);
            Assert.Less(trip.Sample(8).State.Velocity.X, 1);
            Assert.Greater(trip.Sample(trip.BrakeAt).State.Velocity.X, trip.Sample(8).State.Velocity.X);
            var hop = new DartTrip(default, new FlightState(new Vector2(0.1f, 0), 0), 1, Settings, glide: 1);
            Assert.IsTrue(hop.IsHop);
            Assert.AreEqual(Vector2.Zero, hop.Sample(1).State.Velocity);
        }

        [Test]
        public void Retimed_it_still_glides_in()
        {
            var trip = new DartTrip(default, new FlightState(new Vector2(12, 0), 0), 8, Settings, glide: 0.8);
            DartTrip next = trip.Retime(2, 9);
            Near(trip.Sample(2).State, next.Sample(0).State);
            Assert.IsFalse(next.IsHop);
            Assert.Greater(next.Sample(9).State.Velocity.X, 0.3f);
        }

        [TestCase(1, 0)]
        [TestCase(0, 1)]
        [TestCase(0, -1)]
        [TestCase(1, -1)]
        public void Hops_tilt_and_use_opposite_faces_of_the_same_nozzles(int x, int y)
        {
            var trip = new DartTrip(default, new FlightState(new Vector2(x, y), 0), 1, Settings);
            for (int sign = 1; sign >= -1; sign -= 2)
            {
                FlightSample sample = trip.Sample(sign > 0 ? 0.3 : 0.7);
                Assert.AreEqual(sign, Math.Sign(sample.Thrust.Lift));
                CheckDirection(sample);
                if (x == 0) Assert.AreEqual(1, sample.State.Nose.X, 1e-5);
            }
        }

        [Test]
        public void A_retimed_stop_does_not_cross_the_destination()
        {
            var start = new FlightState(Vector2.Zero, 0, new Vector2(5, 0));
            var end = new FlightState(new Vector2(0.1f, 0), 0);
            var trip = new DartTrip(start, end, 1, Settings);
            Assert.IsTrue(trip.Squeezed);
            for (int i = 0; i <= 100; i++)
            {
                FlightState state = trip.Sample(i / 100.0).State;
                Assert.LessOrEqual(state.Position.X, 0.100001f);
                Assert.GreaterOrEqual(state.Velocity.X, -1e-6f);
            }
        }

        [Test]
        public void A_hop_at_the_limit_needs_no_squeeze()
        {
            var trip = Run(0.18f, 1);
            Assert.IsFalse(trip.Squeezed);
            Assert.AreEqual(Settings.ThrusterAcceleration, trip.Sample(0.3).Acceleration.Length(), 1e-5);
            Assert.AreEqual(Settings.ThrusterAcceleration, trip.Sample(0.75).Acceleration.Length(), 1e-5);
        }

        [Test]
        public void A_right_turn_uses_roll_and_pitch_and_finishes_level()
        {
            var trip = new DartTrip(new FlightState(Vector2.Zero, Math.PI / 2),
                new FlightState(new Vector2(5, 0), 0), 7, Settings);
            Assert.AreNotEqual(0, trip.Sample(0.05).Thrust.Pitch);
            Assert.AreNotEqual(0, trip.Sample(trip.BurnAt - 0.05).Thrust.Roll);
            Assert.AreEqual(Vector3.UnitX, trip.Sample(trip.BurnAt).State.Nose);
            Assert.AreEqual(-Vector3.UnitZ, trip.Sample(trip.BurnAt).State.Top);
        }

        [Test]
        public void A_return_trip_never_lights_a_cross_axis_port_from_rounding()
        {
            var home = new FlightState(new Vector2(-1, 0), Math.PI);
            var trip = new DartTrip(default, home, 7, Settings);
            FlightSample turn = trip.Sample(trip.FaceAt + 0.1);
            Assert.AreEqual(0, turn.Thrust.Lift);
            Assert.AreEqual(0, turn.Thrust.Roll);
            Assert.Less(turn.Thrust.Pitch, 0);
            var step = new DartTrip(home, new FlightState(new Vector2(-1, -0.2f), Math.PI), 0.9, Settings);
            Assert.AreEqual(0, step.Sample(0.1).Thrust.Pitch, 1e-6);
        }

        [Test]
        public void Every_push_tracks_the_hull_even_after_retiming_mid_flip()
        {
            var trip = Run(8, 8);
            var next = trip.Retime(trip.FlipAt + 0.4, 2);
            for (int i = 0; i < 200; i++)
            {
                FlightSample sample = next.Sample(i / 100.0);
                if (sample.Acceleration != Vector2.Zero) CheckDirection(sample);
                Near(sample.State, next.Sample(i / 100.0 + 1e-6).State);
            }
        }

        [TestCase(-1)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NaN)]
        public void Invalid_inputs_are_rejected(double value)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(1, value));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(1, 3).Sample(value));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FlightSettings(acceleration: value));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FlightSettings(settleDistance: value));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FlightSettings(coastShare: value));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FlightSettings(stagger: value));
        }

        [Test]
        public void Longer_burns_and_quicker_turns_change_nothing_else_about_the_flight()
        {
            var settings = new FlightSettings(9, 3, 0.5, 1.2, 1.1, 0.6, 0.3, 0.04, 0.2);
            Same(new FlightSettings(9, 3, 1.4, 1.2, 1.1, 0.6, 0.3, 0.04, 0.2), settings.WithBurn(1.4));
            Same(new FlightSettings(9, 3, 0.5, 1.2, 0.55, 0.6, 0.15, 0.04, 0.2), settings.Hurried(0.5));
        }

        static void Same(FlightSettings expected, FlightSettings actual)
        {
            foreach (System.Reflection.FieldInfo field in typeof(FlightSettings).GetFields())
                Assert.AreEqual(field.GetValue(expected), field.GetValue(actual), field.Name);
        }

        [TestCase(3.6f, 1.8)]
        [TestCase(4.6f, 2.2)]
        public void Quicker_turns_leave_a_short_trip_time_for_the_main_drive(float distance, double seconds)
        {
            var end = new FlightState(new Vector2(distance, 0), 0);
            Assert.IsTrue(new DartTrip(default, end, seconds, Settings).IsHop);
            Assert.IsFalse(new DartTrip(default, end, seconds, Settings.Hurried(0.5)).IsHop);
        }
    }
}
