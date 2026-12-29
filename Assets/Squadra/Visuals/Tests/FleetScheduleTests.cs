using System;
using System.Numerics;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>Exercises what a fleet has time for on its way, and how fast it is when it is taken over.</summary>
    public class FleetScheduleTests
    {
        // Its middle flies from around the world it leaves to short of the other one, and shorter still of defenders. The time
        // it has is that from world to world.
        static FleetSchedule For(float apart, int flights, bool home) =>
            new FleetSchedule(apart / 1.6f, MathF.Max(0.3f * apart, apart - (home ? 2.5f : 3.9f)), flights, true, home, 1f);

        [TestCase(10.3f, true, true)]
        [TestCase(19f, true, true)]
        [TestCase(19f, false, false)]
        [TestCase(8f, true, false)]
        public void Only_a_fleet_that_comes_home_and_has_the_time_turns_over(float apart, bool home, bool turnsOver)
        {
            Assert.That(For(apart, 4, home).TurnsOver, Is.EqualTo(turnsOver));
        }

        [TestCase(1)]
        [TestCase(4)]
        [TestCase(9)]
        [TestCase(26)]
        public void No_more_than_a_quarter_of_its_flights_are_seen_edge_on_at_once(int flights)
        {
            FleetSchedule schedule = For(19f, flights, true);
            Assert.That(schedule.TurnsOver);
            // Between 60 and 120 degrees of the half-turn a hull is little more than a line.
            float edge = 0.25f * schedule.FlipSeconds;
            int most = 0;
            for (float time = 0f; time < schedule.Seconds; time += 0.01f)
            {
                int now = 0;
                for (int f = 0; f < flights; f++)
                    if (MathF.Abs(time - schedule.FlipsAt(f) - 0.5f * schedule.FlipSeconds) < 0.5f * edge) now++;
                most = Math.Max(most, now);
            }
            Assert.That(most, Is.LessThanOrEqualTo((int)MathF.Ceiling(0.25f * flights)));
        }

        [TestCase(1, 19f)]
        [TestCase(4, 10.3f)]
        [TestCase(26, 19f)]
        public void Everyone_is_nose_first_again_before_the_fleet_is_taken_over(int flights, float apart)
        {
            FleetSchedule schedule = For(apart, flights, true);
            Assert.That(schedule.TurnsOver);
            Assert.That(schedule.FlipsAt(0), Is.GreaterThan(1.8f));
            float last = schedule.Changes(flights - 1) + schedule.Change + schedule.FlipSeconds;
            Assert.That(last, Is.LessThanOrEqualTo(schedule.HandsOver + 1e-3f));
            Assert.That(schedule.LevelSeconds, Is.InRange(0.6f, 1.6f));
        }

        // The Darts of a flight turn over one after the other, so the last one of the last flight is the one to wait for.
        [TestCase(3, 10.3f)]
        [TestCase(14, 13f)]
        [TestCase(30, 19f)]
        [TestCase(40, 13f)]
        [TestCase(200, 19f)]
        public void Every_single_Dart_is_level_when_the_fleet_is_taken_over(int darts, float apart)
        {
            var formation = new FleetFormation(darts);
            FleetSchedule schedule = For(apart, formation.Flights, true);
            Assert.That(schedule.TurnsOver);
            var fleet = new TravellingFleet(formation, schedule, Vector2.UnitX, schedule.FlipSeconds, 2.5f);
            for (int i = 0; i < darts; i++)
            {
                FlightSample sample = fleet.Sample(i, schedule.HandsOver);
                Vector3 nose = Vector3.Transform(Vector3.UnitX, sample.State.Rotation);
                float off = MathF.Acos(Math.Clamp(nose.X, -1f, 1f)) * 180f / MathF.PI;
                Assert.That(off, Is.LessThan(0.1f), i + " of " + darts);
                Assert.That(sample.Phase, Is.EqualTo(FlightPhase.Coast), i + " of " + darts);
            }
        }

        [TestCase(7f)]
        [TestCase(8f)]
        [TestCase(13f)]
        [TestCase(30f)]
        public void It_comes_into_a_battle_fast(float apart)
        {
            FleetSchedule schedule = For(apart, 4, false);
            Assert.That(schedule.Speed, Is.InRange(1.35f, 1.9f));
            Assert.That(schedule.Reaches, Is.LessThan(schedule.Distance));
            Assert.That(schedule.LevelSeconds, Is.LessThanOrEqualTo(1.6f));
        }

        [TestCase(5f, false)]
        [TestCase(8f, false)]
        [TestCase(8f, true)]
        [TestCase(19f, false)]
        [TestCase(19f, true)]
        public void Nobody_is_to_dawdle_or_to_be_twice_as_fast_as_the_slowest(float apart, bool home)
        {
            FleetSchedule schedule = For(apart, 4, home);
            Assert.That(schedule.Slowest, Is.GreaterThan(0.6f));
            Assert.That(schedule.Fastest, Is.GreaterThan(schedule.Slowest));
            Assert.That(schedule.Fastest, Is.LessThanOrEqualTo(2f * schedule.Slowest + 1e-4f));
            // Who comes to fight is fastest in the end.
            if (!home) Assert.That(schedule.Fastest, Is.LessThanOrEqualTo(schedule.Speed + 1e-4f));
        }

        [TestCase(0.2f)]
        [TestCase(1f)]
        [TestCase(2.5f)]
        public void The_shortest_way_still_makes_sense(float apart)
        {
            foreach (bool home in new[] { false, true })
            {
                FleetSchedule schedule = For(apart, 26, home);
                Assert.That(schedule.TurnsOver, Is.False);
                Assert.That(float.IsFinite(schedule.Speed));
                Assert.That(schedule.Speed, Is.GreaterThan(0f));
                Assert.That(schedule.LevelSeconds, Is.InRange(0f, 0.36f * schedule.Seconds));
                Assert.That(schedule.Changes(25), Is.GreaterThan(25 * schedule.Follows));
            }
        }
    }
}
