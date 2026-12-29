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
        static float Bearing(in DartPilot pilot, Vector2 to) =>
            MathF.Abs(MathF.IEEERemainder(MathF.Atan2(to.Y - pilot.Position.Y, to.X - pilot.Position.X) - pilot.Heading, 2f * MathF.PI));

        [Test]
        public void Setting_out_moves_nobody_at_once([Values(5, 12, 34)] int count)
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Park(count);
            Vector2[] before = scene.Home.Select(d => d.Pilot.Position).ToArray();
            scene.Flights.Prepare(0.5f, FlightScene.Body, count, count, 2.6f);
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
            var scene = new FlightScene(FlightScene.Room());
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
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(home, others, from);
            float Between(IEnumerable<FlownDart> home) => home.Select(h => scene.Others.Min(o => Vector2.Distance(h.Pilot.Position, o.Pilot.Position))).DefaultIfEmpty(9f).Min();
            scene.Fly(1.3f);
            Assert.That(Between(scene.Home.Where(h => h.Flight.Task == FlightTask.Fights)), Is.GreaterThan(0.6f), "nobody meets in silence but those who still come round the world");
            float least = 9f;
            scene.Fly(0.7f, () => least = MathF.Min(least, Between(scene.Home)));
            Assert.That(least, Is.LessThan(0.5f), "they meet when the guns begin");
        }

        [Test]
        public void A_fleet_parts_without_crossing_itself([Values(18, 24, 40)] int others, [Values(0f, 0.7f, 2.8f, -1.9f)] float from)
        {
            var scene = new FlightScene(FlightScene.Room());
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
        public void A_fleet_fights_on_in_the_flights_it_travelled_in([Values(6, 14, 24, 40)] int others, [Values(0f, 0.7f, 2.8f, -1.9f)] float from)
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Park(24);
            scene.Flights.Prepare(from, FlightScene.Body, 24, others, 1.6f);
            scene.Flights.Scramble(scene.Home);
            FleetFormation formation = scene.ComeInFlights(others, from, false);
            scene.Flights.Engage(false);
            Assert.That(scene.Flights.Attacking.Count, Is.EqualTo(formation.Flights));
            DartFlight[] flights = Enumerable.Range(0, formation.Flights).Select(f => scene.Others[formation.First(f)].Flight).ToArray();
            for (int f = 0; f < flights.Length; f++) Assert.That(flights[f].Darts[0], Is.SameAs(scene.Others[formation.First(f)]), "the leader leads");
            var left = new Vector2(MathF.Sin(from), -MathF.Cos(from));
            float speed = 1.4f;
            scene.Fly(2.6f, () =>
            {
                for (int i = 0; i < others; i++) Assert.That(scene.Others[i].Flight, Is.SameAs(flights[formation.Flight(i)]), "nobody changes flight");
                Assert.That(flights.Average(f => f.Speed), Is.EqualTo(speed).Within(0.08f), "they speed up smoothly from where they were");
                speed = flights.Average(f => f.Speed);
                if (scene.Flights.Clock > 1.2f) return;
                // Whoever flies in the left wing flies on into the branch on the left, and the other way round.
                foreach (DartFlight flight in flights)
                {
                    Assert.That(MathF.Abs(flight.Bend * flight.Speed), Is.LessThan(2.8f), "they bend off gently");
                    foreach (DartFlight other in flights)
                    {
                        if (flight.Flank <= other.Flank || Vector2.Distance(flight.Position, other.Position) > 0.5f) continue;
                        Assert.That(Vector2.Dot(flight.Position - other.Position, left), Is.GreaterThan(-0.2f), "they cross over");
                    }
                }
            });
        }

        [Test]
        public void The_flights_of_a_fleet_take_the_side_they_are_on([Values(14, 24, 40)] int count, [Values(true, false)] bool defends)
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Flights.Prepare(0f, FlightScene.Body, 30, count, 1.6f);
            scene.ComeInFlights(count, 0f, defends);
            IReadOnlyList<DartFlight> flights = defends ? scene.Flights.Defending : scene.Flights.Attacking;
            // They come from the right, so that their left is below.
            Assert.That(flights.Where(f => f.Flank > 0).Max(f => f.Position.Y), Is.LessThan(flights.Where(f => f.Flank < 0).Min(f => f.Position.Y)));
            Assert.That(Math.Abs(flights.Count(f => f.Flank > 0) - flights.Count(f => f.Flank < 0)), Is.LessThanOrEqualTo(1), "as many on either side");
        }

        [Test]
        public void A_fleet_lands_in_the_flights_it_travelled_in([Values(9, 18, 30)] int count, [Values(0f, 1.3f, 2.2f, -0.6f, -1.9f)] float from)
        {
            var scene = new FlightScene(FlightScene.Room());
            FleetFormation formation = scene.ComeInFlights(count, from, true, 1.3f, 3.9f);
            scene.Flights.Land(true);
            DartFlight[] flights = Enumerable.Range(0, formation.Flights).Select(f => scene.Home[formation.First(f)].Flight).ToArray();
            var left = new Vector2(MathF.Sin(from), -MathF.Cos(from));
            float furthest = 0f, other = 0f;
            float[] speeds = flights.Select(_ => 1.3f).ToArray();
            scene.Fly(8f, () =>
            {
                for (int i = 0; i < count; i++) Assert.That(scene.Home[i].Flight, Is.SameAs(flights[formation.Flight(i)]), "nobody changes flight");
                for (int f = 0; f < flights.Length; f++)
                {
                    Assert.That(flights[f].Speed, Is.EqualTo(speeds[f]).Within(4.5f * FlightScene.Step), "no jump in speed");
                    speeds[f] = flights[f].Speed;
                    if (scene.Flights.Clock > 3f) continue;
                    furthest = MathF.Max(furthest, Vector2.Dot(flights[f].Position, left));
                    other = MathF.Max(other, -Vector2.Dot(flights[f].Position, left));
                }
            });
            Assert.That(flights.All(f => f.Circles || WorldFlights.Parked(f)), "all of them are in orbit");
            Assert.That(MathF.Min(furthest, other), Is.GreaterThan(0.25f), "they join it from both sides");
        }

        [Test]
        public void Fights_are_flown_in_wide_passes([Values(12, 24, 40)] int count, [Values(0f, 1.9f, -2.4f)] float from)
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(count, count, from);
            scene.Fly(2f);
            int hard = 0, all = 0;
            scene.Fly(6f, () =>
            {
                foreach (FlownDart dart in scene.All)
                {
                    if (dart.Flight.Task != FlightTask.Fights) continue;
                    all++;
                    if (MathF.Abs(dart.Pilot.Turn) > 130f * MathF.PI / 180f) hard++;
                }
            });
            Assert.That((float)hard / all, Is.LessThan(0.15f), "they turn hard all the time");
        }

        [Test]
        public void Nobody_flies_back_onto_its_own_old_line([Values(3, 12, 24, 40)] int count)
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(count, count, 0.3f);
            scene.Fly(1.6f);
            var trails = scene.All.ToDictionary(d => d, _ => new List<(Vector2 At, Vector2 Nose)>());
            int own = 0, all = 0, frame = 0;
            scene.Fly(8f, () =>
            {
                if (frame++ % 6 != 0) return;
                foreach (FlownDart dart in scene.All)
                {
                    if (dart.Flight.Task != FlightTask.Fights) continue;
                    List<(Vector2 At, Vector2 Nose)> trail = trails[dart];
                    all++;
                    // What it has flown in the last one and a half seconds is its wake, not an old line.
                    for (int i = 0; i < trail.Count - 15; i++)
                    {
                        if (Vector2.Distance(trail[i].At, dart.Pilot.Position) > 0.15f || Vector2.Dot(trail[i].Nose, dart.Pilot.Nose) < 0.94f) continue;
                        own++;
                        break;
                    }
                    trail.Add((dart.Pilot.Position, dart.Pilot.Nose));
                }
            });
            Assert.That((float)own / all, Is.LessThan(0.03f), "they fly laps");
        }

        [Test]
        public void Every_flight_meets_an_enemy_in_every_half_of_a_lap([Values(5, 12, 24, 40)] int count, [Values(0f, 1.9f, -2.4f)] float from)
        {
            const float HalfLap = 3.4f;
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(count, count, from);
            scene.Fly(1.6f);
            var last = scene.Flights.Defending.Concat(scene.Flights.Attacking).Where(f => !f.Circles).ToDictionary(f => f, _ => scene.Flights.Clock);
            scene.Fly(8f, () =>
            {
                foreach (DartFlight flight in last.Keys.ToArray())
                {
                    if (flight.Count == 0 || flight.Task != FlightTask.Fights) last[flight] = scene.Flights.Clock;
                    IReadOnlyList<DartFlight> foes = flight.Defends ? scene.Flights.Attacking : scene.Flights.Defending;
                    if (foes.Any(o => Vector2.Distance(o.Position, flight.Position) < 0.7f && MathF.Cos(o.Heading - flight.Heading) < 0f)) last[flight] = scene.Flights.Clock;
                    Assert.That(scene.Flights.Clock - last[flight], Is.LessThan(HalfLap), "it flies about alone");
                }
            });
        }

        [Test]
        public void Even_the_shortest_battle_shows_a_charge_and_a_break_to_either_side([Values(0f, 0.8f, 1.9f, -1.2f, -2.4f)] float from)
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(60, 6, from);
            scene.Fly(1.6f);
            bool met = false, left = false, right = false;
            scene.Fly(3f, () =>
            {
                met |= scene.Home.Any(h => !h.Beyond && scene.Others.Any(o => Vector2.Distance(h.Pilot.Position, o.Pilot.Position) < 0.4f));
                if (!met) return;
                foreach (DartFlight flight in scene.Flights.Defending.Concat(scene.Flights.Attacking))
                {
                    if (flight.Task != FlightTask.Fights) continue;
                    left |= flight.Bend > 0.7f;
                    right |= flight.Bend < -0.7f;
                }
            });
            Assert.That(met && left && right);
        }

        [Test]
        public void Fleets_from_several_sides_join_a_battle_that_goes_on([Values(1.2f, -1.6f, 2.8f)] float turn)
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(40, 12, 0.3f);
            scene.Fly(1.6f);
            scene.Flights.Expect(12f, 6, 0);
            Join(12, 0.3f + turn);
            scene.Fly(1.2f);
            Join(12, 0.3f - 0.7f * turn);
            scene.Fly(5.5f);
            // As in a match: a battle that has become too large for its loops is laid out anew.
            void Join(int more, float side)
            {
                bool again = !scene.Flights.HasRoomFor(scene.Home.Count, scene.Others.Count + more);
                if (again) scene.Flights.Prepare(0.3f, FlightScene.Body, scene.Home.Count, scene.Others.Count + more, 0f);
                scene.ComeInFlights(more, side, false);
                scene.Flights.Engage(true, again);
                scene.Flights.Engage(false, again);
            }
            Assert.That(scene.Others.All(d => d.Flight.Task == FlightTask.Fights), "everyone has found a way in");
            int close = 0, all = 0;
            scene.Fly(3f, () =>
            {
                all += scene.Others.Count;
                close += scene.Others.Count(d => scene.Others.Any(o => o.Flight != d.Flight && Vector2.Distance(o.Pilot.Position, d.Pilot.Position) < 0.14f));
            });
            Assert.That(close, Is.LessThan(all / 7), "flights fly through each other");
        }

        [Test]
        public void A_battle_leaves_room_for_the_worlds_beside_it([Values(1, 5, 24, 60)] int count, [Values(0f, 1.9f, -2.4f)] float from)
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(count, count, from);
            scene.Fly(1.8f);
            var along = new Vector2(-MathF.Sin(from), MathF.Cos(from));
            var places = new List<float>();
            scene.Fly(7f, () => places.AddRange(scene.All.Where(d => d.Flight.Task == FlightTask.Fights).Select(d => Vector2.Dot(d.Pilot.Position, along))));
            places.Sort();
            Assert.That(places[(int)(0.98f * places.Count)] - places[(int)(0.02f * places.Count)], Is.LessThan(4.9f));
        }

        [Test]
        public void A_flight_without_an_enemy_goes_over_to_the_others()
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(34, 24, 2.8f);
            scene.Fly(2.4f);
            // One side of the battle is won: only those who came in on the left are left there.
            var left = new Vector2(MathF.Sin(2.8f), -MathF.Cos(2.8f));
            foreach (FlownDart dart in scene.Others.Where(d => Vector2.Dot(d.Pilot.Position, left) < 0f).ToArray())
            {
                scene.Remove(dart);
            }
            Assert.That(scene.Others, Is.Not.Empty);
            // Those who are left in the end may go home.
            scene.Flights.Expect(6f, 20, 0);
            scene.Fly(4f);
            DartFlight[] fight = scene.Flights.Defending.Where(f => f.Task == FlightTask.Fights).ToArray();
            Assert.That(fight, Is.Not.Empty);
            Assert.That(fight.Min(f => Vector2.Dot(f.Position, left)), Is.GreaterThan(-0.4f), "nobody flies round an empty place");
        }

        [Test]
        public void No_side_crowds_the_loops_and_the_reserve_comes_in_as_there_is_room([Values(0f, 1.9f, -2.4f)] float from)
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(60, 60, from);
            scene.Flights.Expect(6.6f, 0, 0);
            scene.Fly(2.4f);
            int Fighting(bool defends) => (defends ? scene.Flights.Defending : scene.Flights.Attacking).Count(f => f.Task != FlightTask.Orbit);
            Assert.That(Fighting(true), Is.LessThanOrEqualTo(8));
            DartFlight[] waiting = scene.Flights.Defending.Where(f => f.Circles).ToArray();
            Assert.That(waiting, Is.Not.Empty);
            foreach (DartFlight flight in scene.Flights.Defending.Except(waiting).Take(3).ToArray())
                foreach (FlownDart dart in flight.Darts.ToArray()) scene.Remove(dart);
            scene.Fly(1.5f);
            Assert.That(waiting.Count(f => f.Circles), Is.LessThan(waiting.Length), "nobody has taken their places");
            Assert.That(Fighting(true), Is.LessThanOrEqualTo(8));
        }

        [Test]
        public void Those_who_are_too_many_leave_early_but_no_more_than_will_be_left([Values(0f, 1.9f, -2.4f)] float from, [Values(28, 6)] int left)
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(40, 12, from);
            scene.Flights.Expect(6.6f, left, 0);
            scene.Fly(1.6f);
            scene.Fly(3.5f, () =>
            {
                int gone = scene.Flights.Defending.Where(f => f.Task == FlightTask.Home).Sum(f => f.Count);
                Assert.That(gone, Is.LessThanOrEqualTo(left), "the others are still to fall in the battle");
                LetThemPark(scene);
            });
            Assert.That(scene.Flights.Defending.Sum(f => f.Count), Is.GreaterThan(0));
            if (left < 20) return;
            int fight = scene.Flights.Defending.Count(f => f.Task is FlightTask.Fights or FlightTask.Joins), foes = scene.Flights.Attacking.Count;
            Assert.That(fight, Is.LessThanOrEqualTo(foes + 2), "some fly round without an enemy");
        }

        [Test]
        public void Nobody_leaves_early_who_has_yet_to_fall([Values(0f, 1.9f, -2.4f)] float from)
        {
            const int Left = 7;
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(40, 12, from);
            scene.Flights.Expect(6.6f, Left, 0);
            scene.Fly(2.4f);
            // Hardly anybody has an enemy any more.
            DartFlight last = scene.Flights.Attacking[0];
            foreach (FlownDart dart in scene.Others.Where(d => d.Flight != last).ToArray()) scene.Remove(dart);
            int most = 0;
            scene.Fly(2.5f, () => most = Math.Max(most, scene.Flights.Defending.Where(f => f.Task == FlightTask.Home).Sum(f => f.Count)));
            Assert.That(most, Is.InRange(1, Left));
        }

        [Test]
        public void Whoever_has_left_early_fights_again_once_everyone_is_needed([Values(0f, 1.9f, -2.4f)] float from)
        {
            FlightScene scene = SomeHaveLeftEarly(from);
            scene.Reinforce(40, from);
            // The defenders are going to lose now.
            scene.Flights.Expect(6.6f, 0, 12);
            scene.Flights.Engage(false);
            for (int i = 0; i < 8; i++)
            {
                scene.Flights.Engage(true);
                scene.Fly(0.25f);
            }
            Assert.That(scene.Flights.Defending.Count(f => f.Task == FlightTask.Home), Is.Zero, "some circle on while the others fight");
        }

        [Test]
        public void Nobody_sits_out_the_next_battle_because_he_left_the_last_one_early([Values(0f, 1.9f, -2.4f)] float from)
        {
            FlightScene scene = SomeHaveLeftEarly(from);
            foreach (FlownDart dart in scene.Others.ToArray()) scene.Remove(dart);
            // As many as have left are going to be left of the next battle as well, but not they alone.
            scene.Flights.Prepare(from, FlightScene.Body, scene.Home.Count, 30, 1.6f);
            scene.Flights.Expect(6.6f, 28, 0);
            scene.Reinforce(30, from);
            scene.Flights.Engage(true, true);
            scene.Flights.Engage(false, true);
            // No more than eight fight at once.
            Assert.That(scene.Flights.Defending.Count(f => f.Task is FlightTask.Fights or FlightTask.Joins), Is.EqualTo(Math.Min(8, scene.Flights.Defending.Count)));
        }

        [Test]
        public void A_small_battle_that_grows_is_laid_out_for_as_many([Values(0f, 1.9f)] float from, [Values(12, 20)] int more)
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(12, 12, from);
            scene.Fly(2f);
            Assert.That(scene.Flights.HasRoomFor(12, 12));
            Assert.That(scene.Flights.HasRoomFor(12, 12 + more), Is.False);
            scene.Reinforce(more, from);
            scene.Flights.Prepare(from, FlightScene.Body, 12, 12 + more, 0f);
            Assert.That(scene.Flights.HasRoomFor(12, 12 + more));
            scene.Flights.Engage(true, true);
            scene.Flights.Engage(false, true);
            scene.Fly(1.6f);
            int close = 0, all = 0;
            scene.Fly(3f, () =>
            {
                all += scene.Others.Count;
                close += scene.Others.Count(d => scene.Others.Any(o => o.Flight != d.Flight && Vector2.Distance(o.Pilot.Position, d.Pilot.Position) < 0.14f));
            });
            Assert.That(close, Is.LessThan(all / 7), "flights fly through each other");
        }

        [Test]
        public void One_who_sets_out_again_has_not_got_its_engine_running_yet()
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(12, 12, 0.3f);
            scene.Fly(3f);
            FlownDart dart = scene.Home[0];
            Assert.That(dart.Thrust.Main, Is.GreaterThan(0.3));
            scene.Remove(dart);
            // It shows another one now, that has been circling somewhere else.
            dart.Pilot = new DartPilot { Position = new Vector2(1.6f, 0f), Velocity = new Vector2(0f, -0.5f), Heading = -0.5f * MathF.PI };
            var next = new WorldFlights();
            next.Set(scene.Space);
            next.Prepare(0.3f, FlightScene.Body, 1, 1, 2.6f);
            next.Scramble(new List<FlownDart> { dart });
            Assert.That(dart.Thrust.Main, Is.LessThan(0.1));
        }

        [Test]
        public void Only_a_larger_fleet_turns_a_battle_part_of_the_way_to_itself()
        {
            Assert.That(BattleGround.Front(1f, 20, 2f, 20), Is.EqualTo(1f));
            Assert.That(BattleGround.Front(1f, 10, 2f, 30), Is.EqualTo(1.75f).Within(1e-4f));
            Assert.That(BattleGround.Front(3f, 10, -3f, 30), Is.EqualTo(3f + 0.75f * (2f * MathF.PI - 6f)).Within(1e-4f), "the short way round");
        }

        [Test]
        public void A_large_fleet_from_another_side_is_in_the_fight_soon([Values(0f, 1.9f)] float from)
        {
            const float turn = 2f;
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(40, 16, from);
            scene.Fly(2.2f);
            float front = BattleGround.Front(from, 16, from + turn, 50);
            scene.Flights.Prepare(front, FlightScene.Body, 40, 66, 0f);
            List<FlownDart> fresh = scene.Reinforce(50, from + turn);
            scene.Flights.Engage(true, true);
            scene.Flights.Engage(false, true);
            scene.Fly(2.6f);
            Assert.That(fresh.Count(d => d.Flight.Task == FlightTask.Fights), Is.GreaterThan(8));
        }

        [Test]
        public void What_is_left_of_a_flight_joins_another_one([Values(0.4f, 2.2f, -1.9f)] float from)
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(34, 34, from);
            scene.Fly(2.4f);
            // All flights but two shrink to two Darts.
            foreach (DartFlight flight in scene.Flights.Attacking.Skip(2).ToArray())
                foreach (FlownDart dart in flight.Darts.Skip(2).ToArray()) scene.Remove(dart);
            int before = scene.Flights.Attacking.Count;
            int darts = scene.Others.Count;
            scene.Fly(4f);
            Assert.That(scene.Flights.Attacking.Count, Is.LessThan(before));
            Assert.That(scene.Flights.Attacking.Sum(f => f.Count), Is.EqualTo(darts));
        }

        [Test]
        public void What_is_left_of_a_flight_does_not_wait_for_the_one_it_joins([Values(0f, 0.4f, 0.8f, 1.9f, 2.2f, -1.2f, -1.9f, -2.4f)] float from,
            [Values(1.6f, 2.4f, 3.1f)] float after, [Values(1, 2)] int left)
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(24, 34, from);
            scene.Fly(after);
            foreach (DartFlight flight in scene.Flights.Attacking.Concat(scene.Flights.Defending).Where(f => f.Task == FlightTask.Fights).ToArray())
                foreach (FlownDart dart in flight.Darts.Skip(left).ToArray()) scene.Remove(dart);
            scene.Fly(3f, () =>
            {
                foreach (FlownDart dart in scene.All)
                {
                    if (dart.Flight.Task != FlightTask.Fights) continue;
                    Assert.That(Vector2.Dot(dart.Pilot.Velocity, dart.Pilot.Nose), Is.GreaterThan(0.3f), "it hangs there until the others come");
                }
            });
        }

        [Test]
        public void What_is_left_of_a_flight_makes_for_another_one_wherever_it_fights([Values(0f, 0.8f, -2.4f)] float from)
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(34, 34, from);
            scene.Fly(2.4f);
            // Of all who fight two are left, those furthest from each other: too far to close up as they fly.
            DartFlight[] there = scene.Flights.Attacking.Where(f => f.Task == FlightTask.Fights && f.Count >= 4).ToArray();
            (DartFlight rest, DartFlight other) = there.SelectMany(f => there.Select(o => (f, o)))
                .OrderBy(pair => Vector2.Distance(pair.f.Position, pair.o.Position)).Last();
            foreach (FlownDart dart in scene.Others.Where(d => d.Flight != rest && d.Flight != other).ToArray()) scene.Remove(dart);
            foreach (FlownDart dart in rest.Darts.Skip(2).Concat(other.Darts.Skip(4)).ToArray()) scene.Remove(dart);
            Assert.That(Vector2.Distance(rest.Position, other.Position), Is.GreaterThan(1.6f));
            scene.Fly(0.5f);
            Assert.That(rest.Count, Is.EqualTo(2), "it has yet to get there");
            scene.Fly(3.5f);
            Assert.That(scene.Flights.Attacking.Count, Is.EqualTo(1));
            Assert.That(scene.Others.Count, Is.EqualTo(6));
        }

        [Test]
        public void Neither_part_of_a_battle_is_over_long_before_the_other()
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(50, 50, 0f);
            scene.Fly(2.2f);
            int Below() => scene.Others.Count(d => d.Flight.Position.Y < 0f);
            int below = Below(), above = 50 - below;
            Assert.That(Math.Min(below, above), Is.GreaterThan(14));
            for (int i = 0; i < 25; i++)
            {
                FlownDart fallen = scene.Falls(false);
                scene.Remove(fallen);
            }
            Assert.That(Below(), Is.GreaterThan(below / 4));
            Assert.That(25 - Below(), Is.GreaterThan(above / 4));
        }

        [TestCase(-0.5f)]
        [TestCase(-0.7f)]
        [TestCase(-2.6f)]
        public void A_battle_keeps_off_the_counts_below_its_world(float from)
        {
            var scene = new FlightScene(FlightScene.Room());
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
        public void The_last_two_come_at_each_other_as_the_battle_ends([Values(0f, 0.8f, 2.4f, -1.2f, -2.9f)] float from,
            [Values(7.1f, 8f, 11.3f, 20f)] float lasts, [Values(1, 5, 9)] int count)
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(count, count, from);
            scene.Fly(1.6f);
            scene.Flights.Expect(lasts, 0, 0);
            // They fall sooner and sooner after one another the further off the end is, and the last two after everyone else.
            float over = 0f;
            for (int k = 1; k < count; k++)
            {
                float next = lasts * (1f - MathF.Sqrt(1f - (float)k / count));
                scene.Fly(next - over);
                over = next;
                foreach (bool defends in new[] { true, false }) scene.Remove(scene.Falls(defends));
            }
            scene.Fly(lasts - 0.3f - over);
            FlownDart one = scene.Home.Single(), other = scene.Others.Single();
            Assert.That(Vector2.Distance(one.Pilot.Position, other.Pilot.Position), Is.InRange(0.2f, 1.8f));
            Assert.That(Bearing(one.Pilot, other.Pilot.Position), Is.LessThan(0.5f));
            Assert.That(Bearing(other.Pilot, one.Pilot.Position), Is.LessThan(0.5f));
        }

        [TestCase(5, 5)]
        [TestCase(24, 34)]
        [TestCase(50, 50)]
        public void A_battle_stays_near_its_world_and_in_motion(int home, int others)
        {
            var scene = new FlightScene(FlightScene.Room());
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
            Assert.That(scene.All.Count(d => d.Flight.Task == FlightTask.Fights || d.Flight.Circles), Is.EqualTo(home + others));
            Assert.That(scene.All.Count(d => d.Flight.Task == FlightTask.Fights), Is.GreaterThan(0.85f * (home + others)));
        }

        [Test]
        public void Those_who_fly_together_do_not_overlap()
        {
            var scene = new FlightScene(FlightScene.Room());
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
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(24, 24, 0.4f);
            scene.Fly(2.4f);
            FlownDart struck = scene.Others[7];
            Assert.That(scene.Falls(false, struck.Id), Is.SameAs(struck));

            struck.Here = false;
            Assert.That(scene.Falls(false, struck.Id), Is.Not.SameAs(struck), "its fleet has yet to arrive");
            struck.Here = true;

            int begun = scene.Flights.Attacking.Count;
            for (int left = 24; left > 0; left--)
            {
                FlownDart fallen = scene.Falls(false);
                Assert.That(fallen, Is.Not.Null);
                scene.Remove(fallen);
                scene.Fly(0.1f);
                Assert.That(scene.Flights.Attacking.Sum(f => f.Count), Is.EqualTo(left - 1));
                Assert.That(scene.Flights.Attacking.Count(f => f.Count is > 0 and < 3), Is.LessThanOrEqualTo(3), "they do not all thin out together");
            }
            Assert.That(begun, Is.GreaterThan(3));
            Assert.That(scene.Flights.Attacking, Is.Empty);
            Assert.That(scene.Falls(false), Is.Null);
        }

        [TestCase(4, 0.4f)]
        [TestCase(17, 2.2f)]
        [TestCase(40, -0.9f)]
        public void Whoever_is_left_comes_home(int count, float from)
        {
            var scene = new FlightScene(FlightScene.Room());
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
            var scene = new FlightScene(FlightScene.Room());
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
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(34, 24, from);
            scene.Fly(2.4f);
            var left = new Vector2(MathF.Sin(from), -MathF.Cos(from));
            foreach (FlownDart dart in scene.Others.Where(d => Vector2.Dot(d.Pilot.Position, left) < 0f).ToArray())
            {
                scene.Remove(dart);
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
            var scene = new FlightScene(FlightScene.Room());
            scene.Come(count, from, 3.9f);
            scene.Flights.Enter(scene.Others, true, -new Vector2(MathF.Cos(from), MathF.Sin(from)), 1.3f, 1.6f);
            scene.Flights.Land(true);
            scene.Fly(6f, () =>
            {
                foreach (DartFlight flight in scene.Flights.Defending) Assert.That(flight.Speed, Is.LessThan(1.65f));
                LetThemPark(scene);
            });
        }

        [Test]
        public void Some_of_a_fleet_come_round_the_world_against_the_way_the_orbit_runs([Values(9, 18, 30)] int count, [Values(0f, 0.7f, 1.3f, 2.2f, 2.9f, -0.6f, -1.2f, -1.9f, -2.6f)] float from)
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Come(count, from, 3.9f);
            foreach (FlownDart dart in scene.Others) dart.Here = false;
            scene.Flights.Enter(scene.Others, true, -new Vector2(MathF.Cos(from), MathF.Sin(from)), 1.3f, 1.6f);
            scene.Flights.Land(true);
            var last = new Dictionary<DartFlight, Vector2>();
            var round = new Dictionary<DartFlight, float>();
            var against = new HashSet<DartFlight>();
            scene.Fly(8f, () =>
            {
                foreach (DartFlight flight in scene.Flights.Defending)
                {
                    if (flight.Circles) continue;
                    if (last.TryGetValue(flight, out Vector2 before))
                    {
                        Vector2 now = flight.Position;
                        round.TryGetValue(flight, out float so);
                        round[flight] = so + scene.Space.Way * MathF.Atan2(before.X * now.Y - before.Y * now.X, Vector2.Dot(before, now));
                        if (round[flight] < -0.7f) against.Add(flight);
                    }
                    last[flight] = flight.Position;
                }
            });
            Assert.That(against.Count, Is.InRange(1, scene.Flights.Defending.Count - 1), "all of them come round the same side");
        }

        // A battle that is nearly won, so that some of the defenders are on their way home.
        static FlightScene SomeHaveLeftEarly(float from)
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(40, 12, from);
            scene.Flights.Expect(6.6f, 28, 0);
            scene.Fly(2.4f);
            DartFlight last = scene.Flights.Attacking[0];
            foreach (FlownDart dart in scene.Others.Where(d => d.Flight != last).ToArray()) scene.Remove(dart);
            for (int i = 0; i < 30 && scene.Flights.Defending.All(f => f.Task != FlightTask.Home); i++) scene.Fly(0.1f);
            Assert.That(scene.Flights.Defending.Count(f => f.Task == FlightTask.Home), Is.GreaterThan(0));
            return scene;
        }

        static void LetThemPark(FlightScene scene)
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
            var scene = new FlightScene(FlightScene.Room());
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
            var scene = new FlightScene(FlightScene.Room());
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
        static float Around(FlightScene scene, DartFlight a, DartFlight b)
        {
            Vector2 from = scene.Space.Orbit.PlaceAt(a.Position, 1f), to = scene.Space.Orbit.PlaceAt(b.Position, 1f);
            float angle = MathF.Atan2(from.X * to.Y - from.Y * to.X, Vector2.Dot(from, to));
            return MathF.Abs(angle) * scene.Space.Ring;
        }

        [Test]
        public void No_crowd_waits_where_a_flight_comes_into_the_orbit([Values(9, 18, 30)] int count, [Values(0f, 0.8f, 2.2f, 2.9f, -1.6f, -2.4f)] float from)
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Come(count, from, 3.9f);
            foreach (FlownDart dart in scene.Others) dart.Here = false;
            scene.Flights.Enter(scene.Others, true, -new Vector2(MathF.Cos(from), MathF.Sin(from)), 1.3f, 1.6f);
            scene.Flights.Land(true);
            var inside = new HashSet<DartFlight>();
            scene.Fly(7f, () =>
            {
                foreach (DartFlight flight in scene.Flights.Defending)
                {
                    if (!flight.Circles || !inside.Add(flight)) continue;
                    Assert.That(scene.Others.Count(d => d.Here && d.Flight != flight && Vector2.Distance(d.Pilot.Position, flight.Position) < 0.5f), Is.LessThan(7),
                        "so many are there already");
                }
            });
            Assert.That(inside, Is.Not.Empty);
        }

        [Test]
        public void Flights_join_those_who_live_there_where_these_are_not_in_a_crowd()
        {
            FlightSpace room = FlightScene.Room();
            room.Residents = 32;
            int crowded = 0, all = 0;
            for (float from = -3f; from < 3f; from += 0.5f)
            {
                var scene = new FlightScene(room);
                scene.Come(10, from, 3.9f);
                foreach (FlownDart dart in scene.Others) dart.Here = false;
                scene.Flights.Enter(scene.Others, true, -new Vector2(MathF.Cos(from), MathF.Sin(from)), 1.3f, 1.6f);
                scene.Flights.Land(true);
                var since = new Dictionary<DartFlight, float>();
                scene.Fly(8f, () =>
                {
                    foreach (DartFlight flight in scene.Flights.Defending)
                    {
                        if (!flight.Circles) continue;
                        since.TryAdd(flight, scene.Flights.Clock);
                        if (scene.Flights.Clock > since[flight] + 2f) continue;
                        all++;
                        if (Enumerable.Range(0, room.Residents).Count(i => Vector2.Distance(Resident(room, i, scene.Flights.Clock), flight.Position) < 0.5f) > 6) crowded++;
                    }
                });
            }
            Assert.That((float)crowded / all, Is.LessThan(0.06f));
        }

        [Test]
        public void Those_who_come_home_do_not_hang_together_in_a_heap([Values(24, 40, 60)] int count, [Values(0f, 0.8f, 2.2f, -1.2f, -2.4f)] float from)
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(count, count, from);
            scene.Fly(5f);
            foreach (FlownDart dart in scene.Others) dart.Leave();
            scene.Others.Clear();
            for (int i = scene.Home.Count - 1; i >= 0; i -= 2) scene.Remove(scene.Home[i]);
            scene.Flights.GoHome(true);
            float together = 0f, longest = 0f;
            // By then all of them circle in their lanes, which are shared out evenly.
            scene.Fly(6f, () =>
            {
                // The ends of the orbit look narrow, so what counts is how near they are to each other as they are seen.
                int most = scene.Home.Max(d => scene.Home.Count(o => Vector2.Distance(o.Pilot.Position, d.Pilot.Position) < 0.3f));
                together = most > MathF.Max(8f, 0.25f * scene.Home.Count) ? together + FlightScene.Step : 0f;
                longest = MathF.Max(longest, together);
            });
            Assert.That(longest, Is.LessThan(0.5f), "so long a heap hangs there");
        }

        [Test]
        public void Those_who_land_leave_a_stretch_of_the_orbit_that_is_full_to_those_who_circle_there([Values(12, 20)] int residents, [Values(10, 24)] int count)
        {
            FlightSpace room = FlightScene.Room();
            int through = 0, landed = 0;
            for (float from = -3f; from < 3f; from += 0.5f)
            {
                // Those have come from the same side just before and circle in one half of the orbit still.
                float First(int i, float clock) => from + MathF.PI * i / residents + room.Way * room.Pace / room.Ring * clock;
                var scene = new FlightScene(room);
                scene.Flights.Reside(Enumerable.Range(0, residents).Select(i => First(i, 0f)).ToArray());
                scene.Come(count, from, 3.9f);
                foreach (FlownDart dart in scene.Others) dart.Here = false;
                scene.Flights.Enter(scene.Others, true, -new Vector2(MathF.Cos(from), MathF.Sin(from)), 1.3f, 1.6f);
                scene.Flights.Land(true);
                var met = new HashSet<(int, int)>();
                scene.Fly(8f, () =>
                {
                    for (int i = 0; i < residents; i++)
                    {
                        float angle = First(i, scene.Flights.Clock);
                        Vector2 at = (room.Ring + 0.15f * (i % 3 - 1)) * new Vector2(MathF.Cos(angle), MathF.Sin(angle));
                        bool beyond = room.Orbit.Behind(at, 1f);
                        at = room.Orbit.Seen(at, 1f);
                        foreach (FlownDart dart in scene.Others)
                            if (dart.Flight != null && dart.Beyond == beyond && Vector2.Distance(at, dart.Pilot.Position) < 0.1f) met.Add((i, dart.Id));
                    }
                });
                through += met.Count;
                landed += count;
            }
            Assert.That((float)through / landed, Is.LessThan(0.75f), "so many of them each one flies through");
        }

        static float Angle(in FlightSpace room, int number, float clock) =>
            2f * MathF.PI * number / room.Residents + room.Way * room.Pace / room.Ring * clock;

        // Where one of those is who circle a world in no flight.
        static Vector2 Resident(in FlightSpace room, int number, float clock)
        {
            float angle = Angle(room, number, clock);
            float radius = room.Ring + 0.15f * (number % 3 - 1);
            return room.Orbit.Seen(radius * new Vector2(MathF.Cos(angle), MathF.Sin(angle)), 1f);
        }

        [Test]
        public void Those_who_land_pass_the_ones_who_live_there_on_the_outside_and_join_them_out_of_sight([Values(0f, 0.8f, 2.2f, 2.9f, -1.6f, -2.4f)] float from)
        {
            FlightSpace room = FlightScene.Room();
            room.Residents = 24;
            var scene = new FlightScene(room);
            scene.Come(10, from, 3.9f);
            foreach (FlownDart dart in scene.Others) dart.Here = false;
            scene.Flights.Enter(scene.Others, true, -new Vector2(MathF.Cos(from), MathF.Sin(from)), 1.3f, 1.6f);
            scene.Flights.Land(true);
            Assert.That(scene.Flights.Defending.All(f => f.Outside * room.Way < -0.1f), "they are to pass on the outside");
            // All of a flight have come into the orbit a moment after its leader.
            const float Moment = 0.8f;
            var since = new Dictionary<DartFlight, float>();
            scene.Fly(9f, () =>
            {
                foreach (FlownDart dart in scene.Others)
                {
                    if (dart.Flight == null || !dart.Flight.Circles) continue;
                    since.TryAdd(dart.Flight, scene.Flights.Clock);
                    if (!dart.Beyond && dart.Flight.Outside != 0f && scene.Flights.Clock > since[dart.Flight] + Moment)
                        Assert.That(room.Orbit.PlaceAt(dart.Pilot.Position, 1f).Length(), Is.GreaterThan(room.Ring), "it is in the middle of those who circle there");
                }
            });
            Assert.That(scene.Others.All(d => d.Flight != null && d.Flight.Outside == 0f), "they have joined them");
        }

        [Test]
        public void Few_of_those_who_land_where_nobody_lives_swing_out([Values(9, 18, 30)] int count, [Values(0f, 0.8f, 2.2f, 2.9f, -1.6f, -2.4f)] float from)
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Come(count, from, 3.9f);
            foreach (FlownDart dart in scene.Others) dart.Here = false;
            scene.Flights.Enter(scene.Others, true, -new Vector2(MathF.Cos(from), MathF.Sin(from)), 1.3f, 1.6f);
            scene.Flights.Land(true);
            // They spread round the orbit, so few of them come by another one on their way.
            Assert.That(scene.Flights.Defending.Count(f => f.Outside != 0f), Is.LessThanOrEqualTo(scene.Flights.Defending.Count / 3));
        }

        [Test]
        public void A_landing_that_turns_into_a_battle_is_flown_on()
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Come(12, 0.2f, 3.9f);
            scene.Flights.Enter(scene.Others, true, new Vector2(-1f, -0.2f), 1.3f, 1.6f);
            scene.Flights.Land(true);
            scene.Fly(0.8f);
            DartFlight flight = scene.Others[0].Flight;
            foreach (FlownDart dart in scene.Others) scene.Flights.Side(dart, false);
            Assert.That(scene.Flights.Defending, Is.Empty);
            scene.Flights.Prepare(0.2f, FlightScene.Body, 10, 12, 0.8f);
            scene.Flights.Engage(false);
            scene.Fly(5f);
            Assert.That(scene.Others[0].Flight, Is.SameAs(flight));
            Assert.That(scene.Others.All(d => d.Flight.Task == FlightTask.Fights));
        }

        [Test]
        public void A_flight_goes_over_to_a_new_way_without_a_jump([Values(0f, 1.9f, -2.4f)] float from)
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(24, 34, from);
            var last = new Dictionary<DartFlight, Vector2>();
            int turns = 0;
            void Look()
            {
                foreach (DartFlight flight in scene.Flights.Defending.Concat(scene.Flights.Attacking))
                {
                    if (last.TryGetValue(flight, out Vector2 before))
                        Assert.That(Vector2.Distance(before, flight.Position), Is.LessThan(flight.Speed * FlightScene.Step + 0.03f));
                    else turns++;
                    last[flight] = flight.Position;
                }
            }
            scene.Fly(4f, Look);
            scene.Flights.GoHome(true);
            scene.Fly(3f, Look);
            Assert.That(turns, Is.GreaterThan(3));
        }

        [Test]
        public void Reinforcements_do_not_fight_before_they_are_here()
        {
            var scene = new FlightScene(FlightScene.Room());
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

        [Test]
        public void Whoever_comes_later_begins_to_fight_later([Values(0.3f, -1.4f, 2.6f)] float from)
        {
            const float Later = 3.2f;
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(12, 12, from);
            scene.Fly(1.6f);
            var way = new Vector2(MathF.Cos(from), MathF.Sin(from));
            var fresh = new List<FlownDart>();
            for (int i = 0; i < 6; i++)
                fresh.Add(new FlownDart { Id = 900 + i, Pilot = new DartPilot { Position = -(3f + 0.2f * i) * way, Velocity = 1.3f * way } });
            scene.Home.AddRange(fresh);
            scene.Flights.Enter(fresh, true, way, 1.3f, Later);
            scene.Flights.Engage(true);
            scene.Fly(Later - 0.05f, () => Assert.That(scene.Others.All(o => fresh.All(d => Vector2.Distance(o.Pilot.Position, d.Pilot.Position) > 0.8f)),
                "it is not here yet"));
        }

        [TestCase(0.02f, 0f, 1f)]
        [TestCase(0.4f, 0.19f, 0.32f)]
        [TestCase(0.61f, -0.88f, 1.2f)]
        [TestCase(1f, 0f, 1f)]
        public void It_works_at_any_world(float tilt, float roll, float body)
        {
            foreach (float from in new[] { 0f, 1.1f, 2.6f, 4.4f })
            {
                var scene = new FlightScene(FlightScene.Room(tilt, roll, body));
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
            var often = new FlightScene(FlightScene.Room());
            var rarely = new FlightScene(FlightScene.Room());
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
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(24, 34, 0.4f);
            for (int i = 0; i < 200; i++) scene.Flights.Fly(FlightScene.Step);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++) scene.Flights.Fly(FlightScene.Step);
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
        }

        [Test]
        public void The_count_below_the_world_learns_how_far_a_battle_reaches()
        {
            var flights = new WorldFlights();
            flights.Set(FlightScene.Room());
            Assert.That(flights.ReachBelow(0.95f), Is.Zero);
            flights.Prepare(-0.5f * MathF.PI, FlightScene.Body, 20, 20, 0f);
            Assert.That(flights.ReachBelow(0.95f), Is.InRange(2.5f, 3.7f));
            flights.Prepare(0.5f * MathF.PI, FlightScene.Body, 20, 20, 0f);
            Assert.That(flights.ReachBelow(0.95f), Is.Zero);
        }
    }
}
