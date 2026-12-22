using System.Collections.Generic;
using NUnit.Framework;
using Squadra.DodgePractice;

namespace Squadra.Tests
{
    /// <summary>
    /// The Dart's shield: what each hit takes from it, and how the run ends with the hit that takes the last of it, or as
    /// the player leaves.
    /// </summary>
    public class DodgeShieldTests
    {
        static readonly DodgeVolley SideBolts =
            ScriptedLaunches.Crossfire(ScriptedLaunches.Bolt(DodgeLane.Left), ScriptedLaunches.Bolt(DodgeLane.Right));

        static double Never(Incoming incoming) => double.NaN;

        static double Safely(Incoming incoming) => incoming.LastCallOpens - 0.1d;

        // A shield that two bolts break.
        static DodgeTuning Thin() => new DodgeTuning { BoltDrain = 50, BarDrain = 100 };

        static DodgeDriver Bolts(DodgeTuning tuning) => new DodgeDriver(tuning, ScriptedLaunches.Bolt(DodgeLane.Front));

        [Test]
        public void A_run_starts_with_a_whole_shield()
        {
            DodgeDriver driver = Bolts(new DodgeTuning());

            Assert.AreEqual(100, driver.Run.ShieldEnergy);
            Assert.IsFalse(driver.Run.Over);
        }

        [Test]
        public void A_bar_takes_more_from_the_shield_than_a_bolt_or_a_salvo()
        {
            var tuning = new DodgeTuning { BoltDrain = 10, BarDrain = 25 };
            var driver = new DodgeDriver(tuning, ScriptedLaunches.Bolt(DodgeLane.Left),
                ScriptedLaunches.Salvo(DodgeLane.Left, DodgeSpot.Up), ScriptedLaunches.Bar());

            driver.Play(3, Never);

            CollectionAssert.AreEqual(new[] { 90, 80, 55 },
                new[] { driver.Outcomes[0].ShieldEnergy, driver.Outcomes[1].ShieldEnergy, driver.Outcomes[2].ShieldEnergy });
            Assert.AreEqual(55, driver.Run.ShieldEnergy);
        }

        [Test]
        public void Only_hits_take_energy_and_nothing_gives_it_back()
        {
            var driver = new DodgeDriver(new DodgeTuning(), ScriptedLaunches.Bolt(DodgeLane.Front),
                ScriptedLaunches.Orb(DodgeLane.Front));

            driver.Play(1, Never);
            driver.Play(1, Never);
            driver.Play(4, Safely);

            Assert.AreEqual(DodgeResult.Caught, driver.Outcomes[1].Result);
            Assert.AreEqual(DodgeResult.Dodged, driver.Outcomes[2].Result);
            Assert.AreEqual(90, driver.Run.ShieldEnergy);
        }

        [Test]
        public void The_hit_that_takes_the_last_of_the_energy_breaks_the_shield_and_ends_the_run()
        {
            DodgeDriver driver = Bolts(new DodgeTuning { BoltDrain = 40 });

            driver.Play(3, Never);

            CollectionAssert.AreEqual(new[] { 60, 20, 0 },
                new[] { driver.Outcomes[0].ShieldEnergy, driver.Outcomes[1].ShieldEnergy, driver.Outcomes[2].ShieldEnergy });
            CollectionAssert.AreEqual(new[] { false, false, true },
                new[] { driver.Outcomes[0].BrokeShield, driver.Outcomes[1].BrokeShield, driver.Outcomes[2].BrokeShield });
            Assert.IsTrue(driver.Run.Over);
        }

        [Test]
        public void The_run_is_over_before_the_breaking_hit_is_told()
        {
            DodgeDriver driver = Bolts(new DodgeTuning { BoltDrain = 100 });
            bool over = false;
            driver.Run.Resolved += _ => over = driver.Run.Over;

            driver.Play(1, Never);

            Assert.IsTrue(over);
        }

        [Test]
        public void Once_the_run_is_over_time_passes_and_nothing_more_happens()
        {
            DodgeDriver driver = Bolts(Thin());
            driver.Play(2, Never);
            int launches = driver.Launches.Count;
            double ended = driver.Run.Time;

            driver.Run.Advance(60d);

            Assert.AreEqual(ended + 60d, driver.Run.Time, 1e-9);
            Assert.AreEqual(launches, driver.Launches.Count);
            Assert.AreEqual(2, driver.Outcomes.Count);
            Assert.AreEqual(double.PositiveInfinity, driver.Run.NextLaunch);
            Assert.IsFalse(driver.Run.Rushing);
        }

