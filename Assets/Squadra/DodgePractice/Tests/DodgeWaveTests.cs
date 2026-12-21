using System;
using System.Collections.Generic;
using NUnit.Framework;
using Squadra.DodgePractice;

namespace Squadra.Tests
{
    /// <summary>
    /// The waves: calm stretches and rushes alternating with their gaps and speeds, a rush sending no Orbs, a hit
    /// ending a rush, and a rush cleared for its experience once, on its last threat, only when none of its threats
    /// hit; and the waves held back until the Dodge level for rushes is reached.
    /// </summary>
    public class DodgeWaveTests
    {
        // The waves from the first launch: the level for rushes is the first.
        static DodgeTuning Waves() => new DodgeTuning { RushFromLevel = 1 };

        static readonly DodgeLaunch[] Threats =
        {
            ScriptedLaunches.Bolt(DodgeLane.Left), ScriptedLaunches.Salvo(DodgeLane.Front, DodgeSpot.Right),
            ScriptedLaunches.Bolt(DodgeLane.Below), ScriptedLaunches.Bar(), ScriptedLaunches.Bolt(DodgeLane.Right),
            ScriptedLaunches.Salvo(DodgeLane.Left, DodgeSpot.Down), ScriptedLaunches.Bolt(DodgeLane.Front),
        };

        // Pressed this long before a threat's last call opens: a safe dodge that adds one to the streak.
        static double Safely(Incoming incoming) => incoming.LastCallOpens - 0.1d;

        static double Never(Incoming incoming) => double.NaN;

        // The streak as each launch goes out, by launch id.
        static Dictionary<int, int> StreakAtLaunch(DodgeDriver driver)
        {
            var streaks = new Dictionary<int, int>();
            driver.Run.Launched += incoming => streaks[incoming.Id] = driver.Run.Streak;
            return streaks;
        }

        [Test]
        public void Calm_stretches_and_rushes_alternate_with_their_own_gaps_and_speeds()
        {
            var driver = new DodgeDriver(Waves(), Threats);
            DodgeTuning tuning = driver.Tuning;
            Dictionary<int, int> streakAt = StreakAtLaunch(driver);

            driver.Play(44, Safely);

            // Six calm, five in a rush, over and over.
            List<Incoming> launches = driver.Launches;
            for (int i = 0; i < launches.Count; i++)
            {
                int wave = i / (tuning.CalmLaunches + tuning.RushLaunches);
                bool rush = i % (tuning.CalmLaunches + tuning.RushLaunches) >= tuning.CalmLaunches;
                Assert.AreEqual(rush ? wave + 1 : 0, launches[i].Rush, "launch " + launches[i].Id);
                Assert.AreEqual(rush && i % (tuning.CalmLaunches + tuning.RushLaunches) == tuning.CalmLaunches + tuning.RushLaunches - 1,
                    launches[i].EndsRush, "launch " + launches[i].Id);
            }

            for (int i = 0; i < launches.Count; i++)
            {
                Incoming incoming = launches[i];
                int streak = streakAt[incoming.Id];
                double speed = incoming.Rush > 0 ? tuning.RushSpeedAt(streak) : tuning.SpeedAt(streak);
                Assert.AreEqual(speed, incoming.Speed, 1e-9, "launch " + incoming.Id);
                if (i == 0) continue;

                // Planned after the one before, by the stretch it opened; held back only so it never crowds it.
                Incoming before = launches[i - 1];
                int then = streakAt[before.Id];
                double planned = incoming.Rush > 0 ? tuning.RushGapAt(then) : tuning.CalmGapAt(then);
                double free = before.CrossingTime + tuning.PulseSeconds + tuning.ResponseMargin - tuning.CueLeadSeconds;
                Assert.AreEqual(Math.Max(before.LaunchTime + planned, free), incoming.LaunchTime, 1e-9, "launch " + incoming.Id);
                Assert.That(incoming.LaunchTime - before.LaunchTime, Is.GreaterThanOrEqualTo(tuning.MinGap - 1e-9));
            }

            Assert.AreEqual(tuning.MaxSpeed, launches[launches.Count - 1].Speed, "the cap is reached and holds");
        }

