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
        // a shot got there.
        static (int fell, int shot) Fight(int home, int others, float from, Action<BattleShot> fired = null, Action<FlightScene, float> meanwhile = null)
        {
            float lasts = home < 10 ? 5f : 6f;
            var scene = new FlightScene(FlightScene.Room());
            scene.Battle(home, others, from, lasts);
            scene.Fly(1.6f);
            BattleLosses losses = scene.Flights.Losses;
            var bolts = new List<(FlownDart target, Vector2 aim, float at)>();
            var falls = new List<float>();
            int pairs = Math.Min(home, others), lost = 0, fell = 0, shot = 0;
            float every = lasts / pairs;
            for (float time = 0f; lost < pairs; time += FlightScene.Step)
            {
                while (lost < pairs && time >= (lost + 1) * every - 1e-4f)
                {
                    lost++;
                    foreach (bool defends in new[] { true, false })
                    {
                        FlownDart fallen = losses.Fallen(defends, 0);
                        Assert.That(fallen, Is.Not.Null);
                        fell++;
                        if (bolts.Any(b => b.target == fallen && MathF.Abs(b.at - time) < 0.05f && Vector2.Distance(b.aim, fallen.Pilot.Position) < 0.16f)) shot++;
                        fallen.Leave();
                        (defends ? scene.Home : scene.Others).Remove(fallen);
                    }
                }
                scene.Fly(FlightScene.Step);
                meanwhile?.Invoke(scene, time);
                falls.Clear();
                for (int k = lost + 1; k <= pairs && k * every - time < BattleLosses.Settles; k++) falls.Add(k * every - time);
                losses.Expect(true, falls);
                losses.Expect(false, falls);
                while (losses.Fires(0.5f * FlightScene.Step, out BattleShot kill))
                {
                    bolts.Add((kill.Target, kill.Aim, time + kill.Takes));
                    fired?.Invoke(kill);
                }
            }
            Assert.That(losses.Fires(9f, out _), Is.False, "nobody is left to fire at");
            return (fell, shot);
        }

        [TestCase(24, 34, 0.7f)]
        [TestCase(34, 24, 0.7f)]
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
        public void A_shot_that_kills_leaves_near_the_nose_and_as_fast_as_any_other()
        {
            Fight(24, 34, 0.4f, shot =>
            {
                Assert.That(shot.Kills);
                Assert.That(shot.Defends, Is.EqualTo(shot.Gun.Flight.Defends));
                Assert.That(shot.Target.Flight.Defends, Is.Not.EqualTo(shot.Defends));
                Vector2 way = shot.Aim - shot.Gun.Pilot.Position;
                Assert.That(way.Length() / shot.Takes, Is.InRange(3.3f, 8f));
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
                marked.Leave();
                scene.Others.Remove(marked);
                taken++;
            });
            Assert.That(taken, Is.EqualTo(1));
            Assert.That(fell, Is.EqualTo(48));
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
                scene.Flights.Losses.Expect(false, falls);
                scene.Fly(FlightScene.Step);
            }
            scene.Flights.Losses.Clear();
            Assert.That(scene.Flights.Losses.Fires(1f, out _), Is.False);
            Assert.That(scene.All.All(d => float.IsPositiveInfinity(scene.Flights.Losses.FiresIn(d))));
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
