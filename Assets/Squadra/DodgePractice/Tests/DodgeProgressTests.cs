using NUnit.Framework;
using Squadra.DodgePractice;

namespace Squadra.Tests
{
    /// <summary>
    /// Session progression: experience levels at their thresholds, a fresh session, and leaving and re-entering
    /// practice, which starts a fresh run while the session keeps what earlier runs earned.
    /// </summary>
    public class DodgeProgressTests
    {
        static readonly int[] Thresholds = { 100, 250, 450 };

        [TestCase(0, 1, 0, 100)]
        [TestCase(99, 1, 99, 100)]
        [TestCase(100, 2, 0, 150)]
        [TestCase(260, 3, 10, 200)]
        [TestCase(450, 4, 0, 0)]
        [TestCase(5000, 4, 4550, 0)]
        public void Experience_reaches_a_level_at_each_threshold(int xp, int level, int into, int span)
        {
            DodgeLevel reached = DodgeLevel.Of(xp, Thresholds);

            Assert.AreEqual(level, reached.Number);
            Assert.AreEqual(into, reached.XpIntoLevel);
            Assert.AreEqual(span, reached.XpForLevel);
            Assert.AreEqual(span == 0, reached.IsLast);
        }

        [Test]
        public void Progress_toward_the_next_level_runs_from_zero_to_one()
        {
            Assert.AreEqual(0d, DodgeLevel.Of(100, Thresholds).Progress);
            Assert.AreEqual(0.5d, DodgeLevel.Of(175, Thresholds).Progress, 1e-9);
            Assert.AreEqual(1d, DodgeLevel.Of(999, Thresholds).Progress);
        }

        [Test]
        public void A_fresh_session_has_no_experience_no_challenge_credit_and_the_first_level()
        {
            var progress = new DodgeProgress();

            Assert.AreEqual(0, progress.Xp);
            Assert.AreEqual(0, progress.ChallengeCredits);
            Assert.AreEqual(1, progress.LevelWith(new DodgeTuning()).Number);
        }

        [Test]
        public void Dodge_experience_advances_the_level_during_a_run()
        {
            var tuning = new DodgeTuning { LevelThresholds = new[] { 30, 1000 } };
            var driver = new DodgeDriver(tuning, ScriptedLaunches.Bolt(DodgeLane.Front));

            driver.Play(1, incoming => incoming.LastCallOpens);

            Assert.AreEqual(tuning.DodgeXp + tuning.OrbXp, driver.Run.Progress.Xp);
            Assert.AreEqual(2, driver.Run.Level.Number);
        }

        [Test]
        public void Re_entering_practice_starts_a_fresh_run_and_keeps_the_sessions_progress()
        {
            var progress = new DodgeProgress();
            var tuning = new DodgeTuning();
            DodgeLaunch[] script = { ScriptedLaunches.Salvo(DodgeLane.Left, DodgeSpot.Up), ScriptedLaunches.Orb(DodgeLane.Right) };
            var first = new DodgeDriver(tuning, progress, script);
            first.Play(12, incoming => incoming.LastCallOpens);
            Assert.That(first.Run.Orbs, Is.GreaterThan(0));
            Assert.That(first.Run.Streak, Is.GreaterThan(0));
            Assert.That(first.Run.NextSpeed, Is.GreaterThan(tuning.BaseSpeed));
            int xp = progress.Xp;
            int credits = progress.ChallengeCredits;

            for (int entry = 0; entry < 2; entry++)
            {
                var again = new DodgeDriver(tuning, progress, script);

                Assert.AreEqual(0, again.Run.Orbs);
                Assert.AreEqual(0, again.Run.Streak);
                Assert.AreEqual(tuning.BaseSpeed, again.Run.NextSpeed);
                Assert.AreEqual(tuning.StartGap, again.Run.NextLaunch);
                Assert.IsTrue(again.Run.Pose.IsNeutral);
                CollectionAssert.IsEmpty(again.Run.InFlight);
                Assert.AreEqual(xp, again.Run.Progress.Xp);
                Assert.AreEqual(credits, again.Run.Progress.ChallengeCredits);
            }
        }

        [Test]
        public void An_Orb_earned_just_before_leaving_is_already_recorded()
        {
            var progress = new DodgeProgress();
            var driver = new DodgeDriver(new DodgeTuning(), progress, ScriptedLaunches.Orb(DodgeLane.Below));

            DodgeOutcome outcome = driver.Finish(driver.Next());

            // Whatever is still showing it, leaving now keeps it: the session has it already.
            Assert.IsTrue(outcome.EarnedOrb);
            Assert.AreEqual(1, progress.ChallengeCredits);
            Assert.AreEqual(driver.Tuning.OrbXp, progress.Xp);
        }
    }
}