        [Test]
        public void Leaving_ends_the_run_and_calls_off_what_is_on_its_way()
        {
            var tuning = new DodgeTuning { StartGap = 0.2d, MinGap = 0.2d, CueLeadSeconds = 4d };
            DodgeDriver driver = Bolts(tuning);
            driver.Run.Advance(3.5d);
            Assert.Greater(driver.Run.InFlight.Count, 1, "several are on their way");
            int launches = driver.Launches.Count;

            driver.Run.Leave();
            driver.Run.Advance(60d);

            Assert.IsTrue(driver.Run.Over);
            Assert.IsEmpty(driver.Run.InFlight);
            Assert.AreEqual(launches, driver.Launches.Count);
            Assert.IsEmpty(driver.Outcomes, "nothing reaches a Dart that has left");
            Assert.AreEqual(100, driver.Run.ShieldEnergy);
        }

        [Test]
        public void Leaving_keeps_what_the_run_earned_and_takes_no_more_moves()
        {
            DodgeDriver driver = Bolts(new DodgeTuning());
            driver.Play(2, Safely);
            int xp = driver.XpEarned;
            int streak = driver.Run.Streak;
            int moves = driver.Manoeuvres.Count;

            driver.Run.Leave();
            driver.Run.Press(DodgeKey.A);
            driver.Run.Advance(1d);

            Assert.Greater(xp, 0);
            Assert.AreEqual(xp, driver.XpEarned);
            Assert.AreEqual(streak, driver.Run.Streak);
            Assert.AreEqual(moves, driver.Manoeuvres.Count);
        }

        [Test]
        public void Leaving_during_a_rush_ends_the_rush()
        {
            var tuning = new DodgeTuning { BoltDrain = 0 };
            var driver = new DodgeDriver(tuning, new DodgeProgress(tuning.XpPerLevel), ScriptedLaunches.Bolt(DodgeLane.Front));
            bool rush = false;
            driver.Run.RushStarting += () => rush = true;
            for (int i = 0; i < 400 && !rush; i++) driver.Play(1, Safely);
            Assert.IsTrue(driver.Run.Rushing, "a rush is under way");

            driver.Run.Leave();

            Assert.IsFalse(driver.Run.Rushing);
        }

        [Test]
        public void Leaving_a_run_that_is_over_changes_nothing()
        {
            DodgeDriver driver = Bolts(new DodgeTuning { BoltDrain = 100 });
            driver.Play(1, Never);

            driver.Run.Leave();

            Assert.IsTrue(driver.Run.Over);
            Assert.AreEqual(1, driver.Outcomes.Count);
            Assert.AreEqual(0, driver.Run.ShieldEnergy);
        }

        [Test]
        public void What_is_still_on_its_way_as_the_shield_breaks_is_called_off()
        {
            // Launched so close together that several are in flight at once.
            var tuning = new DodgeTuning { BoltDrain = 100, StartGap = 0.2d, MinGap = 0.2d, CueLeadSeconds = 4d };
            DodgeDriver driver = Bolts(tuning);
            Incoming first = driver.Next();
            driver.Run.AdvanceTo(first.CrossingTime - 0.001d);
            Assert.That(driver.Run.InFlight.Count, Is.GreaterThan(1), "another is on its way");

            driver.Run.Advance(30d);

            Assert.AreEqual(1, driver.Outcomes.Count);
            Assert.AreEqual(0, driver.Run.InFlight.Count);
        }

        [Test]
        public void A_crossfire_whose_first_threat_breaks_the_shield_ends_with_it()
        {
            var driver = new DodgeDriver(new DodgeTuning { BoltDrain = 100 }, SideBolts);

            driver.Run.Advance(30d);

            Assert.AreEqual(2, driver.Launches.Count);
            Assert.AreEqual(1, driver.Outcomes.Count);
            Assert.IsTrue(driver.LastOutcome.BrokeShield);
        }

        [Test]
        public void Both_threats_of_a_crossfire_take_their_share()
        {
            var driver = new DodgeDriver(new DodgeTuning { BoltDrain = 10 }, SideBolts);

            driver.Finish(driver.Next());

            Assert.AreEqual(2, driver.Outcomes.Count);
            Assert.AreEqual(80, driver.Run.ShieldEnergy);
        }