        [Test]
        public void A_rush_is_closer_and_faster_than_a_calm_stretch_at_the_same_streak()
        {
            var tuning = new DodgeTuning();

            Assert.AreEqual(tuning.StartGap + tuning.CalmGapExtra, tuning.CalmGapAt(0), 1e-9);
            Assert.AreEqual(tuning.StartGap - tuning.RushGapCut, tuning.RushGapAt(0), 1e-9);
            Assert.AreEqual(tuning.MinGap, tuning.RushGapAt(10), 1e-9, "never below the shortest gap");
            Assert.AreEqual(tuning.BaseSpeed + tuning.RushSpeedUp, tuning.RushSpeedAt(0), 1e-9);
            Assert.AreEqual(tuning.MaxSpeed, tuning.RushSpeedAt(18), 1e-9, "never above the cap");
        }

        [Test]
        public void The_rush_is_announced_as_the_calm_stretchs_last_launch_goes_out()
        {
            var driver = new DodgeDriver(Waves(), Threats);
            var announced = new List<int>();
            var rushing = new List<bool>();
            driver.Run.RushStarting += () => announced.Add(driver.Launches[driver.Launches.Count - 1].Id);
            driver.Run.Launched += incoming => rushing.Add(driver.Run.Rushing);

            driver.Play(12, Safely);

            CollectionAssert.AreEqual(new[] { 6 }, announced);
            // As each launch goes out: whether the launches to come are a rush's.
            CollectionAssert.AreEqual(new[] { false, false, false, false, false, true, true, true, true, true, false, false },
                rushing.GetRange(0, 12));
        }

        [Test]
        public void Below_the_level_for_rushes_the_pace_is_steady()
        {
            var tuning = new DodgeTuning { RushFromLevel = 2, XpPerLevel = new[] { 100000 } };
            var driver = new DodgeDriver(tuning, Threats);
            Dictionary<int, int> streakAt = StreakAtLaunch(driver);
            bool announced = false;
            driver.Run.RushStarting += () => announced = true;

            driver.Play(30, Safely);

            Assert.IsFalse(announced);
            Assert.IsFalse(driver.Run.Rushing);
            for (int i = 1; i < driver.Launches.Count; i++)
            {
                Incoming incoming = driver.Launches[i];
                Incoming before = driver.Launches[i - 1];
                Assert.AreEqual(0, incoming.Rush);
                double free = before.CrossingTime + tuning.PulseSeconds + tuning.ResponseMargin - tuning.CueLeadSeconds;
                Assert.AreEqual(Math.Max(before.LaunchTime + tuning.GapAt(streakAt[before.Id]), free), incoming.LaunchTime, 1e-9);
            }
        }

        [Test]
        public void Reaching_the_level_for_rushes_partway_through_a_run_starts_a_calm_stretch_then_the_waves()
        {
            var tuning = new DodgeTuning { RushFromLevel = 2, XpPerLevel = new[] { 50, 100000 } };
            var driver = new DodgeDriver(tuning, Threats);
            var levelAt = new Dictionary<int, int>();
            driver.Run.Launched += incoming => levelAt[incoming.Id] = driver.Run.Level.Number;

            driver.Play(30, Safely);

            List<Incoming> launches = driver.Launches;
            int first = launches.FindIndex(incoming => levelAt[incoming.Id] >= 2);
            Assert.That(first, Is.GreaterThan(0), "the level is reached partway through");
            for (int i = 0; i < first + tuning.CalmLaunches; i++)
                Assert.AreEqual(0, launches[i].Rush, "launch " + launches[i].Id);
            for (int i = first + tuning.CalmLaunches; i < first + tuning.CalmLaunches + tuning.RushLaunches; i++)
                Assert.AreEqual(1, launches[i].Rush, "launch " + launches[i].Id);
        }

        [Test]
        public void Without_launches_in_a_rush_the_pace_is_steady()
        {
            var driver = new DodgeDriver(new DodgeTuning { RushFromLevel = 1, RushLaunches = 0 }, Threats);
            DodgeTuning tuning = driver.Tuning;
            Dictionary<int, int> streakAt = StreakAtLaunch(driver);
            bool announced = false;
            driver.Run.RushStarting += () => announced = true;

            driver.Play(30, Safely);

            Assert.IsFalse(announced);
            for (int i = 1; i < driver.Launches.Count; i++)
            {
                Incoming incoming = driver.Launches[i];
                Incoming before = driver.Launches[i - 1];
                Assert.AreEqual(0, incoming.Rush);
                Assert.AreEqual(tuning.SpeedAt(streakAt[incoming.Id]), incoming.Speed, 1e-9);
                double free = before.CrossingTime + tuning.PulseSeconds + tuning.ResponseMargin - tuning.CueLeadSeconds;
                Assert.AreEqual(Math.Max(before.LaunchTime + tuning.GapAt(streakAt[before.Id]), free), incoming.LaunchTime, 1e-9);
            }
        }

