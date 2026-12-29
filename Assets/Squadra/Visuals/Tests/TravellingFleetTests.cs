using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>
    /// Exercises a whole fleet from its orbit to where it is taken over: everybody carries on as they orbited, nobody stops,
    /// spins round, dawdles or jumps, and in the end all of them are in formation.
    /// </summary>
    public class TravellingFleetTests
    {
        const float Frame = 1f / 60f;
        const float FleetSpeed = 1.6f;
        const float Clear = 1.3f;

        static readonly WorldOrbit Orbit = new WorldOrbit(0.4f, 0.19f);

        // Everyone where the orbit has them, some a little beside their place.
        static OrbitingDart[] Parked(int darts, int seed)
        {
            var random = new Random(seed);
            var parked = new OrbitingDart[darts];
            for (int i = 0; i < darts; i++)
            {
                float angle = 2f * MathF.PI * i / darts + 0.15f * (float)random.NextDouble();
                parked[i] = new OrbitingDart
                {
                    Angle = angle,
                    Radius = 1.4f + 0.18f * (i % 3),
                    Speed = 0.3f,
                    Laid = 1f,
                    Heading = Orbit.Heading(angle + 0.5f * MathF.PI, 1f),
                    Sway = 0.03f * new Vector2((float)random.NextDouble(), (float)random.NextDouble())
                };
            }
            return parked;
        }

        // Off to a world so far away, where the first Darts stop short of the orbit, or further off if there are defenders.
        static TravellingFleet Leaving(OrbitingDart[] from, float apart, bool home, float course, out FleetFormation formation, out int[] order)
        {
            formation = new FleetFormation(from.Length);
            float distance = MathF.Max(0.3f * (apart - 1.5f), apart - 1.5f - formation.Lead - (home ? 0.1f : 1.5f));
            var schedule = new FleetSchedule(apart / FleetSpeed, distance, formation.Flights, true, home, 1f);
            var fleet = new TravellingFleet(formation, schedule, new Vector2(MathF.Cos(course), MathF.Sin(course)), 1f, 2.5f);
            order = new int[from.Length];
            fleet.SetOut(Orbit, from, order, Clear);
            return fleet;
        }

        static IEnumerable<TestCaseData> Fleets()
        {
            foreach (float course in new[] { 0f, 2.2f, 4.5f })
            {
                yield return new TestCaseData(6, 7.5f, false, course);
                yield return new TestCaseData(12, 8f, false, course);
                yield return new TestCaseData(14, 8f, true, course);
                yield return new TestCaseData(18, 10.3f, true, course);
                yield return new TestCaseData(30, 19f, true, course);
                yield return new TestCaseData(60, 9.5f, false, course);
            }
        }

        [TestCaseSource(nameof(Fleets))]
        public void Everyone_carries_on_from_the_orbit(int darts, float apart, bool home, float course)
        {
            OrbitingDart[] from = Parked(darts, 1);
            TravellingFleet fleet = Leaving(from, apart, home, course, out _, out int[] order);
            var taken = new bool[darts];
            for (int i = 0; i < darts; i++)
            {
                OrbitingDart dart = from[order[i]];
                Assert.That(taken[order[i]], Is.False);
                taken[order[i]] = true;
                fleet.At(i, 0f, out Vector2 position, out Vector2 velocity);
                Vector2 at = Orbit.Seen(dart.Radius * new Vector2(MathF.Cos(dart.Angle), MathF.Sin(dart.Angle)), 1f);
                Assert.That((position - at - dart.Sway).Length(), Is.LessThan(1e-3f));
                Assert.That(MathF.Abs(MathF.IEEERemainder(fleet.Heading(i, 0f, velocity) - dart.Heading, 2f * MathF.PI)), Is.LessThan(1e-3f));
            }
        }

        [TestCaseSource(nameof(Fleets))]
        public void Nobody_stops_spins_round_or_jumps(int darts, float apart, bool home, float course)
        {
            TravellingFleet fleet = Leaving(Parked(darts, 2), apart, home, course, out _, out _);
            for (int i = 0; i < darts; i++)
            {
                fleet.At(i, 0f, out Vector2 last, out Vector2 before);
                float orbiting = before.Length();
                var headings = new List<float> { fleet.Heading(i, 0f, before) };
                for (float time = Frame; time < fleet.Schedule.HandsOver; time += Frame)
                {
                    fleet.At(i, time, out Vector2 position, out Vector2 velocity);
                    Vector2 flown = (position - last) / Frame;
                    Assert.That(flown.Length(), Is.LessThan(2.9f), i + " jumped at " + time);
                    Assert.That(velocity.Length(), Is.GreaterThan(0.75f * orbiting), i + " stopped at " + time);
                    Assert.That((velocity - before).Length() / Frame, Is.LessThan(12f), i + " jerked at " + time);
                    float heading = fleet.Heading(i, time, velocity);
                    headings.Add(heading);
                    if (headings.Count > 6)
                    {
                        float turned = MathF.Abs(MathF.IEEERemainder(heading - headings[^7], 2f * MathF.PI));
                        Assert.That(turned * 180f / MathF.PI, Is.LessThan(25f), i + " spun round at " + time);
                    }
                    last = position;
                    before = velocity;
                }
            }
        }

        [TestCaseSource(nameof(Fleets))]
        public void Everyone_is_in_place_when_the_fleet_is_taken_over(int darts, float apart, bool home, float course)
        {
            TravellingFleet fleet = Leaving(Parked(darts, 3), apart, home, course, out FleetFormation formation, out _);
            var ahead = new Vector2(MathF.Cos(course), MathF.Sin(course));
            var left = new Vector2(-ahead.Y, ahead.X);
            for (int i = 0; i < darts; i++)
            {
                fleet.At(i, fleet.Schedule.HandsOver, out Vector2 position, out Vector2 velocity);
                Vector2 place = formation.Place(i);
                Vector2 off = position - ahead * (fleet.Schedule.Reaches + place.X) - left * place.Y;
                // Rather than dawdle or hurry, on a short way one stays ahead of its place or behind it.
                float further = Vector2.Dot(off, ahead);
                Assert.That(further, Is.InRange(apart < 10f ? -0.65f : -0.1f, apart < 10f ? 0.95f : 0.1f), i + " of " + darts);
                Assert.That((off - further * ahead).Length(), Is.LessThan(apart < 10f ? 0.25f : 0.1f), i + " of " + darts);
                Assert.That(Vector2.Dot(velocity, ahead), Is.EqualTo(fleet.Schedule.Speed).Within(apart < 10f ? 0.35f : 0.1f));
                Assert.That(MathF.Abs(fleet.Turns(i, fleet.Schedule.HandsOver)), Is.LessThan(0.5f));
            }
        }

        [TestCaseSource(nameof(Fleets))]
        public void Nobody_dawdles_while_the_others_catch_up(int darts, float apart, bool home, float course)
        {
            TravellingFleet fleet = Leaving(Parked(darts, 9), apart, home, course, out _, out _);
            for (float time = 1.5f; time < fleet.Schedule.HandsOver; time += Frame)
            {
                float slowest = float.PositiveInfinity, fastest = 0f;
                for (int i = 0; i < darts; i++)
                {
                    fleet.At(i, time, out _, out Vector2 velocity);
                    slowest = MathF.Min(slowest, velocity.Length());
                    fastest = MathF.Max(fastest, velocity.Length());
                }
                Assert.That(slowest, Is.GreaterThan(0.6f), "at " + time);
                Assert.That(fastest / slowest, Is.LessThan(2.25f), "at " + time);
            }
        }

        [TestCaseSource(nameof(Fleets))]
        public void No_flight_ends_up_on_top_of_the_one_ahead_of_it(int darts, float apart, bool home, float course)
        {
            for (int seed = 30; seed < 36; seed++)
            {
                TravellingFleet fleet = Leaving(Parked(darts, seed), apart, home, course, out FleetFormation formation, out _);
                var ahead = new Vector2(MathF.Cos(course), MathF.Sin(course));
                // How far each flight is ahead of its place.
                var further = new float[formation.Flights];
                for (int i = 0; i < darts; i++)
                {
                    int f = formation.Flight(i);
                    fleet.At(i, fleet.Schedule.HandsOver, out Vector2 position, out _);
                    further[f] += (Vector2.Dot(position, ahead) - formation.Place(i).X) / (formation.First(f + 1) - formation.First(f));
                }
                for (int f = 1; f < formation.Flights; f++)
                {
                    int leads = formation.Follows(f);
                    if (leads >= 0) Assert.That(further[f] - further[leads], Is.LessThan(apart < 8f ? 0.45f : 0.2f), f + " behind " + leads);
                }
            }
        }

        [TestCaseSource(nameof(Fleets))]
        public void Once_together_a_flight_moves_as_one(int darts, float apart, bool home, float course)
        {
            TravellingFleet fleet = Leaving(Parked(darts, 10), apart, home, course, out FleetFormation formation, out _);
            int together = 0;
            for (float time = 0f; time < fleet.Schedule.Seconds; time += Frame)
                for (int f = 0; f < formation.Flights; f++)
                {
                    if (!fleet.Together(f, time)) continue;
                    together++;
                    int first = formation.First(f);
                    fleet.At(first, time, out Vector2 leader, out Vector2 leads);
                    FlightSample sample = fleet.Sample(first, time);
                    for (int i = first + 1; i < formation.First(f + 1); i++)
                    {
                        fleet.At(i, time, out Vector2 position, out Vector2 velocity);
                        Assert.That((position - leader - fleet.Beside(i)).Length(), Is.LessThan(1e-3f), i + " at " + time);
                        Assert.That((velocity - leads).Length(), Is.LessThan(1e-3f), i + " at " + time);
                        Assert.That(MathF.IEEERemainder(fleet.Heading(i, time, velocity) - fleet.Heading(first, time, leads), 2f * MathF.PI),
                            Is.Zero.Within(1e-3f), i + " at " + time);
                        FlightSample other = fleet.Sample(i, time);
                        Assert.That(other.Thrust.Main, Is.EqualTo(sample.Thrust.Main).Within(1e-3), i + " at " + time);
                        Assert.That(other.Heat, Is.EqualTo(sample.Heat).Within(1e-3), i + " at " + time);
                        Assert.That((other.State.Rotation - sample.State.Rotation).Length(), Is.LessThan(1e-3f), i + " at " + time);
                    }
                }
            if (apart > 15f) Assert.That(together, Is.GreaterThan(0));
        }

        [TestCase(12, 8f)]
        [TestCase(20, 8.8f)]
        [TestCase(30, 19f)]
        public void Into_a_battle_the_fleet_never_slows_down_as_a_whole(int darts, float apart)
        {
            TravellingFleet fleet = Leaving(Parked(darts, 4), apart, false, 0.5f, out _, out _);
            float fastest = 0f;
            for (float time = 0f; time < fleet.Schedule.HandsOver; time += Frame)
            {
                float mean = 0f;
                for (int i = 0; i < darts; i++)
                {
                    fleet.At(i, time, out _, out Vector2 velocity);
                    mean += velocity.Length() / darts;
                }
                fastest = MathF.Max(fastest, mean);
                Assert.That(mean, Is.GreaterThan(0.93f * fastest), "at " + time);
            }
        }

        [Test]
        public void Neighbours_in_the_orbit_fly_in_the_same_flight()
        {
            OrbitingDart[] from = Parked(24, 5);
            Leaving(from, 10f, false, 1f, out FleetFormation formation, out int[] order);
            int together = 0;
            var flightOf = new int[24];
            for (int i = 0; i < 24; i++) flightOf[order[i]] = formation.Flight(i);
            for (int i = 0; i < 24; i++)
                if (flightOf[i] == flightOf[(i + 1) % 24]) together++;
            // Five flights have only so many borders between them.
            Assert.That(together, Is.GreaterThanOrEqualTo(24 - 2 * formation.Flights));
        }

        [Test]
        public void Defenders_can_leave_straight_from_a_battle()
        {
            var from = new OrbitingDart[9];
            for (int i = 0; i < from.Length; i++)
            {
                float angle = 0.7f * i;
                from[i] = new OrbitingDart
                {
                    Free = true,
                    Position = 1.9f * new Vector2(MathF.Cos(angle), 0.6f * MathF.Sin(angle)),
                    Velocity = 1.7f * new Vector2(-MathF.Sin(angle), MathF.Cos(angle)),
                    Heading = angle + 0.5f * MathF.PI,
                    Laid = 0.2f
                };
            }
            TravellingFleet fleet = Leaving(from, 9f, false, 2f, out _, out int[] order);
            for (int i = 0; i < from.Length; i++)
            {
                fleet.At(i, 0f, out Vector2 position, out Vector2 velocity);
                Assert.That((position - from[order[i]].Position).Length(), Is.LessThan(1e-3f));
                Assert.That((velocity - from[order[i]].Velocity).Length(), Is.LessThan(1e-3f));
                for (float time = 0f; time < fleet.Schedule.HandsOver; time += Frame)
                {
                    fleet.At(i, time, out position, out velocity);
                    Assert.That(float.IsFinite(position.X + position.Y));
                    Assert.That(velocity.Length(), Is.GreaterThan(0.5f), i + " at " + time);
                }
            }
        }

        [TestCase(1, 1.6f)]
        [TestCase(2, 2f)]
        [TestCase(12, 3f)]
        [TestCase(60, 4f)]
        public void Worlds_side_by_side_break_nothing(int darts, float apart)
        {
            foreach (bool home in new[] { false, true })
            {
                TravellingFleet fleet = Leaving(Parked(darts, 6), apart, home, 1f, out _, out _);
                for (int i = 0; i < darts; i++)
                {
                    fleet.At(i, 0f, out Vector2 last, out _);
                    for (float time = Frame; time <= fleet.Schedule.Seconds; time += Frame)
                    {
                        fleet.At(i, time, out Vector2 position, out Vector2 velocity);
                        Assert.That((position - last).Length() / Frame, Is.LessThan(4f), i + " jumped at " + time);
                        Assert.That(float.IsFinite(fleet.Heading(i, time, velocity)));
                        FlightSample sample = fleet.Sample(i, time);
                        Assert.That(sample.Thrust.Main, Is.InRange(0.0, 1.0));
                        last = position;
                    }
                }
            }
        }

        // A moon circles so close to its planet that the bends out of the orbit take longer than the way.
        [TestCase(9, 2f)]
        [TestCase(12, 2.4f)]
        [TestCase(12, 3f)]
        public void On_a_hop_nobody_snaps_round(int darts, float apart)
        {
            for (int seed = 0; seed < 8; seed++)
            {
                TravellingFleet fleet = Leaving(Parked(darts, 20 + seed), apart, false, 0.8f * seed, out _, out _);
                for (int i = 0; i < darts; i++)
                {
                    var headings = new List<float>();
                    fleet.At(i, 0f, out _, out Vector2 orbiting);
                    for (float time = 0f; time < fleet.Schedule.HandsOver; time += Frame)
                    {
                        fleet.At(i, time, out _, out Vector2 velocity);
                        Assert.That(velocity.Length(), Is.GreaterThan(0.75f * orbiting.Length()), i + " stopped at " + time);
                        headings.Add(fleet.Heading(i, time, velocity));
                        if (headings.Count < 7) continue;
                        float turned = MathF.Abs(MathF.IEEERemainder(headings[^1] - headings[^7], 2f * MathF.PI));
                        Assert.That(turned * 180f / MathF.PI, Is.LessThan(38f), i + " snapped round at " + time);
                    }
                }
            }
        }

        [Test]
        public void Without_an_orbit_to_leave_it_is_under_way_in_formation()
        {
            var formation = new FleetFormation(12);
            var schedule = new FleetSchedule(6f, 9f, formation.Flights, false, false, 1f);
            var fleet = new TravellingFleet(formation, schedule, Vector2.UnitX, 1f, 2.5f);
            for (float time = 0f; time < schedule.Seconds; time += 0.1f)
            {
                fleet.At(0, time, out Vector2 leader, out Vector2 velocity);
                Assert.That(velocity.X, Is.GreaterThan(0.4f));
                for (int i = 1; i < 12; i++)
                {
                    fleet.At(i, time, out Vector2 position, out _);
                    Assert.That((position - leader - formation.Place(i) + formation.Place(0)).Length(), Is.LessThan(1e-3f));
                }
            }
        }

        [Test]
        public void A_fight_at_home_calls_off_the_turning_over()
        {
            TravellingFleet fleet = Leaving(Parked(18, 7), 19f, true, 0f, out _, out _);
            Assert.That(fleet.Schedule.TurnsOver);
            float called = 0.5f * (fleet.Away + fleet.Schedule.FlipsAt(0));
            fleet.At(3, called, out Vector2 before, out Vector2 was);
            fleet.Charge(called);
            Assert.That(fleet.Schedule.TurnsOver, Is.False);
            fleet.At(3, called, out Vector2 after, out Vector2 now);
            Assert.That((after - before).Length(), Is.LessThan(1e-3f));
            Assert.That((now - was).Length(), Is.LessThan(1e-3f));
            for (float time = called; time < fleet.Schedule.HandsOver; time += Frame)
            {
                FlightSample sample = fleet.Sample(3, time);
                Assert.That(Vector3.Transform(Vector3.UnitX, sample.State.Rotation).X, Is.EqualTo(1f).Within(1e-4f), "at " + time);
            }
        }

        [Test]
        public void Once_a_flight_turns_over_the_fleet_sees_it_through()
        {
            TravellingFleet fleet = Leaving(Parked(18, 8), 19f, true, 0f, out _, out _);
            fleet.Charge(fleet.Schedule.FlipsAt(0) + 0.1f);
            Assert.That(fleet.Schedule.TurnsOver);
        }
    }
}
