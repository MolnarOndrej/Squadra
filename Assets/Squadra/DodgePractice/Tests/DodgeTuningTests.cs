using System.Collections.Generic;
using NUnit.Framework;
using Squadra.DodgePractice;

namespace Squadra.Tests
{
    /// <summary>
    /// The tuning's check: with the starting values every escape pressed in a last call reaches its spot in time at
    /// every pace, and a tuning that does not is reported; and how the random launches are drawn.
    /// </summary>
    public class DodgeTuningTests
    {
        [Test]
        public void The_starting_tuning_has_no_problems()
        {
            CollectionAssert.IsEmpty(new DodgeTuning().Problems());
        }

        [Test]
        public void A_last_call_longer_than_the_pulse_holds_is_reported()
        {
            // A press as the last call opens would be over before the threat arrives.
            Assert.IsNotEmpty(new DodgeTuning { LastCallSeconds = 0.5d }.Problems());
        }

        [Test]
        public void A_pulse_that_comes_back_before_the_last_call_could_be_answered_is_reported()
        {
            // No hold and a quick return: a press as the last call opens, 0.18 s before the threat arrives, has the
            // Dart back in the middle too soon.
            Assert.IsNotEmpty(new DodgeTuning { HoldSeconds = 0d, ReturnSeconds = 0.01d, LastCallSeconds = 0.15d }.Problems());
        }

        [Test]
        public void The_last_call_shrinks_in_proportion_to_the_speed()
        {
            // 0.12 s at the base pace and 0.06 s at the cap with the starting values, ending about 0.031 s before
            // the threat arrives: as the fast start of the rise has taken the Dart halfway.
            var tuning = new DodgeTuning();
            Incoming incoming = new DodgeDriver(tuning, ScriptedLaunches.Bolt(DodgeLane.Front)).Next();
            Assert.AreEqual(tuning.LastCallSecondsAt(incoming.Speed), incoming.LastCallCloses - incoming.LastCallOpens, 1e-9);

            Assert.AreEqual(0.12d, tuning.LastCallSecondsAt(tuning.BaseSpeed), 1e-9);
            Assert.AreEqual(0.06d, tuning.LastCallSecondsAt(tuning.MaxSpeed), 1e-9);
            Assert.AreEqual(0.15d * (1d - System.Math.Pow(0.5d, 1d / 3d)), tuning.LatestEscapeLead, 1e-9);
            Assert.AreEqual(tuning.ReachAmount, tuning.PulseAmount(tuning.LatestEscapeLead), 1e-9);
        }

        [TestCase(nameof(DodgeTuning.MaxSpeed))]
        [TestCase(nameof(DodgeTuning.MinGap))]
        [TestCase(nameof(DodgeTuning.LastCallSeconds))]
        [TestCase(nameof(DodgeTuning.OrbChance))]
        [TestCase(nameof(DodgeTuning.SalvoChance))]
        [TestCase(nameof(DodgeTuning.CatchTolerance))]
        [TestCase(nameof(DodgeTuning.BarChance))]
        [TestCase(nameof(DodgeTuning.XpPerLevel))]
        [TestCase(nameof(DodgeTuning.PressBufferSeconds))]
        [TestCase(nameof(DodgeTuning.HelpUntilStreak))]
        [TestCase(nameof(DodgeTuning.StreakMilestone))]
        [TestCase(nameof(DodgeTuning.CalmLaunches))]
        [TestCase(nameof(DodgeTuning.RushLaunches))]
        [TestCase(nameof(DodgeTuning.CalmGapExtra))]
        [TestCase(nameof(DodgeTuning.RushGapCut))]
        [TestCase(nameof(DodgeTuning.RushSpeedUp))]
        [TestCase(nameof(DodgeTuning.RushXp))]
        [TestCase(nameof(DodgeTuning.RushFromLevel))]
        [TestCase(nameof(DodgeTuning.CrossfireChance))]
        [TestCase(nameof(DodgeTuning.CrossfireFromStreak))]
        [TestCase(nameof(DodgeTuning.DroneLevels))]
        [TestCase(nameof(DodgeTuning.DroneStreaks))]
        [TestCase(nameof(DodgeTuning.DroneVolleys))]
        [TestCase(nameof(DodgeTuning.DroneMoveSeconds))]
        [TestCase(nameof(DodgeTuning.GroundedSeconds))]
        public void Values_out_of_range_are_reported(string value)
        {
            var tuning = new DodgeTuning();
            switch (value)
            {
                case nameof(DodgeTuning.MaxSpeed): tuning.MaxSpeed = tuning.BaseSpeed - 1d; break;
                case nameof(DodgeTuning.MinGap): tuning.MinGap = tuning.StartGap + 1d; break;
                case nameof(DodgeTuning.LastCallSeconds): tuning.LastCallSeconds = 0d; break;
                case nameof(DodgeTuning.OrbChance): tuning.OrbChance = 1.5d; break;
                case nameof(DodgeTuning.SalvoChance): tuning.SalvoChance = -0.1d; break;
                case nameof(DodgeTuning.CatchTolerance): tuning.CatchTolerance = tuning.ReachAmount; break;
                case nameof(DodgeTuning.BarChance): tuning.BarChance = 1.1d; break;
                case nameof(DodgeTuning.PressBufferSeconds): tuning.PressBufferSeconds = -0.1d; break;
                case nameof(DodgeTuning.HelpUntilStreak): tuning.HelpUntilStreak = -1; break;
                case nameof(DodgeTuning.StreakMilestone): tuning.StreakMilestone = -1; break;
                case nameof(DodgeTuning.CalmLaunches): tuning.CalmLaunches = 0; break;
                case nameof(DodgeTuning.RushLaunches): tuning.RushLaunches = -1; break;
                case nameof(DodgeTuning.CalmGapExtra): tuning.CalmGapExtra = -0.1d; break;
                case nameof(DodgeTuning.RushGapCut): tuning.RushGapCut = -0.1d; break;
                case nameof(DodgeTuning.RushSpeedUp): tuning.RushSpeedUp = -1d; break;
                case nameof(DodgeTuning.RushXp): tuning.RushXp = -1; break;
                case nameof(DodgeTuning.RushFromLevel): tuning.RushFromLevel = 0; break;
                case nameof(DodgeTuning.CrossfireChance): tuning.CrossfireChance = 1.2d; break;
                case nameof(DodgeTuning.CrossfireFromStreak): tuning.CrossfireFromStreak = -1; break;
                case nameof(DodgeTuning.DroneLevels): tuning.DroneLevels = new[] { 2, 3 }; break;
                case nameof(DodgeTuning.DroneStreaks): tuning.DroneStreaks = new[] { -1 }; break;
                case nameof(DodgeTuning.DroneVolleys): tuning.DroneVolleys = 0; break;
                case nameof(DodgeTuning.DroneMoveSeconds): tuning.DroneMoveSeconds = -1d; break;
                case nameof(DodgeTuning.GroundedSeconds): tuning.GroundedSeconds = -1d; break;
                default: tuning.XpPerLevel = new[] { 100, 0 }; break;
            }

            Assert.IsNotEmpty(tuning.Problems());
        }