        [Test]
        public void The_drills_launches_send_no_Orbs_in_a_rush()
        {
            var tuning = new DodgeTuning { RushFromLevel = 1, OrbChance = 1d };
            var launches = new RandomLaunches(11);

            for (int i = 0; i < 500; i++)
            {
                Assert.AreNotEqual(IncomingKind.Orb, launches.Next(tuning, 30, true, DodgeControls.Lanes).First.Kind);
                Assert.AreEqual(IncomingKind.Orb, launches.Next(tuning, 30, false, DodgeControls.Lanes).First.Kind);
            }
        }

        [Test]
        public void A_hit_ends_a_rush_and_starts_a_fresh_calm_stretch()
        {
            var driver = new DodgeDriver(Waves(), Threats);
            DodgeTuning tuning = driver.Tuning;

            driver.Play(tuning.CalmLaunches + 2, Safely);
            Incoming missed = driver.Next();
            Assert.AreEqual(1, missed.Rush);
            Assert.AreEqual(DodgeResult.Hit, driver.Finish(missed).Result);
            Assert.IsFalse(driver.Run.Rushing, "the hit ended the rush");

            // What was already on its way keeps its rush; what comes after, from the moment of the hit, starts a
            // fresh calm stretch.
            driver.Play(tuning.CalmLaunches + tuning.RushLaunches + 2, Safely);
            int first = driver.Launches.FindIndex(incoming => incoming.LaunchTime >= missed.CrossingTime);

            for (int i = 0; i < tuning.CalmLaunches; i++)
                Assert.AreEqual(0, driver.Launches[first + i].Rush, "calm launch " + i + " after the hit");
            Assert.AreEqual(2, driver.Launches[first + tuning.CalmLaunches].Rush, "then the run's second rush");
            Assert.IsFalse(driver.Outcomes.Exists(outcome => outcome.RushCleared && outcome.Incoming.Rush == 1));
        }

        [Test]
        public void Clearing_a_rush_earns_its_experience_once_on_its_last_threat()
        {
            var driver = new DodgeDriver(Waves(), Threats);
            DodgeTuning tuning = driver.Tuning;

            driver.Play(tuning.CalmLaunches + tuning.RushLaunches + 2, Safely);

            int cleared = 0;
            int xp = 0;
            foreach (DodgeOutcome outcome in driver.Outcomes)
            {
                xp += outcome.Xp;
                if (!outcome.RushCleared) continue;

                cleared++;
                Assert.IsTrue(outcome.Incoming.EndsRush);
                Assert.AreEqual(1, outcome.Incoming.Rush);
                Assert.AreEqual(tuning.DodgeXp + tuning.RushXp, outcome.Xp);
            }

            Assert.AreEqual(1, cleared);
            Assert.AreEqual(xp, driver.XpEarned, "the rush's experience goes to the session");
        }

        [TestCase(0)]
        [TestCase(2)]
        [TestCase(4)]
        public void A_rush_any_of_whose_threats_hit_is_not_cleared(int struck)
        {
            var driver = new DodgeDriver(Waves(), Threats);
            DodgeTuning tuning = driver.Tuning;
            driver.Play(tuning.CalmLaunches, Safely);

            // The rush's threats in turn, one of them let through; the rest dodged.
            for (int i = 0; i < tuning.RushLaunches; i++)
                driver.Play(1, i == struck ? Never : (Func<Incoming, double>)Safely);
            driver.Play(3, Safely);

            Assert.IsFalse(driver.Outcomes.Exists(outcome => outcome.RushCleared));
        }

        [Test]
        public void The_rushes_keep_the_pace_fair_over_a_long_run()
        {
            var driver = new DodgeDriver(Waves(), Threats);
            DodgeTuning tuning = driver.Tuning;

            driver.Play(300, incoming => incoming.LastCallCloses);

            foreach (DodgeOutcome outcome in driver.Outcomes)
                Assert.AreEqual(DodgeResult.LastCallDodged, outcome.Result, "launch " + outcome.Incoming.Id);
            for (int i = 1; i < driver.Launches.Count; i++)
            {
                Incoming before = driver.Launches[i - 1];
                Incoming incoming = driver.Launches[i];
                double free = before.CrossingTime + tuning.ResponseMargin + tuning.PulseSeconds;
                Assert.That(incoming.LastCallOpens, Is.GreaterThanOrEqualTo(free - 1e-9), "launch " + incoming.Id + " crowds the one before");
            }

            Assert.That(driver.Outcomes.FindAll(outcome => outcome.RushCleared).Count, Is.GreaterThan(20));
        }
    }
}
