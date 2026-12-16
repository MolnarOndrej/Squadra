using System.Collections.Generic;
using NUnit.Framework;
using Squadra.DodgePractice;

namespace Squadra.Tests
{
    /// <summary>
    /// What a streak reaches: its milestones, called out as the streak reaches or steps over each multiple of the
    /// tuning's step and again after a hit, and the session's best streak, kept across runs and beaten once per run.
    /// </summary>
    public class DodgeStreakTests
    {
        // Pressed this long before a threat's last call opens: a safe dodge that adds one to the streak.
        const double Early = 0.1d;

        static double Safely(Incoming incoming) => incoming.LastCallOpens - Early;

        static double InTheLastCall(Incoming incoming) => incoming.LastCallOpens;

        static double Never(Incoming incoming) => double.NaN;

        static DodgeDriver Bolts(DodgeTuning tuning, DodgeProgress progress = null)
        {
            DodgeLaunch bolt = ScriptedLaunches.Bolt(DodgeLane.Front);
            return progress != null ? new DodgeDriver(tuning, progress, bolt) : new DodgeDriver(tuning, bolt);
        }

        static List<int> Milestones(DodgeDriver driver)
        {
            var milestones = new List<int>();
            foreach (DodgeOutcome outcome in driver.Outcomes) milestones.Add(outcome.Milestone);
            return milestones;
        }

        static List<bool> NewBests(DodgeDriver driver)
        {
            var bests = new List<bool>();
            foreach (DodgeOutcome outcome in driver.Outcomes) bests.Add(outcome.NewBest);
            return bests;
        }

        [Test]
        public void A_milestone_is_reached_as_the_streak_reaches_each_multiple_of_the_step()
        {
            DodgeDriver driver = Bolts(new DodgeTuning { StreakMilestone = 3 });

            driver.Play(7, Safely);

            CollectionAssert.AreEqual(new[] { 0, 0, 3, 0, 0, 6, 0 }, Milestones(driver));
        }

        [Test]
        public void A_last_call_dodge_that_steps_over_a_milestone_still_reaches_it()
        {
            DodgeDriver driver = Bolts(new DodgeTuning { StreakMilestone = 3 });

            driver.Play(3, InTheLastCall);

            CollectionAssert.AreEqual(new[] { 2, 4, 6 }, new[] { driver.Outcomes[0].Streak, driver.Outcomes[1].Streak, driver.Outcomes[2].Streak });
            CollectionAssert.AreEqual(new[] { 0, 3, 6 }, Milestones(driver));
        }

        [Test]
        public void No_milestone_is_reached_without_a_step()
        {
            DodgeDriver driver = Bolts(new DodgeTuning { StreakMilestone = 0 });

            driver.Play(6, InTheLastCall);

            CollectionAssert.AreEqual(new[] { 0, 0, 0, 0, 0, 0 }, Milestones(driver));
        }

        [Test]
        public void A_hit_reaches_no_milestone_and_the_streak_reaches_them_again_after_it()
        {
            DodgeDriver driver = Bolts(new DodgeTuning { StreakMilestone = 2 });

            driver.Play(2, Safely);
            driver.Play(1, Never);
            driver.Play(2, Safely);

            Assert.AreEqual(DodgeResult.Hit, driver.Outcomes[2].Result);
            CollectionAssert.AreEqual(new[] { 0, 2, 0, 0, 2 }, Milestones(driver));
        }

        [Test]
        public void A_caught_Orb_leaves_the_streak_and_reaches_no_milestone()
        {
            var tuning = new DodgeTuning { StreakMilestone = 1 };
            var driver = new DodgeDriver(tuning, ScriptedLaunches.Orb(DodgeLane.Front));

            driver.Play(2, Never);

            Assert.AreEqual(DodgeResult.Caught, driver.LastOutcome.Result);
            CollectionAssert.AreEqual(new[] { 0, 0 }, Milestones(driver));
            Assert.AreEqual(0, driver.Run.Progress.BestStreak);
        }

        [Test]
        public void The_session_keeps_its_best_streak_across_runs_and_a_hit_never_lowers_it()
        {
            var tuning = new DodgeTuning();
            var progress = new DodgeProgress(tuning.XpPerLevel);
            Assert.AreEqual(0, progress.BestStreak);

            DodgeDriver first = Bolts(tuning, progress);
            first.Play(4, Safely);
            first.Play(1, Never);
            first.Play(2, Safely);
            Assert.AreEqual(4, progress.BestStreak);

            DodgeDriver second = Bolts(tuning, progress);
            Assert.AreEqual(4, second.Run.Progress.BestStreak);
            second.Play(3, InTheLastCall);
            Assert.AreEqual(6, progress.BestStreak);
        }

        [Test]
        public void A_run_beats_the_sessions_best_once_and_the_first_streaks_have_none_to_beat()
        {
            var tuning = new DodgeTuning();
            var progress = new DodgeProgress(tuning.XpPerLevel);

            DodgeDriver first = Bolts(tuning, progress);
            first.Play(3, Safely);
            CollectionAssert.AreEqual(new[] { false, false, false }, NewBests(first));

            DodgeDriver second = Bolts(tuning, progress);
            second.Play(5, Safely);
            second.Play(1, Never);
            second.Play(5, Safely);

            // Past the best of 3 on the fourth dodge, and not again, though the streak passes it again after the hit.
            CollectionAssert.AreEqual(new[] { false, false, false, true, false, false, false, false, false, false, false },
                NewBests(second));
            Assert.AreEqual(5, progress.BestStreak);
        }
    }
}
