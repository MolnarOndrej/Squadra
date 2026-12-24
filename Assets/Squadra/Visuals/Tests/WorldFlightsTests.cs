using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>Exercises whole flights at a world: setting out, fighting, losses, coming home and landing.</summary>
    public class WorldFlightsTests
    {
        const float Step = 1f / 60f;
        const float Body = 1f;

        static FlightSpace Room(float tilt = 0.4f, float roll = 0.19f, float body = Body) => new FlightSpace
        {
            Orbit = new WorldOrbit(tilt, roll),
            Ring = body + 0.6f,
            Clear = body + 0.19f,
            Way = -1f,
            Pace = 0.5f
        };

        sealed class Scene
        {
            public readonly FlightSpace Space;
            public readonly WorldFlights Flights = new WorldFlights();
            public readonly List<FlownDart> Home = new List<FlownDart>();
            public readonly List<FlownDart> Others = new List<FlownDart>();
            int next;

            public Scene(FlightSpace space)
            {
                Space = space;
                Flights.Set(space);
            }

            public IEnumerable<FlownDart> All => Home.Concat(Others);

            public void Park(int count)
            {
                for (int i = 0; i < count; i++)
                {
                    float angle = 2f * MathF.PI * (i + 0.3f * MathF.Sin(5f * i)) / count;
                    float radius = Space.Ring + 0.12f * MathF.Sin(3f * i);
                    var place = radius * new Vector2(MathF.Cos(angle), MathF.Sin(angle));
                    var velocity = Space.Way * Space.Pace * new Vector2(-MathF.Sin(angle), MathF.Cos(angle));
                    Home.Add(Dart(Space.Orbit.Seen(place, 1f), Space.Orbit.Seen(velocity, 1f), Space.Orbit.Behind(place, 1f)));
                }
            }

            public void Come(int count, float from, float away)
            {
                var way = -new Vector2(MathF.Cos(from), MathF.Sin(from));
                var left = new Vector2(-way.Y, way.X);
                for (int i = 0; i < count; i++)
                {
                    int across = (int)MathF.Ceiling(MathF.Sqrt(count));
                    Vector2 at = -way * (away + 0.33f * (i / across)) + left * 0.33f * (i % across - 0.5f * (across - 1));
                    Others.Add(Dart(at, 1.3f * way, false));
                }
            }

            FlownDart Dart(Vector2 at, Vector2 velocity, bool beyond) => new FlownDart
            {
                Id = ++next,
                Here = true,
                Beyond = beyond,
                Pilot = new DartPilot { Position = at, Velocity = velocity, Heading = MathF.Atan2(velocity.Y, velocity.X) }
            };

            public void Battle(int home, int others, float from)
            {
                Park(home);
                Come(others, from, 4.4f);
                Flights.Prepare(from, Space.Clear - 0.19f, home, others, 1.6f, 0.4f);
                Flights.Scramble(Home);
                Flights.Enter(Others, false, -new Vector2(MathF.Cos(from), MathF.Sin(from)), 1.3f, 1.6f);
                Flights.Engage(false);
            }

            public void Fly(float seconds, Action check = null)
            {
                for (int i = 0; i < seconds / Step; i++)
                {
                    var before = All.ToDictionary(d => d.Id, d => (d.Pilot, d.Beyond));
                    Flights.Fly(Step);
                    foreach (FlownDart dart in All)
                    {
                        if (dart.Flight == null) continue;
                        (DartPilot pilot, bool beyond) = before[dart.Id];
                        Assert.That(Vector2.Distance(dart.Pilot.Position, pilot.Position), Is.LessThan(3.7f * Step), "it jumps");
                        Assert.That(MathF.Abs(MathF.IEEERemainder(dart.Pilot.Heading - pilot.Heading, 2f * MathF.PI)),
                            Is.LessThan(1.01f * DartPilot.TopTurn * Step), "it spins");
                        if (dart.Beyond != beyond)
                            Assert.That(dart.Pilot.Position.Length(), Is.GreaterThan(Space.Clear), "it passes through the world");
                    }
                    check?.Invoke();
                }
            }
        }

        static float Bearing(in DartPilot pilot, Vector2 to) =>
            MathF.Abs(MathF.IEEERemainder(MathF.Atan2(to.Y - pilot.Position.Y, to.X - pilot.Position.X) - pilot.Heading, 2f * MathF.PI));

        [Test]
        public void Setting_out_moves_nobody_at_once([Values(5, 12, 34)] int count)
        {
            var scene = new Scene(Room());
            scene.Park(count);
            Vector2[] before = scene.Home.Select(d => d.Pilot.Position).ToArray();
            scene.Flights.Prepare(0.5f, Body, count, count, 2.6f, 0.4f);
            scene.Flights.Scramble(scene.Home);
            Assert.That(scene.Home.Select(d => d.Pilot.Position), Is.EqualTo(before));
            Assert.That(scene.Home.All(d => d.Flight != null));
            Assert.That(scene.Flights.Defending.Sum(f => f.Count), Is.EqualTo(count));
            Assert.That(scene.Flights.Defending.Max(f => f.Count), Is.LessThanOrEqualTo(FlightSeats.Most));
        }

        [TestCase(5, 5, 0.1f)]
        [TestCase(12, 9, 2.4f)]
        [TestCase(24, 34, -1.2f)]
        [TestCase(50, 50, 3.1f)]
        public void Both_sides_meet_soon_after_the_battle_begins(int home, int others, float from)
        {
            var scene = new Scene(Room());
            scene.Battle(home, others, from);
            scene.Fly(1.6f);
            float aimed = 0f, seen = 0f;
            scene.Fly(1.5f, () =>
            {
                foreach (FlownDart dart in scene.All)
                {
                    seen++;
                    List<FlownDart> foes = scene.Home.Contains(dart) ? scene.Others : scene.Home;
                    if (foes.Any(f => Vector2.Distance(f.Pilot.Position, dart.Pilot.Position) < 2.2f && Bearing(dart.Pilot, f.Pilot.Position) < 0.25f)) aimed++;
                }
            });
            Assert.That(aimed / seen, Is.GreaterThan(0.15f), "enough of them have an enemy ahead");
        }

        [TestCase(5, 5, 0.1f)]
        [TestCase(12, 9, 2.4f)]
        [TestCase(34, 24, 2.8f)]
        [TestCase(12, 36, 0.3f)]
        [TestCase(58, 52, -0.2f)]
        public void The_first_charge_comes_with_the_battle_and_not_before_it(int home, int others, float from)
        {
            var scene = new Scene(Room());
            scene.Battle(home, others, from);
            float Between() => scene.Home.Min(h => scene.Others.Min(o => Vector2.Distance(h.Pilot.Position, o.Pilot.Position)));
            scene.Fly(1.3f);
            Assert.That(Between(), Is.GreaterThan(0.6f), "nobody meets in silence");
            float least = 9f;
            scene.Fly(0.7f, () => least = MathF.Min(least, Between()));
            Assert.That(least, Is.LessThan(0.5f), "they meet when the guns begin");
        }

        [Test]
        public void A_fleet_parts_without_crossing_itself([Values(18, 24, 40)] int others, [Values(0f, 0.7f, 2.8f, -1.9f)] float from)
        {
            var scene = new Scene(Room());
            scene.Battle(34, others, from);
            var left = new Vector2(MathF.Sin(from), -MathF.Cos(from));
            DartFlight[] sides = scene.Flights.Attacking.OrderByDescending(f => Vector2.Dot(f.Position, left)).ToArray();
            scene.Fly(1.5f, () =>
            {
                foreach (DartFlight one in sides)
                {
                    foreach (DartFlight other in sides)
                    {
                        if (Array.IndexOf(sides, one) > Array.IndexOf(sides, other)) continue;
                        if (Vector2.Distance(one.Position, other.Position) > 0.5f) continue;
                        Assert.That(Vector2.Dot(one.Position - other.Position, left), Is.GreaterThan(-0.3f));
                    }
                }
            });
        }

        [Test]
        public void A_flight_without_an_enemy_goes_over_to_the_others()
        {
            var scene = new Scene(Room());
            scene.Battle(34, 24, 2.8f);
            scene.Fly(2.4f);
            // One side of the battle is won: only those who came in on the left are left there.
            var left = new Vector2(MathF.Sin(2.8f), -MathF.Cos(2.8f));
            foreach (FlownDart dart in scene.Others.Where(d => Vector2.Dot(d.Pilot.Position, left) < 0f).ToArray())
            {
                dart.Leave();
                scene.Others.Remove(dart);
            }
            Assert.That(scene.Others, Is.Not.Empty);
            scene.Fly(4f);
            Assert.That(scene.Flights.Defending.Min(f => Vector2.Dot(f.Position, left)), Is.GreaterThan(-0.4f), "nobody flies round an empty place");
        }

        [Test]
        public void Neither_part_of_a_battle_is_over_long_before_the_other()
        {
            var scene = new Scene(Room());
            scene.Battle(50, 50, 0f);
            scene.Fly(2.2f);
            int Below() => scene.Others.Count(d => d.Flight.Position.Y < 0f);
            int below = Below(), above = 50 - below;
            Assert.That(Math.Min(below, above), Is.GreaterThan(14));
            for (int i = 0; i < 25; i++)
            {
                FlownDart fallen = scene.Flights.Fallen(false, 0);
                fallen.Leave();
                scene.Others.Remove(fallen);
            }
            Assert.That(Below(), Is.GreaterThan(below / 4));
            Assert.That(25 - Below(), Is.GreaterThan(above / 4));
        }

        [TestCase(-0.5f)]
        [TestCase(-0.7f)]
        [TestCase(-2.6f)]
        public void A_battle_keeps_off_the_counts_below_its_world(float from)
        {
            var scene = new Scene(Room());
            scene.Battle(24, 24, from);
            scene.Fly(2.4f);
            int over = 0, all = 0;
            scene.Fly(3f, () =>
            {
                foreach (FlownDart dart in scene.All)
                {
                    Vector2 at = dart.Pilot.Position;
                    all++;
                    if (MathF.Abs(at.X) < 0.9f && at.Y < -1.65f && at.Y > -2.3f) over++;
                }
            });
            Assert.That(over, Is.LessThan(0.02f * all));
        }

        [Test]
        public void The_next_charge_comes_when_somebody_falls([Values(0.05f, 0.2f, 0.45f, 0.7f, 1f, 1.4f, 2.5f, 5f)] float every)
        {
            float charges = WorldFlights.Charges(every);
            Assert.That(charges, Is.InRange(1f, 1.7f));
            float share = charges > every ? charges / every : every / charges;
            Assert.That(share, Is.EqualTo(MathF.Round(share)).Within(0.01f), "one of them comes at every turn of the other");
        }

        [TestCase(5, 5)]
        [TestCase(24, 34)]
        [TestCase(50, 50)]
        public void A_battle_stays_near_its_world_and_in_motion(int home, int others)
        {
            var scene = new Scene(Room());
            scene.Battle(home, others, 0.4f);
            scene.Fly(2.6f);
            scene.Fly(4f, () =>
            {
                foreach (FlownDart dart in scene.All)
                {
                    Assert.That(dart.Pilot.Position.Length(), Is.LessThan(4.4f));
                    if (dart.Flight.Task == FlightTask.Fights) Assert.That(dart.Pilot.Velocity.Length(), Is.GreaterThan(0.4f));
                }
            });
            Assert.That(scene.All.Count(d => d.Flight.Task == FlightTask.Fights), Is.EqualTo(home + others));
        }

        [Test]
        public void Those_who_fly_together_do_not_overlap()
        {
            var scene = new Scene(Room());
            scene.Battle(24, 24, 0.4f);
            scene.Fly(3f);
            int close = 0, all = 0;
            scene.Fly(3f, () =>
            {
                foreach (FlownDart dart in scene.All)
                {
                    all++;
                    if (dart.Flight.Darts.Any(d => d != dart && Vector2.Distance(d.Pilot.Position, dart.Pilot.Position) < 0.14f)) close++;
                }
            });
            Assert.That((float)close / all, Is.LessThan(0.02f));
        }

        [Test]
        public void The_one_struck_falls_and_otherwise_flights_go_one_after_another()
        {
            var scene = new Scene(Room());
            scene.Battle(24, 24, 0.4f);
            scene.Fly(2.4f);
            FlownDart struck = scene.Others[7];
            Assert.That(scene.Flights.Fallen(false, struck.Id), Is.SameAs(struck));

            struck.Here = false;
            Assert.That(scene.Flights.Fallen(false, struck.Id), Is.Not.SameAs(struck), "its fleet has yet to arrive");
            struck.Here = true;

            int begun = scene.Flights.Attacking.Count;
            for (int left = 24; left > 0; left--)
            {
                FlownDart fallen = scene.Flights.Fallen(false, 0);
                Assert.That(fallen, Is.Not.Null);
                fallen.Leave();
                scene.Others.Remove(fallen);
                scene.Fly(0.1f);
                Assert.That(scene.Flights.Attacking.Sum(f => f.Count), Is.EqualTo(left - 1));
                Assert.That(scene.Flights.Attacking.Count(f => f.Count is > 0 and < 3), Is.LessThanOrEqualTo(3), "they do not all thin out together");
            }
            Assert.That(begun, Is.GreaterThan(3));
            Assert.That(scene.Flights.Attacking, Is.Empty);
            Assert.That(scene.Flights.Fallen(false, 0), Is.Null);
        }

        [TestCase(4, 0.4f)]
        [TestCase(17, 2.2f)]
        [TestCase(40, -0.9f)]
        public void Whoever_is_left_comes_home(int count, float from)
        {
            var scene = new Scene(Room());
            scene.Battle(count, count, from);
            scene.Fly(4f);
            foreach (FlownDart dart in scene.Others) dart.Leave();
            scene.Others.Clear();
            scene.Flights.GoHome(true);
            scene.Fly(8f, () => LetThemPark(scene));
            Assert.That(scene.Home.All(d => d.Flight == null), "everyone is back in orbit");
        }

        [TestCase(10, 2.8f, 1.7f)]
        [TestCase(10, 0.3f, 3.1f)]
        [TestCase(39, 0f, 2.2f)]
        [TestCase(39, -0.9f, 2.9f)]
        public void The_winners_turn_for_home_at_once(int count, float from, float after)
        {
            var scene = new Scene(Room());
            scene.Battle(count, count, from);
            scene.Fly(1.6f + after);
            foreach (FlownDart dart in scene.Others) dart.Leave();
            scene.Others.Clear();
            scene.Flights.GoHome(true);
            float furthest = scene.Home.Max(d => d.Pilot.Position.Length());
            scene.Fly(1.8f, () =>
            {
                foreach (FlownDart dart in scene.Home)
                    Assert.That(dart.Pilot.Position.Length(), Is.LessThan(MathF.Max(3.6f, furthest + 0.5f)), "it flies away from the world");
            });
            Assert.That(scene.Home.All(d => d.Flight == null || d.Flight.Task == FlightTask.Home));
            scene.Fly(3.2f, () => LetThemPark(scene));
            Assert.That(scene.Home.Count(d => d.Flight == null), Is.GreaterThan(0.6f * count), "most are back");
        }

        [Test]
        public void Winners_who_are_just_changing_over_turn_for_home_as_well([Values(0f, 1.2f, 2.8f, -0.7f, -2.2f)] float from)
        {
            var scene = new Scene(Room());
            scene.Battle(34, 24, from);
            scene.Fly(2.4f);
            var left = new Vector2(MathF.Sin(from), -MathF.Cos(from));
            foreach (FlownDart dart in scene.Others.Where(d => Vector2.Dot(d.Pilot.Position, left) < 0f).ToArray())
            {
                dart.Leave();
                scene.Others.Remove(dart);
            }
            for (int i = 0; i < 60 && !scene.Flights.Defending.Any(f => f.Task == FlightTask.Joins); i++) scene.Fly(0.05f);
            DartFlight[] over = scene.Flights.Defending.Where(f => f.Task == FlightTask.Joins).ToArray();
            Assert.That(over, Is.Not.Empty);
            foreach (FlownDart dart in scene.Others) dart.Leave();
            scene.Others.Clear();
            float[] furthest = over.Select(f => f.Position.Length()).ToArray();
            scene.Flights.GoHome(true);
            scene.Fly(2.5f, () =>
            {
                for (int i = 0; i < over.Length; i++)
                    Assert.That(over[i].Position.Length(), Is.LessThan(MathF.Max(2f, furthest[i] + 1f)), "it flies away from the world");
            });
        }

        [Test]
        public void A_fleet_lands_no_faster_than_it_came([Values(9, 18, 30)] int count, [Values(0f, 1.3f, 2.9f, -1.2f)] float from)
        {
            var scene = new Scene(Room());
            scene.Come(count, from, 3.9f);
            scene.Flights.Enter(scene.Others, true, -new Vector2(MathF.Cos(from), MathF.Sin(from)), 1.3f, 1.6f);
            scene.Flights.Land(true);
            scene.Fly(6f, () =>
            {
                foreach (DartFlight flight in scene.Flights.Defending) Assert.That(flight.Speed, Is.LessThan(1.65f));
                LetThemPark(scene);
            });
        }

        static void LetThemPark(Scene scene)
        {
            foreach (DartFlight flight in scene.Flights.Defending.Where(WorldFlights.Parked).ToArray())
            {
                Assert.That(flight.Speed, Is.LessThan(0.95f), "it has slowed down to the pace of the orbit");
                foreach (FlownDart dart in flight.Darts)
                {
                    if (dart.Pilot.Position.Length() > scene.Space.Clear) continue;
                    Assert.That(dart.Beyond, Is.EqualTo(scene.Space.Orbit.Behind(scene.Space.Orbit.PlaceAt(dart.Pilot.Position, 1f), 1f)),
                        "it is on the side of the world where the orbit is");
                }
                while (flight.Count > 0) flight.Darts[0].Leave();
            }
        }

        [Test]
        public void A_fleet_lands_round_both_sides([Values(9, 18, 30)] int count, [Values(0f, 0.7f, 1.3f, 2.2f, 2.9f, -0.6f, -1.2f, -1.9f, -2.6f)] float from)
        {
            var scene = new Scene(Room());
            scene.Come(count, from, 3.9f);
            foreach (FlownDart dart in scene.Others) dart.Here = false;
            scene.Flights.Enter(scene.Others, true, -new Vector2(MathF.Cos(from), MathF.Sin(from)), 1.3f, 1.6f);
            scene.Flights.Land(true);
            // How far to the left and to the right of the way they came each one gets before the first are in orbit.
            var left = new Vector2(MathF.Sin(from), -MathF.Cos(from));
            var toLeft = scene.Others.ToDictionary(d => d.Id, _ => 0f);
            var toRight = scene.Others.ToDictionary(d => d.Id, _ => 0f);
            scene.Fly(9f, () =>
            {
                foreach (FlownDart dart in scene.Others)
                {
                    if (dart.Flight == null || scene.Flights.Clock > 3f) continue;
                    float aside = Vector2.Dot(dart.Pilot.Position, left);
                    toLeft[dart.Id] = MathF.Max(toLeft[dart.Id], aside);
                    toRight[dart.Id] = MathF.Max(toRight[dart.Id], -aside);
                }
                LetThemPark(scene);
            });
            Assert.That(scene.Others.All(d => d.Flight == null), "everyone is in orbit");
            Assert.That(toLeft.Values.Count(a => a > 0.25f), Is.GreaterThan(0.2f * count), "some come round the one side");
            Assert.That(toRight.Values.Count(a => a > 0.25f), Is.GreaterThan(0.2f * count), "and some round the other");
        }

        [Test]
        public void Every_flight_that_lands_has_a_stretch_of_the_orbit_to_itself([Values(9, 18, 30)] int count, [Values(0f, 0.8f, 2.2f, 2.9f, -1.6f, -2.4f)] float from)
        {
            var scene = new Scene(Room());
            scene.Come(count, from, 3.9f);
            foreach (FlownDart dart in scene.Others) dart.Here = false;
            scene.Flights.Enter(scene.Others, true, -new Vector2(MathF.Cos(from), MathF.Sin(from)), 1.3f, 1.6f);
            scene.Flights.Land(true);
            scene.Fly(7f);
            foreach (DartFlight flight in scene.Flights.Defending)
            {
                Assert.That(flight.Circles || WorldFlights.Parked(flight), "it is in orbit");
                foreach (DartFlight other in scene.Flights.Defending)
                    if (other != flight) Assert.That(Around(scene, flight, other), Is.GreaterThan(0.45f), "they are on top of each other");
            }
        }

        // How far one flight is from another along the orbit.
        static float Around(Scene scene, DartFlight a, DartFlight b)
        {
            Vector2 from = scene.Space.Orbit.PlaceAt(a.Position, 1f), to = scene.Space.Orbit.PlaceAt(b.Position, 1f);
            float angle = MathF.Atan2(from.X * to.Y - from.Y * to.X, Vector2.Dot(from, to));
            return MathF.Abs(angle) * scene.Space.Ring;
        }

        [Test]
        public void A_landing_that_turns_into_a_battle_is_flown_on()
        {
            var scene = new Scene(Room());
            scene.Come(12, 0.2f, 3.9f);
            scene.Flights.Enter(scene.Others, true, new Vector2(-1f, -0.2f), 1.3f, 1.6f);
            scene.Flights.Land(true);
            scene.Fly(0.8f);
            DartFlight flight = scene.Others[0].Flight;
            foreach (FlownDart dart in scene.Others) scene.Flights.Side(dart, false);
            Assert.That(scene.Flights.Defending, Is.Empty);
            scene.Flights.Prepare(0.2f, Body, 10, 12, 0.8f, 0.4f);
            scene.Flights.Engage(false);
            scene.Fly(5f);
            Assert.That(scene.Others[0].Flight, Is.SameAs(flight));
            Assert.That(scene.Others.All(d => d.Flight.Task == FlightTask.Fights));
        }

        [Test]
        public void Reinforcements_do_not_fight_before_they_are_here()
        {
            var scene = new Scene(Room());
            scene.Battle(12, 12, 0.3f);
            scene.Fly(2.5f);
            var before = scene.Flights.Defending.ToList();
            float now = scene.Flights.Clock;
            var fresh = new List<FlownDart>();
            for (int i = 0; i < 6; i++)
                fresh.Add(new FlownDart { Id = 900 + i, Pilot = new DartPilot { Position = new Vector2(-4f - 0.2f * i, 0.2f * (i % 3)), Velocity = new Vector2(1.3f, 0f) } });
            scene.Home.AddRange(fresh);
            scene.Flights.Enter(fresh, true, Vector2.UnitX, 1.3f, 1.6f);
            scene.Flights.Engage(true);
            Assert.That(before, Is.SubsetOf(scene.Flights.Defending), "nobody is sent about because of them");
            scene.Fly(1.6f);
            Assert.That(fresh.All(d => d.Flight.Task == FlightTask.Joins));
            scene.Fly(4f);
            Assert.That(fresh.All(d => d.Flight.Task == FlightTask.Fights));
            Assert.That(scene.Flights.Clock, Is.EqualTo(now + 5.6f).Within(0.05f));
        }

        [TestCase(0.02f, 0f, 1f)]
        [TestCase(0.4f, 0.19f, 0.32f)]
        [TestCase(0.61f, -0.88f, 1.2f)]
        [TestCase(1f, 0f, 1f)]
        public void It_works_at_any_world(float tilt, float roll, float body)
        {
            foreach (float from in new[] { 0f, 1.1f, 2.6f, 4.4f })
            {
                var scene = new Scene(Room(tilt, roll, body));
                scene.Battle(14, 10, from);
                scene.Fly(4f);
                foreach (FlownDart dart in scene.Others) dart.Leave();
                scene.Others.Clear();
                scene.Flights.GoHome(true);
                scene.Fly(10f, () => { foreach (DartFlight f in scene.Flights.Defending.Where(WorldFlights.Parked).ToArray()) while (f.Count > 0) f.Darts[0].Leave(); });
                Assert.That(scene.Home.All(d => d.Flight == null), $"from {from}");
            }
        }

        [Test]
        public void One_long_frame_flies_the_same_ways()
        {
            var often = new Scene(Room());
            var rarely = new Scene(Room());
            often.Battle(24, 24, 0.4f);
            rarely.Battle(24, 24, 0.4f);
            for (int i = 0; i < 100; i++) often.Flights.Fly(0.05f);
            for (int i = 0; i < 10; i++) rarely.Flights.Fly(0.5f);
            for (int i = 0; i < often.Home.Count; i++)
                Assert.That(Vector2.Distance(often.Home[i].Pilot.Position, rarely.Home[i].Pilot.Position), Is.LessThan(0.01f));
        }

        [Test]
        public void Nothing_is_allocated_in_flight()
        {
            var scene = new Scene(Room());
            scene.Battle(24, 34, 0.4f);
            for (int i = 0; i < 200; i++) scene.Flights.Fly(Step);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++) scene.Flights.Fly(Step);
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
        }

        [Test]
        public void The_count_below_the_world_learns_how_far_a_battle_reaches()
        {
            var flights = new WorldFlights();
            flights.Set(Room());
            Assert.That(flights.ReachBelow(0.95f), Is.Zero);
            flights.Prepare(-0.5f * MathF.PI, Body, 20, 20, 0f, 0.4f);
            Assert.That(flights.ReachBelow(0.95f), Is.InRange(2.5f, 3.7f));
            flights.Prepare(0.5f * MathF.PI, Body, 20, 20, 0f, 0.4f);
            Assert.That(flights.ReachBelow(0.95f), Is.Zero);
        }
    }
}
