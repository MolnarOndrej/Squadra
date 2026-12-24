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
        // Fights a battle out in which a pair falls at even intervals. Says how many fell, and how many of them because
        // a shot got there. Nobody falls much sooner or later than the battle has it.
        static (int fell, int shot) Fight(int home, int others, float from, Action<BattleShot> fired = null, Action<FlightScene, float> meanwhile = null)
        {
            float lasts = home < 10 ? 5f : 6f;
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(home, others, from, lasts);
            scene.Fly(1.6f);
            BattleLosses losses = scene.Flights.Losses;
            var bolts = new List<(FlownDart target, Vector2 aim, float at)>();
            var falls = new List<float>();
            int pairs = Math.Min(home, others), taken = 0, shot = 0;
            var fell = new int[2];
            float every = lasts / pairs;
            scene.Flights.Expect(lasts, home - pairs, others - pairs);
            int Fallen(float time) => Math.Clamp((int)MathF.Floor(time / every + 1e-3f), 0, pairs);
            for (float time = 0f; time < lasts + FlightScene.Step; time += FlightScene.Step)
            {
                foreach (bool defends in new[] { true, false })
                {
                    int side = defends ? 0 : 1;
                    while (true)
                    {
                        FlownDart fallen = losses.Fallen(defends, Fallen(time) - fell[side] - (defends ? 0 : taken), 0, 0.5f * FlightScene.Step, time < lasts);
                        if (fallen == null) break;
                        fell[side]++;
                        if (bolts.Any(b => b.target == fallen && MathF.Abs(b.at - time) < 0.05f && Vector2.Distance(b.aim, fallen.Pilot.Position) < 0.16f)) shot++;
                        scene.Remove(fallen);
                    }
                    int gone = fell[side] + (defends ? 0 : taken);
                    Assert.That(gone, Is.InRange(Fallen(time - 0.4f), Fallen(time + 0.76f)), "about as many are gone as have fallen");
                    int ahead = 1 + (defends ? home : others) / 20 + (time > lasts - 1.4f ? 1 : 0);
                    Assert.That(gone, Is.LessThanOrEqualTo(Fallen(time + FlightScene.Step) + ahead), "whoever counts them sees how it stands");
                }
                scene.Fly(FlightScene.Step);
                int before = scene.Others.Count;
                meanwhile?.Invoke(scene, time);
                taken += before - scene.Others.Count;
                falls.Clear();
                for (int k = Fallen(time) + 1; k <= pairs && k * every - time < BattleLosses.Foresees; k++) falls.Add(k * every - time);
                losses.Expect(true, Fallen(time) - fell[0], falls);
                losses.Expect(false, Fallen(time) - fell[1] - taken, falls);
                while (losses.Fires(0.5f * FlightScene.Step, out BattleShot kill))
                {
                    bolts.Add((kill.Target, kill.Aim, time + kill.Takes));
                    fired?.Invoke(kill);
                }
            }
            Assert.That(losses.Fires(9f, out _), Is.False, "nobody is left to fire at");
            Assert.That(fell[0], Is.EqualTo(pairs));
            Assert.That(fell[1] + taken, Is.EqualTo(pairs));
            return (fell[0] + fell[1], shot);
        }

        [TestCase(24, 34, 0.85f)]
        [TestCase(34, 24, 0.85f)]
        [TestCase(12, 36, 0.8f)]
        [TestCase(5, 5, 0.75f)]
        [TestCase(6, 6, 0.75f)]
        public void Those_who_fall_have_been_shot_at(int home, int others, float share)
        {
            int fell = 0, shot = 0;
            foreach (float from in new[] { 0f, 0.8f, 1.6f, 2.4f, 3.1f, -0.8f, -1.6f, -2.4f })
            {
                (int f, int s) = Fight(home, others, from);
                fell += f;
                shot += s;
            }
            Assert.That((float)shot / fell, Is.GreaterThan(share), $"{shot} of {fell}");
        }

        [Test]
        public void Few_are_left_alone_or_in_pairs()
        {
            int few = 0, all = 0;
            foreach (float from in new[] { 0f, 0.8f, 1.6f, 2.4f, 3.1f, -0.8f, -1.6f, -2.4f })
                Fight(24, 34, from, null, (scene, time) =>
                {
                    if (time < 4.2f) return;
                    foreach (DartFlight flight in scene.Flights.Defending.Concat(scene.Flights.Attacking))
                    {
                        all += flight.Count;
                        if (flight.Count < 3) few += flight.Count;
                    }
                });
            Assert.That((float)few / all, Is.LessThan(0.195f), "the smallest flight falls first, and what is left of one joins another");
        }

        [Test]
        public void A_shot_that_kills_leaves_near_the_nose_and_as_fast_as_any_other()
        {
            Fight(24, 34, 0.4f, shot =>
            {
                Assert.That(shot.Kills);
                Assert.That(shot.Defends, Is.EqualTo(shot.Gun.Flight.Defends));
                Assert.That(shot.Target.Flight.Defends, Is.Not.EqualTo(shot.Defends));
                Vector2 way = shot.Aim - shot.Gun.Pilot.Position;
                Assert.That(way.Length() / shot.Takes, Is.InRange(3.3f, 8f));
                Assert.That(way.Length(), Is.LessThan(2.1f), "nobody hits from so far");
                Assert.That(Vector2.Dot(way, shot.Gun.Pilot.Nose) / way.Length(), Is.GreaterThan(0.85f));
            });
        }

        [Test]
        public void When_the_marked_one_is_gone_another_falls()
        {
            FlownDart marked = null;
            int taken = 0;
            (int fell, _) = Fight(24, 34, 0.4f, shot => marked ??= shot.Target.Flight.Defends ? null : shot.Target, (scene, _) =>
            {
                if (marked == null || taken > 0) return;
                scene.Remove(marked);
                taken++;
            });
            Assert.That(taken, Is.EqualTo(1));
            Assert.That(fell, Is.EqualTo(47), "whoever is gone already counts as fallen");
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
        public void Nobody_waits_for_a_shot_longer_than_a_moment()
        {
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(24, 24, 0.4f);
            scene.Fly(1.9f);
            // Nobody is there to fire any more.
            foreach (FlownDart dart in scene.Others.ToArray()) scene.Remove(dart);
            BattleLosses losses = scene.Flights.Losses;
            var falls = new List<float>();
            float waited = 0f;
            while (true)
            {
                losses.Expect(true, 1, falls);
                if (losses.Fallen(true, 1, 0, 0f, true) != null) break;
                scene.Fly(FlightScene.Step);
                waited += FlightScene.Step;
                Assert.That(waited, Is.LessThan(0.5f));
            }
            Assert.That(waited, Is.GreaterThan(0.2f));
            Assert.That(losses.Fallen(true, 0, 0, 0f, true), Is.Null, "nobody else has to");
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
                Assert.That(way.Length(), Is.LessThan(2f));
                Assert.That(Vector2.Dot(way, gun.Pilot.Nose) / way.Length(), Is.GreaterThan(0.95f));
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
