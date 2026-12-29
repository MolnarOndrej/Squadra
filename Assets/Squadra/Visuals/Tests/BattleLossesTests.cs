using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>Exercises who falls in a battle, by whose shot, and who else fires.</summary>
    public class BattleLossesTests
    {
        static readonly float[] AllRound = { 0f, 0.8f, 1.6f, 2.4f, 3.1f, -0.8f, -1.6f, -2.4f };

        struct Fired
        {
            public Vector2 From;
            public bool Beyond;     // the target flies behind the plane of the map as it is fired at
            public float At;
            public BattleShot Shot;
            public float Range;
            public float OffNose;       // in degrees

            public float Hits => At + Shot.Takes;
        }

        // Fights a battle out and says how many fell, how many of them just as a shot got there, and what was fired. The
        // losses are at first closer together than at the end, as in the game.
        sealed class Fought
        {
            public int Fell;
            public int ShotDown;
            public float Lasts;
            public float OffAtMost;     // how far from the aim of its shot one has fallen
            public readonly List<Fired> Shots = new List<Fired>();

            public Fought(int home, int others, float from, float lasts = 6f, int homeLosses = -1, int othersLosses = -1,
                float step = FlightScene.Step, float body = FlightScene.Body, Action<FlightScene, float> meanwhile = null)
            {
                Lasts = lasts;
                var scene = new FlightScene(FlightScene.Room(body: body));
                scene.Battle(home, others, from);
                scene.Fly(1.6f);
                BattleLosses losses = scene.Flights.Losses;
                int[] lose = { homeLosses < 0 ? Math.Min(home, others) : homeLosses, othersLosses < 0 ? Math.Min(home, others) : othersLosses };
                int[] start = { home, others }, gone = new int[2];
                float Due(int side, int k) => lasts * (1f - MathF.Sqrt(MathF.Max(0f, 1f - (float)k / lose[side])));
                int Lost(int side, float time)
                {
                    int lost = 0;
                    while (lost < lose[side] && Due(side, lost + 1) <= time + 1e-4f) lost++;
                    return lost;
                }

                var falls = new List<float>();
                int before = -1;
                for (float time = step; ; time += step)
                {
                    bool over = time >= lasts;
                    if (!over && scene.Home.Count + scene.Others.Count != before)
                    {
                        before = scene.Home.Count + scene.Others.Count;
                        scene.Flights.Expect(lasts - time, home - lose[0], others - lose[1]);
                        scene.Flights.Engage(true);
                        scene.Flights.Engage(false);
                    }
                    if (!over)
                    {
                        scene.Flights.Fly(step);
                        meanwhile?.Invoke(scene, time);
                    }
                    for (int side = 0; side < 2; side++)
                    {
                        List<FlownDart> darts = side == 0 ? scene.Home : scene.Others;
                        gone[side] = start[side] - darts.Count;
                        while (gone[side] < lose[side])
                        {
                            FlownDart fallen = losses.Fallen(side == 0, Lost(side, time) - gone[side], 0, over ? 0f : 0.5f * step, !over);
                            if (fallen == null) break;
                            Fell++;
                            int shot = Shots.FindLastIndex(s => s.Shot.Target == fallen && MathF.Abs(s.Hits - time) < 0.02f + step);
                            if (shot >= 0)
                            {
                                ShotDown++;
                                OffAtMost = MathF.Max(OffAtMost, Vector2.Distance(Shots[shot].Shot.Aim, fallen.Pilot.Position));
                            }
                            scene.Remove(fallen);
                            gone[side]++;
                        }
                        Assert.That(gone[side], Is.LessThanOrEqualTo(Lost(side, time + step) + 1 + start[side] / 20), "whoever counts them sees how it stands");
                    }
                    if (over) break;
                    if (scene.Home.Count == 0 || scene.Others.Count == 0) continue;
                    for (int side = 0; side < 2; side++)
                    {
                        int lost = Lost(side, time);
                        falls.Clear();
                        for (int k = lost + 1; k <= lose[side] && Due(side, k) - time < BattleLosses.Foresees; k++) falls.Add(Due(side, k) - time);
                        losses.Expect(side == 0, lost - gone[side], falls);
                    }
                    while (losses.Fires(0.5f * step, out BattleShot kill))
                    {
                        Vector2 way = kill.Aim - kill.Gun.Pilot.Position;
                        float ahead = Vector2.Dot(way, kill.Gun.Pilot.Nose) / way.Length();
                        Shots.Add(new Fired { At = time, Shot = kill, From = kill.Gun.Pilot.Position, Beyond = kill.Target.Beyond, Range = way.Length(), OffNose = 57.3f * MathF.Acos(Math.Clamp(ahead, -1f, 1f)) });
                    }
                }
                Assert.That(gone, Is.EqualTo(lose), "as many are gone as the battle has it");
            }
        }

        [TestCase(1, 1)]
        [TestCase(2, 2)]
        [TestCase(5, 5)]
        [TestCase(6, 6)]
        [TestCase(1, 7)]
        [TestCase(9, 4)]
        [TestCase(6, 17)]
        [TestCase(16, 9)]
        [TestCase(13, 5)]
        [TestCase(24, 34)]
        [TestCase(34, 24)]
        [TestCase(12, 36)]
        [TestCase(48, 8)]
        public void Everyone_who_falls_is_shot_down(int home, int others)
        {
            float lasts = 3f + 5f * Math.Max(0f, ((float)Math.Min(home, others) / Math.Max(home, others) - 0.1f) / 0.9f);
            foreach (float from in AllRound)
            {
                var fought = new Fought(home, others, from, lasts);
                Assert.That(fought.ShotDown, Is.EqualTo(fought.Fell), $"from {from}");
                Assert.That(fought.Fell, Is.EqualTo(2 * Math.Min(home, others)));
                Assert.That(fought.OffAtMost, Is.LessThan(0.6f), "the shot was meant to get about there");
            }
        }

        [TestCase(5, 5, 20f)]
        [TestCase(24, 34, 30f)]
        [TestCase(12, 7, 45f)]
        public void They_are_in_a_long_battle_too(int home, int others, float lasts)
        {
            foreach (float from in new[] { 0f, 1.6f, -2.4f })
            {
                var fought = new Fought(home, others, from, lasts);
                Assert.That(fought.ShotDown, Is.EqualTo(fought.Fell), $"from {from}");
            }
        }

        [TestCase(24, 24, 24, 6)]
        [TestCase(24, 24, 9, 24)]
        [TestCase(8, 20, 3, 20)]
        [TestCase(6, 6, 6, 1)]
        [TestCase(5, 5, 0, 5)]
        public void They_are_if_one_side_loses_more_than_the_other(int home, int others, int homeLosses, int othersLosses)
        {
            foreach (float from in AllRound)
            {
                var fought = new Fought(home, others, from, 7f, homeLosses, othersLosses);
                Assert.That(fought.ShotDown, Is.EqualTo(fought.Fell), $"from {from}");
            }
        }

        [TestCase(1f / 144f)]
        [TestCase(1f / 30f)]
        [TestCase(1f / 20f)]
        public void They_are_at_any_frame_rate(float step)
        {
            foreach (float from in new[] { 0f, 1.6f, -2.4f })
            {
                foreach ((int home, int others) in new[] { (3, 3), (24, 34) })
                {
                    var fought = new Fought(home, others, from, 6f, step: step);
                    Assert.That(fought.ShotDown, Is.EqualTo(fought.Fell), $"{home} against {others} from {from}");
                }
            }
        }

        [TestCase(0.32f)]
        [TestCase(0.7f)]
        public void They_are_at_a_small_world(float body)
        {
            foreach (float from in new[] { 0f, 1.6f, -2.4f })
            {
                var fought = new Fought(12, 17, from, 6f, body: body);
                Assert.That(fought.ShotDown, Is.EqualTo(fought.Fell), $"from {from}");
            }
        }

        [TestCase(1, 1)]
        [TestCase(5, 5)]
        [TestCase(24, 24)]
        public void Nobody_is_shot_down_before_its_last_shot(int home, int others)
        {
            foreach (float from in AllRound)
            {
                var fought = new Fought(home, others, from);
                foreach (Fired last in fought.Shots)
                {
                    foreach (Fired other in fought.Shots)
                        if (other.Shot.Target == last.Shot.Gun) Assert.That(last.At, Is.LessThan(other.Hits), $"from {from}");
                    Assert.That(last.Hits, Is.LessThan(fought.Lasts), "it hits before the battle ends");
                }
            }
        }

        [Test]
        public void The_last_two_fire_at_each_other_together()
        {
            foreach (float from in AllRound)
            {
                List<Fired> shots = new Fought(1, 1, from).Shots;
                Assert.That(shots.Count, Is.EqualTo(2));
                Assert.That(shots[0].Shot.Gun, Is.SameAs(shots[1].Shot.Target));
                Assert.That(shots[1].At - shots[0].At, Is.LessThan(0.1f));
            }
        }

        [Test]
        public void The_last_two_wait_until_they_have_each_other_before_their_guns([Values(1, 3, 6)] int count, [Values(8f, 9.7f, 15f)] float lasts)
        {
            foreach (float from in AllRound)
                foreach (Fired fired in new Fought(count, count, from, lasts).Shots.TakeLast(2))
                    Assert.That(fired.OffNose, Is.LessThan(40f), $"from {from}");
        }

        [Test]
        public void Nobody_is_fired_at_behind_the_world_or_through_it()
        {
            int beyond = 0;
            float outline = FlightScene.Room().Clear;
            foreach ((int home, int others) in new[] { (34, 24), (24, 34), (60, 12) })
            {
                foreach (float from in AllRound)
                {
                    var fought = new Fought(home, others, from);
                    foreach (Fired fired in fought.Shots)
                    {
                        if (!fired.Beyond) continue;
                        beyond++;
                        // At the very end it is enough to look out a little.
                        float least = fired.At > fought.Lasts - 0.3f ? 0.7f * outline : 0.98f * outline;
                        for (int i = 0; i <= 10; i++)
                            Assert.That(Vector2.Lerp(fired.From, fired.Shot.Aim, 0.1f * i).Length(), Is.GreaterThan(least), $"from {from}");
                    }
                }
            }
            Assert.That(beyond, Is.GreaterThan(5), "whoever is beyond the world but beside its outline can be hit");
        }

        [Test]
        public void Few_are_left_alone_or_in_pairs()
        {
            int few = 0, all = 0;
            foreach (float from in AllRound)
                new Fought(24, 34, from, meanwhile: (scene, time) =>
                {
                    // Three quarters of the losses have fallen by then.
                    if (time < 3f || time > 5f) return;
                    foreach (DartFlight flight in scene.Flights.Defending.Concat(scene.Flights.Attacking))
                    {
                        all += flight.Count;
                        if (flight.Count < 3) few += flight.Count;
                    }
                });
            Assert.That((float)few / all, Is.LessThan(0.2f), "the smallest flight falls first, and what is left of one joins another");
        }

        [TestCase(24, 34)]
        [TestCase(20, 30)]
        [TestCase(30, 30)]
        [TestCase(40, 50)]
        public void A_flight_that_is_whole_again_makes_for_no_other_one(int home, int others)
        {
            foreach (float from in AllRound)
                new Fought(home, others, from, meanwhile: (scene, time) =>
                {
                    foreach (DartFlight flight in scene.Flights.Defending.Concat(scene.Flights.Attacking))
                        if (flight.Count > 2) Assert.That(flight.Joins, Is.Null, "it would keep to the turn of one that may be gone");
                });
        }

        [Test]
        public void A_shot_that_kills_leaves_near_the_nose_and_as_fast_as_any_other_until_time_runs_out()
        {
            int all = 0, straight = 0;
            foreach (float from in AllRound)
            {
                var fought = new Fought(24, 34, from, 6.5f);
                foreach (Fired fired in fought.Shots)
                {
                    float speed = fired.Range / fired.Shot.Takes;
                    Assert.That(fired.Shot.Kills);
                    all++;
                    if (fired.OffNose < 30f && speed < 8f) straight++;
                    if (fired.At > fought.Lasts - 0.75f) continue;
                    Assert.That(speed, Is.InRange(3.3f, 10f));
                    Assert.That(fired.Range, Is.LessThan(3.2f), "nobody hits from so far");
                    Assert.That(fired.OffNose, Is.LessThan(55f));
                }
            }
            Assert.That((float)straight / all, Is.GreaterThan(0.93f));
        }

        [Test]
        public void When_the_marked_one_is_gone_another_falls()
        {
            // The one a shot is on its way to is taken away, as when its side is edited. The shot that was meant for it does
            // not count for the loss.
            FlownDart marked = null;
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(24, 34, 0.4f);
            scene.Fly(2.2f);
            BattleLosses losses = scene.Flights.Losses;
            scene.Flights.Expect(6f, 0, 10);
            var fired = new List<FlownDart>();
            FlownDart fallen = null;
            float due = 0.4f;
            for (int i = 0; i < 120 && fallen == null; i++)
            {
                losses.Expect(false, due <= 0f ? 1 : 0, due <= 0f ? new List<float>() : new List<float> { due });
                while (losses.Fires(0.5f * FlightScene.Step, out BattleShot kill))
                {
                    fired.Add(kill.Target);
                    if (marked != null) continue;
                    marked = kill.Target;
                    scene.Remove(marked);
                }
                scene.Fly(FlightScene.Step);
                due -= FlightScene.Step;
                fallen = losses.Fallen(false, due <= 0f ? 1 : 0, 0, 0.5f * FlightScene.Step, true);
            }
            Assert.That(marked, Is.Not.Null);
            Assert.That(fallen, Is.Not.Null.And.Not.SameAs(marked));
            Assert.That(fired, Does.Contain(fallen));
        }

        [Test]
        public void A_shot_on_its_way_is_not_called_back()
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(24, 24, 0.4f);
            scene.Fly(1.9f);
            BattleLosses losses = scene.Flights.Losses;
            scene.Flights.Expect(6f, 0, 0);
            BattleShot shot = default;
            for (int i = 0; i < 90 && shot.Target == null; i++)
            {
                losses.Expect(false, 1, new List<float>());
                losses.Fires(0.5f * FlightScene.Step, out shot);
                if (shot.Target == null) scene.Fly(FlightScene.Step);
            }
            Assert.That(shot.Target, Is.Not.Null);
            FlownDart fallen = null;
            for (float left = shot.Takes; left > -0.05f && fallen == null; left -= FlightScene.Step)
            {
                // It has turned out that nobody is to fall for now.
                losses.Expect(false, 0, new List<float>());
                scene.Fly(FlightScene.Step);
                fallen = losses.Fallen(false, 0, 0, 0.5f * FlightScene.Step, true);
            }
            Assert.That(fallen, Is.SameAs(shot.Target));
        }

        [Test]
        public void Nobody_fires_two_shots_that_kill_at_once()
        {
            foreach (float from in AllRound)
            {
                var fought = new Fought(24, 34, from);
                var last = new Dictionary<FlownDart, float>();
                foreach (Fired fired in fought.Shots)
                {
                    // At the very end there are too few left to share them out. The flights are a step further on than this clock.
                    if (fired.At + FlightScene.Step > fought.Lasts - 0.26f) break;
                    if (last.TryGetValue(fired.Shot.Gun, out float before)) Assert.That(fired.At - before, Is.GreaterThan(0.15f));
                    last[fired.Shot.Gun] = fired.At;
                }
            }
        }

        [Test]
        public void Nobody_is_marked_any_more_once_the_battle_is_over()
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(24, 24, 0.4f);
            scene.Fly(1.9f);
            var falls = new List<float> { 0.1f, 0.25f, 0.3f };
            for (int i = 0; i < 3; i++)
            {
                scene.Flights.Losses.Expect(false, 0, falls);
                scene.Fly(FlightScene.Step);
            }
            scene.Flights.Losses.Clear();
            Assert.That(scene.Flights.Losses.Fires(1f, out _), Is.False);
            Assert.That(scene.All.All(d => float.IsPositiveInfinity(scene.Flights.Losses.FiresIn(d))));
        }

        [Test]
        public void One_who_has_fallen_too_soon_counts_even_if_nobody_else_is_to_fall_yet()
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(24, 24, 0.4f);
            scene.Fly(1.9f);
            Assert.DoesNotThrow(() => scene.Flights.Losses.Expect(true, -1, new List<float>()));
            Assert.That(scene.Flights.Losses.Fallen(true, -1, 0, 0f, true), Is.Null);
        }

        [Test]
        public void Nobody_falls_without_a_shot_before_the_battle_is_over()
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(24, 24, 0.4f);
            scene.Fly(1.9f);
            // Nobody is there to fire any more.
            foreach (FlownDart dart in scene.Others.ToArray()) scene.Remove(dart);
            BattleLosses losses = scene.Flights.Losses;
            var falls = new List<float>();
            for (int i = 0; i < 100; i++)
            {
                losses.Expect(true, 1, falls);
                Assert.That(losses.Fires(0.1f, out _), Is.False);
                Assert.That(losses.Fallen(true, 1, 0, 0f, true), Is.Null);
                scene.Fly(FlightScene.Step);
            }
            Assert.That(losses.Fallen(true, 1, 0, 0f, false), Is.Not.Null, "then somebody has to");
            Assert.That(losses.Fallen(true, 0, 0, 0f, false), Is.Null, "but nobody else");
        }

        [Test]
        public void Rather_one_goes_whom_the_world_hides_if_there_was_no_shot()
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(40, 6, 0.4f);
            for (int i = 0; i < 200; i++)
            {
                scene.Fly(FlightScene.Step);
                bool hidden = scene.Home.Any(d => d.Beyond && d.Pilot.Position.Length() < scene.Space.Clear);
                if (!hidden) continue;
                FlownDart fallen = scene.Falls(true);
                Assert.That(fallen.Beyond && fallen.Pilot.Position.Length() < scene.Space.Clear);
                return;
            }
            Assert.Fail("nobody is behind the world");
        }

        [TestCase(5, 5)]
        [TestCase(24, 34)]
        public void The_others_only_fire_at_an_enemy_ahead_and_a_flight_together(int home, int others)
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(home, others, 0.4f);
            scene.Fly(1.6f);
            BattleGuns guns = scene.Flights.Guns;
            int shots = 0, together = 0;
            DartFlight last = null;
            bool[] fired = new bool[2];
            for (int i = 0; i < 100; i++)
            {
                scene.Fly(0.05f);
                FlownDart gun = guns.Next();
                if (gun == null) continue;
                Assert.That(guns.Bears(gun, 1f, 5.5f, out BattleShot shot));
                Vector2 way = shot.Target.Pilot.Position - gun.Pilot.Position;
                Assert.That(way.Length(), Is.LessThan(2.5f));
                Assert.That(Vector2.Dot(way, gun.Pilot.Nose) / way.Length(), Is.GreaterThan(0.93f));
                Assert.That(shot.Kills, Is.False);
                Assert.That(shot.Target.Flight.Defends, Is.Not.EqualTo(gun.Flight.Defends));
                shots++;
                if (gun.Flight == last) together++;
                last = gun.Flight;
                fired[gun.Flight.Defends ? 1 : 0] = true;
            }
            Assert.That(shots, Is.GreaterThan(home < 10 ? 10 : 60));
            Assert.That(together, Is.GreaterThan(shots / 4));
            Assert.That(fired[0] && fired[1], "both sides fire");
        }

        [Test]
        public void Nobody_fires_without_an_enemy()
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(12, 12, 0.4f);
            scene.Fly(1.9f);
            foreach (FlownDart dart in scene.Others) dart.Leave();
            Assert.That(scene.Flights.Guns.Next(), Is.Null);
        }
    }
}
