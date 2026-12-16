using System;
using System.Collections.Generic;
using NUnit.Framework;
using Squadra.DodgePractice;

namespace Squadra.Tests
{
    /// <summary>
    /// Crossfires: two threats along two lanes that reach the Dart together and that one move escapes, each its own
    /// outcome; refused without a shared escape; drawn by the drill only from their streak and outside a rush.
    /// </summary>
    public class DodgeCrossfireTests
    {
        static DodgeVolley SideBolts => ScriptedLaunches.Crossfire(ScriptedLaunches.Bolt(DodgeLane.Left), ScriptedLaunches.Bolt(DodgeLane.Right));

        [Test]
        public void A_crossfire_that_no_move_escapes_is_refused()
        {
            // A side bolt is escaped up or down, one from below left or right.
            Assert.Throws<ArgumentException>(() =>
                new DodgeVolley(ScriptedLaunches.Bolt(DodgeLane.Left), ScriptedLaunches.Bolt(DodgeLane.Below)));
            Assert.Throws<ArgumentException>(() =>
                new DodgeVolley(ScriptedLaunches.Salvo(DodgeLane.Left, DodgeSpot.Up), ScriptedLaunches.Salvo(DodgeLane.Right, DodgeSpot.Down)));
        }

        [Test]
        public void A_crossfire_along_one_lane_or_with_an_Orb_is_refused()
        {
            Assert.Throws<ArgumentException>(() =>
                new DodgeVolley(ScriptedLaunches.Bolt(DodgeLane.Left), ScriptedLaunches.Salvo(DodgeLane.Left, DodgeSpot.Up)));
            Assert.Throws<ArgumentException>(() =>
                new DodgeVolley(ScriptedLaunches.Bolt(DodgeLane.Left), ScriptedLaunches.Orb(DodgeLane.Right)));
        }

        [Test]
        public void A_crossfires_threats_reach_the_Dart_together_and_count_as_one_launch_of_their_stretch()
        {
            var driver = new DodgeDriver(new DodgeTuning { RushFromLevel = 1 }, SideBolts);

            Incoming first = driver.Next();
            Incoming second = driver.Next();

            Assert.AreSame(second, first.Partner);
            Assert.AreSame(first, second.Partner);
            Assert.AreEqual(first.LaunchTime, second.LaunchTime);
            Assert.AreEqual(first.Speed, second.Speed);
            Assert.AreEqual(first.CrossingTime, second.CrossingTime);
            Assert.AreEqual(DodgeLane.Left, first.Lane);
            Assert.AreEqual(DodgeLane.Right, second.Lane);

            // Six crossfires make a calm stretch: the seventh launch opens a rush.
            driver.Tap(DodgeKey.W, first.LastCallOpens - 0.1d);
            driver.Finish(second);
            driver.Play(10, incoming => incoming.LastCallOpens - 0.1d);
            driver.Run.AdvanceTo(driver.Run.NextLaunch);
            Assert.AreEqual(0, driver.Launches[11].Rush);
            Assert.AreEqual(1, driver.Launches[12].Rush);
        }

        [Test]
        public void One_move_in_their_last_call_dodges_both_for_an_Orb_each()
        {
            var driver = new DodgeDriver(new DodgeTuning(), SideBolts);
            Incoming first = driver.Next();
            Incoming second = driver.Next();

            driver.Tap(DodgeKey.W, first.LastCallOpens);

            Assert.AreEqual(DodgeResult.LastCallDodged, driver.Finish(first).Result);
            Assert.AreEqual(DodgeResult.LastCallDodged, driver.Finish(second).Result);
            Assert.AreEqual(4, driver.Run.Streak);
            Assert.AreEqual(2, driver.Run.Orbs);
        }

        [Test]
        public void A_move_that_escapes_only_one_takes_a_hit_from_the_other()
        {
            // A bolt from ahead is escaped by any move, one from the left only up or down.
            var driver = new DodgeDriver(new DodgeTuning(),
                ScriptedLaunches.Crossfire(ScriptedLaunches.Bolt(DodgeLane.Front), ScriptedLaunches.Bolt(DodgeLane.Left)));
            Incoming front = driver.Next();
            Incoming left = driver.Next();

            driver.Tap(DodgeKey.A, front.LastCallOpens - 0.1d);

            Assert.AreEqual(DodgeResult.Dodged, driver.Finish(front).Result);
            Assert.AreEqual(DodgeResult.Hit, driver.Finish(left).Result);
            Assert.AreEqual(0, driver.Run.Streak);
        }

        [Test]
        public void The_drills_launches_send_crossfires_only_from_their_streak_and_outside_a_rush()
        {
            var tuning = new DodgeTuning { CrossfireChance = 1d, OrbChance = 0d };
            var launches = new RandomLaunches(5);

            for (int i = 0; i < 300; i++)
            {
                Assert.IsFalse(launches.Next(tuning, tuning.CrossfireFromStreak - 1, false, DodgeControls.Lanes).IsCrossfire);
                Assert.IsFalse(launches.Next(tuning, tuning.CrossfireFromStreak + 5, true, DodgeControls.Lanes).IsCrossfire);
            }

            int crossfires = 0;
            var pairs = new HashSet<string>();
            for (int i = 0; i < 4000; i++)
            {
                DodgeVolley volley = launches.Next(tuning, tuning.CrossfireFromStreak, false, DodgeControls.Lanes);
                if (!volley.IsCrossfire) continue;

                crossfires++;
                Assert.AreNotEqual(volley.First.Lane, volley.Second.Lane);
                Assert.IsTrue(DodgeVolley.HaveCommonEscape(volley.First, volley.Second));
                pairs.Add(volley.First.Lane + " " + volley.Second.Lane);
            }

            Assert.That(crossfires, Is.GreaterThan(3600), "nearly every threat finds a partner");
            // Left and right, either side and ahead, and below and ahead, either way round; never a side and below.
            Assert.AreEqual(8, pairs.Count, "every pair of lanes that shares an escape comes up");
        }

        [Test]
        public void The_drills_crossfires_come_by_their_chance()
        {
            var tuning = new DodgeTuning { OrbChance = 0d };
            var launches = new RandomLaunches(9);
            int crossfires = 0;

            for (int i = 0; i < 4000; i++)
                if (launches.Next(tuning, 20, false, DodgeControls.Lanes).IsCrossfire)
                    crossfires++;

            // A quarter of the threats, less the few that find no partner.
            Assert.That(crossfires, Is.InRange(850, 1100));
        }

        [Test]
        public void A_run_of_the_drills_launches_with_crossfires_is_dodged_by_one_move_each_time()
        {
            var tuning = new DodgeTuning { CrossfireFromStreak = 0, CrossfireChance = 0.5d };
            var driver = new DodgeDriver(tuning, new DodgeProgress(tuning.XpPerLevel), new RandomLaunches(3));

            driver.Play(400, incoming => incoming.LastCallCloses);

            int partners = 0;
            foreach (DodgeOutcome outcome in driver.Outcomes)
            {
                DodgeResult expected = outcome.Incoming.IsThreat ? DodgeResult.LastCallDodged : DodgeResult.Caught;
                Assert.AreEqual(expected, outcome.Result, "launch " + outcome.Incoming.Id);
                if (outcome.Incoming.Partner != null) partners++;
            }

            Assert.That(partners, Is.GreaterThan(100));
        }
    }
}