        [Test]
        public void Waiting_forever_for_what_never_comes_ends_at_once()
        {
            DodgeDriver driver = Bolts(new DodgeTuning { BoltDrain = 100 });
            driver.Play(1, Never);

            driver.Run.AdvanceTo(driver.Run.NextLaunch);

            Assert.AreEqual(1, driver.Outcomes.Count);
        }

        [Test]
        public void A_press_after_the_end_starts_no_move()
        {
            DodgeDriver driver = Bolts(Thin());
            driver.Play(2, Never);

            driver.Tap(DodgeKey.W, driver.Run.Time + 0.5d);
            driver.Run.Advance(1d);

            Assert.AreEqual(0, driver.Manoeuvres.Count);
            Assert.AreEqual(0, driver.Dropped.Count);
            Assert.IsTrue(driver.Run.Pose.IsNeutral);
        }

        [Test]
        public void A_press_still_waiting_as_the_shield_breaks_is_dropped()
        {
            // A roll along the bolt's own lane doesn't escape it, and the next press waits for it to come back.
            var driver = new DodgeDriver(new DodgeTuning { BoltDrain = 100 }, ScriptedLaunches.Bolt(DodgeLane.Left));
            Incoming bolt = driver.Next();
            double free = bolt.CrossingTime + 0.02d;
            driver.Tap(DodgeKey.A, free - driver.Tuning.FreeAfterSeconds);
            driver.Tap(DodgeKey.W, free - 0.05d);
            Assert.IsTrue(driver.Run.PressWaiting);

            driver.Finish(bolt);
            driver.Run.Advance(1d);

            Assert.IsTrue(driver.Run.Over);
            Assert.IsFalse(driver.Run.PressWaiting);
            CollectionAssert.AreEqual(new[] { DodgeManoeuvre.RollLeft }, driver.Manoeuvres);
            CollectionAssert.AreEqual(new[] { DodgeManoeuvre.Lift }, driver.Dropped);
        }

        [Test]
        public void One_large_step_ends_the_run_as_many_small_ones_do()
        {
            DodgeDriver large = Bolts(new DodgeTuning());
            DodgeDriver small = Bolts(new DodgeTuning());

            large.Run.AdvanceTo(120d);
            for (int i = 1; i <= 120 * 60; i++) small.Run.AdvanceTo(i / 60d);

            Assert.IsTrue(large.Run.Over);
            Assert.AreEqual(large.Outcomes.Count, small.Outcomes.Count);
            Assert.AreEqual(large.LastOutcome.Incoming.CrossingTime, small.LastOutcome.Incoming.CrossingTime);
            Assert.AreEqual(large.LastOutcome.BrokeShield, small.LastOutcome.BrokeShield);
        }

        [Test]
        public void A_shield_that_hits_cost_nothing_never_breaks()
        {
            DodgeDriver driver = Bolts(new DodgeTuning { BoltDrain = 0, BarDrain = 0 });

            driver.Play(30, Never);

            Assert.AreEqual(100, driver.Run.ShieldEnergy);
            Assert.IsFalse(driver.Run.Over);
        }

        [Test]
        public void The_run_keeps_its_longest_streak_through_a_hit()
        {
            DodgeDriver driver = Bolts(new DodgeTuning());

            driver.Play(3, Safely);
            driver.Play(1, Never);
            driver.Play(1, Safely);

            Assert.AreEqual(1, driver.Run.Streak);
            Assert.AreEqual(3, driver.Run.LongestStreak);
        }

        [Test]
        public void A_tuning_takes_no_less_than_nothing_and_no_more_than_the_whole_shield_with_a_hit()
        {
            foreach (int drain in new[] { -1, 101 })
            {
                IReadOnlyList<string> bolt = new DodgeTuning { BoltDrain = drain }.Problems();
                IReadOnlyList<string> bar = new DodgeTuning { BarDrain = drain }.Problems();
                Assert.AreEqual(1, bolt.Count);
                Assert.AreEqual(1, bar.Count);
            }

            Assert.AreEqual(0, new DodgeTuning { BoltDrain = 0, BarDrain = 100 }.Problems().Count);
        }
    }
}
