using System;
using System.Numerics;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>
    /// Exercises how a flight comes along its course: in time, steadily, with the drive lit only where it burns.
    /// </summary>
    public class FleetTripTests
    {
        const float Step = 1f / 120f;
        const float Heat = 2.5f;
        const float Pace = 0.5f;

        // Its middle flies from around the world it leaves to short of the other one. The time it has is that from world to world.
        static FleetSchedule For(float apart, bool home) =>
            new FleetSchedule(apart / 1.6f, MathF.Max(0.3f * apart, apart - (home ? 2.5f : 3.9f)), 4, true, home, 1f);

        static FleetTrip Second(FleetSchedule schedule) => new FleetTrip(schedule, 1, schedule.Follows, -0.4f, Pace);

        // How far a hull has turned over: 0 nose first, 1 tail first.
        static float Over(in FlightSample sample) => 0.5f - 0.5f * Vector3.Transform(Vector3.UnitX, sample.State.Rotation).X;

        [TestCase(5.5f, false)]
        [TestCase(8f, false)]
        [TestCase(8f, true)]
        [TestCase(10.3f, true)]
        [TestCase(30f, true)]
        [TestCase(30f, false)]
        public void It_is_where_it_should_be_when_it_is_taken_over(float apart, bool home)
        {
            FleetSchedule schedule = For(apart, home);
            FleetTrip trip = Second(schedule);
            trip.At(schedule.HandsOver, out float along, out float velocity, out _);
            Assert.That(along, Is.EqualTo(schedule.Reaches - trip.Behind).Within(2e-3f));
            Assert.That(velocity, Is.EqualTo(schedule.Speed).Within(1e-3f));
            trip.At(schedule.Seconds, out along, out _, out _);
            Assert.That(along, Is.EqualTo(schedule.Distance - trip.Behind).Within(0.05f));
            // On all but the shortest ways there is time enough to be right in its place.
            if (apart > 6f) Assert.That(trip.Behind, Is.Zero.Within(1e-3f));
        }

        [TestCase(8f, false)]
        [TestCase(8f, true)]
        [TestCase(19f, true)]
        public void It_rather_travels_out_of_its_place_than_dawdles_or_hurries(float apart, bool home)
        {
            FleetSchedule schedule = For(apart, home);
            foreach (float from in new[] { -4f, -1f, 0f, 1f, 4f })
            {
                var trip = new FleetTrip(schedule, 1, schedule.Follows, from, Pace);
                Assert.That(trip.Cruise, Is.InRange(schedule.Slowest, schedule.Fastest), "from " + from);
                trip.At(schedule.HandsOver, out float along, out _, out _);
                Assert.That(along, Is.EqualTo(schedule.Reaches - trip.Behind).Within(2e-3f));
                if (from <= -4f) Assert.That(trip.Behind, Is.GreaterThan(0f));
                if (from >= 4f) Assert.That(trip.Behind, Is.LessThan(0f));
            }
        }

        [TestCase(0.3f)]
        [TestCase(-0.3f)]
        public void It_travels_ahead_of_its_place_or_behind_it_if_told(float further)
        {
            FleetSchedule schedule = For(13f, false);
            var trip = new FleetTrip(schedule, 1, schedule.Follows, -0.4f, Pace, further);
            Assert.That(trip.Behind, Is.EqualTo(-further).Within(1e-3f));
            trip.At(schedule.HandsOver, out float along, out _, out _);
            Assert.That(along, Is.EqualTo(schedule.Reaches + further).Within(2e-3f));
        }

        [Test]
        public void Under_way_already_it_is_in_its_place()
        {
            var schedule = new FleetSchedule(2f, 1.2f, 4, false, false, 1f);
            Assert.That(new FleetTrip(schedule, 1, 0f, 0f, 0f).Behind, Is.Zero);
        }

        [TestCase(8f, false)]
        [TestCase(19f, false)]
        [TestCase(19f, true)]
        public void It_knows_when_all_its_Darts_do_the_same(float apart, bool home)
        {
            const float Late = 0.4f, TurnsLate = 0.2f;
            FleetTrip trip = Second(For(apart, home));
            int alike = 0, all = 0;
            for (float time = 0f; time < apart / 1.6f; time += Step)
            {
                all++;
                if (!trip.Alike(time, Late, TurnsLate, Heat)) continue;
                alike++;
                FlightSample first = trip.Sample(time, 0f, 0f, Heat), last = trip.Sample(time, Late, TurnsLate, Heat);
                Assert.That(last.Phase, Is.EqualTo(first.Phase), "at " + time);
                Assert.That(last.Thrust.Main, Is.EqualTo(first.Thrust.Main).Within(1e-4), "at " + time);
                Assert.That(last.Thrust.Pitch, Is.EqualTo(first.Thrust.Pitch).Within(1e-4), "at " + time);
                Assert.That(last.Heat, Is.EqualTo(first.Heat).Within(1e-4), "at " + time);
                Assert.That(Over(last), Is.EqualTo(Over(first)).Within(1e-4f), "at " + time);
            }
            if (apart > 10f) Assert.That(alike, Is.GreaterThan(all / 3));
        }

        [TestCase(5.5f, false)]
        [TestCase(8f, true)]
        [TestCase(10.3f, true)]
        [TestCase(30f, false)]
        [TestCase(1f, false)]
        public void It_flies_steadily_and_never_back(float apart, bool home)
        {
            FleetSchedule schedule = For(apart, home);
            FleetTrip trip = Second(schedule);
            trip.At(0f, out float last, out float before, out float pushed);
            // On the shortest way its speed changes within a few steps.
            float tolerance = apart < 2f ? 1f : 0.3f;
            for (float time = Step; time < schedule.Seconds; time += Step)
            {
                trip.At(time, out float along, out float velocity, out float push);
                Assert.That((along - last) / Step, Is.EqualTo(0.5f * (before + velocity)).Within(0.02f), "jumped at " + time);
                Assert.That((velocity - before) / Step, Is.EqualTo(0.5f * (pushed + push)).Within(tolerance), "at " + time);
                Assert.That(velocity, Is.GreaterThanOrEqualTo(0f), "went back at " + time);
                last = along;
                before = velocity;
                pushed = push;
            }
        }

        [TestCase(8f)]
        [TestCase(30f)]
        public void Into_a_battle_it_only_ever_gets_faster(float apart)
        {
            FleetSchedule schedule = For(apart, false);
            FleetTrip trip = Second(schedule);
            float last = 0f;
            for (float time = 0f; time < schedule.HandsOver; time += Step)
            {
                FlightSample sample = trip.Sample(time, 0f, 0f, Heat);
                Assert.That(sample.State.Velocity.X, Is.GreaterThanOrEqualTo(last - 1e-4f), "slower at " + time);
                Assert.That(Over(sample), Is.Zero, "not nose first at " + time);
                last = sample.State.Velocity.X;
            }
        }

        [Test]
        public void On_a_long_way_home_it_burns_coasts_turns_over_and_brakes_once()
        {
            FleetSchedule schedule = For(19f, true);
            FleetTrip trip = Second(schedule);
            var phases = new System.Collections.Generic.List<FlightPhase>();
            for (float time = 0f; time < schedule.Seconds; time += Step)
            {
                FlightSample sample = trip.Sample(time, 0f, 0f, Heat);
                if (phases.Count == 0 || phases[^1] != sample.Phase) phases.Add(sample.Phase);
                if (sample.Phase == FlightPhase.Brake) Assert.That(Over(sample), Is.EqualTo(1f).Within(1e-3f), "at " + time);
                if (sample.Phase == FlightPhase.Coast) Assert.That(sample.Thrust.Main, Is.LessThanOrEqualTo(0.08), "lit at " + time);
                if (sample.Phase == FlightPhase.Flip || sample.Phase == FlightPhase.FaceForward)
                    Assert.That(sample.Thrust.Main, Is.Zero, "burned while turning at " + time);
            }
            Assert.That(phases, Is.EqualTo(new[]
            {
                FlightPhase.Turn, FlightPhase.Burn, FlightPhase.Coast, FlightPhase.Flip, FlightPhase.Brake,
                FlightPhase.FaceForward, FlightPhase.Coast
            }));
            Assert.That(Over(trip.Sample(schedule.HandsOver, 0f, 0f, Heat)), Is.Zero.Within(1e-3f));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Its_burns_are_seen(bool home)
        {
            FleetSchedule schedule = For(19f, home);
            FleetTrip trip = Second(schedule);
            double first = 0, second = 0;
            for (float time = 0f; time < schedule.Seconds; time += Step)
            {
                double main = trip.Sample(time, 0f, 0f, Heat).Thrust.Main;
                Assert.That(main, Is.InRange(0.0, 1.0));
                if (time < 0.5f * schedule.Seconds) first = Math.Max(first, main);
                else second = Math.Max(second, main);
            }
            Assert.That(first, Is.GreaterThan(0.5));
            Assert.That(second, Is.GreaterThan(0.3));
        }

        [Test]
        public void Its_engines_cool_down_again()
        {
            FleetSchedule schedule = For(30f, false);
            FleetTrip trip = Second(schedule);
            float hot = (float)trip.Sample(schedule.Follows + 0.5f * schedule.Surge, 0f, 0f, Heat).Heat;
            Assert.That(hot, Is.GreaterThan(0.5f));
            Assert.That(trip.Sample(schedule.Follows + 0.5f * schedule.Surge + Heat, 0f, 0f, Heat).Heat, Is.Zero.Within(1e-3));
        }
    }
}
