using NUnit.Framework;
using Squadra.DodgePractice;

namespace Squadra.Tests
{
    /// <summary>
    /// Session progression: a level going up once the experience it takes is earned, a fresh session, and leaving
    /// and re-entering practice, which starts a fresh run while the session keeps what earlier runs earned.
    /// </summary>
    public class DodgeProgressTests
    {
        [TestCase(0, 1, 0, 100)]
        [TestCase(2, 1, 80, 100)]
        [TestCase(3, 2, 20, 150)]
        [TestCase(6, 2, 140, 150)]
        [TestCase(7, 3, 30, 0)]
        [TestCase(10, 3, 150, 0)]
        public void A_level_goes_up_once_its_experience_is_reached_and_carries_the_rest(int orbs, int level, int current,
            int needed)
        {
            DodgeDriver driver = CatchOrbs(orbs, 40, 100, 150);

            DodgeLevel reached = driver.Run.Level;
            Assert.AreEqual(level, reached.Number);
            Assert.AreEqual(current, reached.CurrentXp);
            Assert.AreEqual(needed, reached.XpNeededToNextLevel);
            Assert.AreEqual(needed == 0, reached.IsLast);
            Assert.AreEqual(orbs * 40, driver.XpEarned);
        }

        [Test]
        public void One_award_can_go_up_several_levels()
        {
            DodgeLevel reached = CatchOrbs(1, 300, 100, 150, 200).Run.Level;

            Assert.AreEqual(3, reached.Number);
            Assert.AreEqual(50, reached.CurrentXp);
            Assert.AreEqual(200, reached.XpNeededToNextLevel);
        }

        [Test]
        public void Progress_toward_the_next_level_runs_from_zero_to_one()
        {
            Assert.AreEqual(0.75d, CatchOrbs(1, 75, 100, 150).Run.Level.Progress, 1e-9);
            Assert.AreEqual(50d / 150d, CatchOrbs(2, 75, 100, 150).Run.Level.Progress, 1e-9);
            Assert.AreEqual(1d, CatchOrbs(4, 75, 100, 150).Run.Level.Progress);
        }

        [Test]
        public void A_fresh_session_has_no_experience_no_challenge_credit_and_the_first_level()
        {
            var progress = new DodgeProgress(new DodgeTuning().XpPerLevel);

            Assert.AreEqual(0, progress.ChallengeCredits);
            Assert.AreEqual(1, progress.Level);
            Assert.AreEqual(0, progress.CurrentXp);
            Assert.AreEqual(1, progress.CurrentLevel.Number);
        }

        [Test]
        public void Dodge_experience_advances_the_level_during_a_run()
        {
            var tuning = new DodgeTuning { XpPerLevel = new[] { 30, 970 } };
            var driver = new DodgeDriver(tuning, ScriptedLaunches.Bolt(DodgeLane.Front));

            driver.Play(1, incoming => incoming.LastCallOpens);

            Assert.AreEqual(tuning.DodgeXp + tuning.OrbXp, driver.XpEarned);
            Assert.AreEqual(2, driver.Run.Level.Number);
        }

        [Test]
        public void Re_entering_practice_starts_a_fresh_run_and_keeps_the_sessions_progress()
        {
            var tuning = new DodgeTuning();
            var progress = new DodgeProgress(tuning.XpPerLevel);
            DodgeLaunch[] script = { ScriptedLaunches.Salvo(DodgeLane.Left, DodgeSpot.Up), ScriptedLaunches.Orb(DodgeLane.Right) };
            var first = new DodgeDriver(tuning, progress, script);
            first.Play(12, incoming => incoming.LastCallOpens);
            Assert.That(first.Run.Orbs, Is.GreaterThan(0));
            Assert.That(first.Run.Xp, Is.GreaterThan(0));
            Assert.That(first.Run.Streak, Is.GreaterThan(0));
            Assert.That(first.Run.NextSpeed, Is.GreaterThan(tuning.BaseSpeed));
            int level = progress.Level;
            int currentXp = progress.CurrentXp;
            int credits = progress.ChallengeCredits;

            for (int entry = 0; entry < 2; entry++)
            {
                var again = new DodgeDriver(tuning, progress, script);

                Assert.AreEqual(0, again.Run.Orbs);
                Assert.AreEqual(0, again.Run.Xp);
                Assert.AreEqual(0, again.Run.Streak);
                Assert.AreEqual(tuning.BaseSpeed, again.Run.NextSpeed);
                Assert.AreEqual(tuning.StartGap, again.Run.NextLaunch);
                Assert.IsTrue(again.Run.Pose.IsNeutral);
                CollectionAssert.IsEmpty(again.Run.InFlight);
                Assert.AreEqual(level, again.Run.Progress.Level);
                Assert.AreEqual(currentXp, again.Run.Progress.CurrentXp);
                Assert.AreEqual(credits, again.Run.Progress.ChallengeCredits);
            }
        }

        [Test]
        public void The_levels_stay_as_they_were_when_the_progress_was_made()
        {
            int[] perLevel = { 100, 150 };
            var tuning = new DodgeTuning { OrbXp = 40, XpPerLevel = perLevel };
            var progress = new DodgeProgress(tuning.XpPerLevel);
            perLevel[0] = 1000;
            tuning.XpPerLevel = new[] { 1000 };
            var driver = new DodgeDriver(tuning, progress, ScriptedLaunches.Orb(DodgeLane.Front));

            driver.Play(3, _ => double.NaN);

            Assert.AreEqual(2, progress.Level);
            Assert.AreEqual(20, progress.CurrentXp);
            Assert.AreEqual(150, progress.XpNeededToNextLevel);
        }

        [Test]
        public void An_Orb_earned_just_before_leaving_is_already_recorded()
        {
            var tuning = new DodgeTuning();
            var progress = new DodgeProgress(tuning.XpPerLevel);
            var driver = new DodgeDriver(tuning, progress, ScriptedLaunches.Orb(DodgeLane.Below));

            DodgeOutcome outcome = driver.Finish(driver.Next());

            // Whatever is still showing it, leaving now keeps it: the session has it already.
            Assert.IsTrue(outcome.EarnedOrb);
            Assert.AreEqual(1, progress.ChallengeCredits);
            Assert.AreEqual(driver.Tuning.OrbXp, driver.XpEarned);
        }

        // A run that catches <orbs> Orbs, each worth <orbXp>, with <perLevel> the experience each level takes.
        static DodgeDriver CatchOrbs(int orbs, int orbXp, params int[] perLevel)
        {
            var tuning = new DodgeTuning { OrbXp = orbXp, XpPerLevel = perLevel };
            var driver = new DodgeDriver(tuning, ScriptedLaunches.Orb(DodgeLane.Front));
            driver.Play(orbs, _ => double.NaN);
            Assert.AreEqual(orbs, driver.Run.Progress.ChallengeCredits, "every Orb was caught");
            return driver;
        }
    }
}