        [Test]
        public void The_pulse_rises_holds_and_returns_in_its_own_time()
        {
            var tuning = new DodgeTuning();

            Assert.AreEqual(0d, tuning.PulseAmount(0d));
            Assert.AreEqual(1d, tuning.PulseAmount(tuning.RiseSeconds));
            Assert.AreEqual(1d, tuning.PulseAmount(tuning.RiseSeconds + tuning.HoldSeconds));
            Assert.AreEqual(0d, tuning.PulseAmount(tuning.PulseSeconds));
            Assert.AreEqual(0d, tuning.PulseAmount(tuning.PulseSeconds + 1d));
        }

        [Test]
        public void The_pulse_leaves_at_once_and_eases_into_its_spot()
        {
            var tuning = new DodgeTuning();
            double tenth = tuning.RiseSeconds * 0.1d;

            Assert.That(tuning.PulseAmount(tenth), Is.GreaterThan(0.25d), "a quarter of the way after a tenth of the rise");
            double early = tuning.PulseAmount(tenth) - tuning.PulseAmount(0d);
            double late = tuning.PulseAmount(tuning.RiseSeconds) - tuning.PulseAmount(tuning.RiseSeconds - tenth);
            Assert.That(early, Is.GreaterThan(late * 10d), "fastest at the start, slowest into the spot");
        }

        [Test]
        public void A_pulse_is_free_to_be_cut_short_once_it_is_back_below_the_reach_amount()
        {
            var tuning = new DodgeTuning();

            Assert.That(tuning.FreeAfterSeconds, Is.GreaterThan(tuning.RiseSeconds + tuning.HoldSeconds));
            Assert.That(tuning.FreeAfterSeconds, Is.LessThan(tuning.PulseSeconds));
            Assert.AreEqual(tuning.ReachAmount, tuning.PulseAmount(tuning.FreeAfterSeconds), 1e-9);
            Assert.That(tuning.PulseAmount(tuning.FreeAfterSeconds - 0.01d), Is.GreaterThan(tuning.ReachAmount));
        }

        [Test]
        public void Random_launches_use_every_lane_send_each_kind_by_its_chance_and_leave_allowed_gaps()
        {
            var tuning = new DodgeTuning { OrbChance = 0.25d, SalvoChance = 0.4d, BarChance = 0.6d };
            var launches = new RandomLaunches(7);
            int orbs = 0;
            int salvos = 0;
            int bars = 0;
            int frontBolts = 0;
            var lanes = new int[4];
            var gaps = new HashSet<string>();

            for (int i = 0; i < 8000; i++)
            {
                DodgeVolley volley = launches.Next(tuning, 0, false, DodgeControls.Lanes);
                Assert.IsFalse(volley.IsCrossfire, "no crossfire before its streak");
                DodgeLaunch launch = volley.First;
                lanes[(int)launch.Lane]++;
                switch (launch.Kind)
                {
                    case IncomingKind.Orb:
                        orbs++;
                        break;
                    case IncomingKind.Salvo:
                        salvos++;
                        break;
                    case IncomingKind.Bar:
                        bars++;
                        Assert.AreEqual(DodgeLane.Front, launch.Lane, "only ahead sends a bar");
                        break;
                    default:
                        if (launch.Lane == DodgeLane.Front) frontBolts++;
                        break;
                }

                if (launch.Kind != IncomingKind.Salvo)
                {
                    Assert.AreEqual(DodgeSpot.Center, launch.Gap);
                    continue;
                }

                CollectionAssert.Contains(DodgeControls.GapsFor(launch.Lane), launch.Gap);
                gaps.Add(launch.Lane + " " + launch.Gap);
            }

            Assert.That(orbs, Is.InRange(1800, 2200), "0.25 of all");
            Assert.That(salvos, Is.InRange(2200, 2600), "0.4 of the 0.75 that are threats");
            // A quarter of the threats that are neither come from ahead: 0.6 of those are bars.
            Assert.That(bars, Is.InRange(400, 620));
            Assert.That(frontBolts, Is.InRange(250, 430));
            foreach (int count in lanes)
                Assert.That(count, Is.GreaterThan(1700), "every lane is used");
            Assert.AreEqual(2 + 2 + 2 + 2, gaps.Count, "every gap each lane allows comes up");
        }
    }
}
