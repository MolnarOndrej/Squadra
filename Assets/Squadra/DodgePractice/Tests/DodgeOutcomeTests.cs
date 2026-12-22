using System.Collections.Generic;
using NUnit.Framework;
using Squadra.DodgePractice;

namespace Squadra.Tests
{
    /// <summary>
    /// What each threat and incoming Orb earns: which spots bolts, bars and salvos cover from each lane and so which
    /// moves escape them, safe dodges before and within the last call and its edges, moves too late, hits, Orbs
    /// caught on their line and missed off it from each lane, and that each launch has exactly one outcome and each Orb
    /// one bonus.
    /// </summary>
    public class DodgeOutcomeTests
    {
        const double Moment = 0.005;

        static DodgeDriver Driver(params DodgeLaunch[] script)
        {
            return new DodgeDriver(new DodgeTuning(), script);
        }

        static DodgeDriver Driver(DodgeTuning tuning, params DodgeLaunch[] script)
        {
            return new DodgeDriver(tuning, script);
        }

        static double Mid(Incoming incoming)
        {
            return (incoming.LastCallOpens + incoming.LastCallCloses) * 0.5;
        }

        // The result of tapping a move (or none) in the middle of the last call of a single launch.
        static DodgeResult Tried(DodgeLaunch launch, DodgeManoeuvre manoeuvre)
        {
            DodgeDriver driver = Driver(launch);
            Incoming incoming = driver.Next();
            if (manoeuvre != DodgeManoeuvre.None) driver.Tap(DodgeDriver.KeyFor(manoeuvre), Mid(incoming));
            return driver.Finish(incoming).Result;
        }

        // ------------------------------------------------------------ launches

        [Test]
        public void The_first_launch_comes_after_the_starting_gap_at_base_speed()
        {
            DodgeDriver driver = Driver(ScriptedLaunches.Bolt(DodgeLane.Left));

            Incoming first = driver.Next();

            Assert.AreEqual(driver.Tuning.StartGap, first.LaunchTime, 1e-9);
            Assert.AreEqual(driver.Tuning.BaseSpeed, first.Speed);
            Assert.AreEqual(driver.Tuning.CueLeadSeconds, first.LastCallOpens - first.LaunchTime, 1e-9,
                "a threat appears its cue lead before its last call opens");
        }

        [Test]
        public void Only_a_salvo_keeps_a_gap()
        {
            Assert.AreEqual(DodgeSpot.Up, new DodgeLaunch(DodgeLane.Left, IncomingKind.Salvo, DodgeSpot.Up).Gap);
            Assert.AreEqual(DodgeSpot.Center, new DodgeLaunch(DodgeLane.Left, IncomingKind.Bolt, DodgeSpot.Up).Gap);
            Assert.AreEqual(DodgeSpot.Center, new DodgeLaunch(DodgeLane.Left, IncomingKind.Orb, DodgeSpot.Up).Gap);
            Assert.AreEqual(DodgeSpot.Center, new DodgeLaunch(DodgeLane.Front, IncomingKind.Bar, DodgeSpot.Left).Gap);
        }

        [TestCase(DodgeLane.Front, IncomingKind.Salvo, DodgeSpot.Up)]
        [TestCase(DodgeLane.Left, IncomingKind.Salvo, DodgeSpot.Left)]
        [TestCase(DodgeLane.Below, IncomingKind.Salvo, DodgeSpot.Center)]
        [TestCase(DodgeLane.Below, IncomingKind.Bar, DodgeSpot.Center)]
        [TestCase(DodgeLane.Left, IncomingKind.Bar, DodgeSpot.Center)]
        public void A_launch_its_lane_does_not_allow_is_refused(DodgeLane lane, IncomingKind kind, DodgeSpot gap)
        {
            Assert.Throws<System.ArgumentException>(() => new DodgeLaunch(lane, kind, gap));
        }

        // ------------------------------------------------------------ what covers what

        [TestCase(DodgeLane.Left, DodgeManoeuvre.Lift, DodgeManoeuvre.Lower)]
        [TestCase(DodgeLane.Right, DodgeManoeuvre.Lift, DodgeManoeuvre.Lower)]
        [TestCase(DodgeLane.Below, DodgeManoeuvre.RollLeft, DodgeManoeuvre.RollRight)]
        public void A_bolt_from_the_side_or_below_is_escaped_across_its_path_and_hits_along_it(
            DodgeLane lane, DodgeManoeuvre first, DodgeManoeuvre second)
        {
            foreach (DodgeManoeuvre manoeuvre in DodgeControls.Moves)
            {
                DodgeResult expected = manoeuvre == first || manoeuvre == second ? DodgeResult.LastCallDodged : DodgeResult.Hit;
                Assert.AreEqual(expected, Tried(ScriptedLaunches.Bolt(lane), manoeuvre), manoeuvre.ToString());
            }
        }

        [Test]
        public void A_bolt_from_ahead_is_escaped_by_any_move()
        {
            foreach (DodgeManoeuvre manoeuvre in DodgeControls.Moves)
                Assert.AreEqual(DodgeResult.LastCallDodged, Tried(ScriptedLaunches.Bolt(DodgeLane.Front), manoeuvre),
                    manoeuvre.ToString());
        }

        [Test]
        public void A_bar_from_ahead_is_escaped_only_by_a_roll()
        {
            foreach (DodgeManoeuvre manoeuvre in DodgeControls.Moves)
            {
                bool roll = manoeuvre == DodgeManoeuvre.RollLeft || manoeuvre == DodgeManoeuvre.RollRight;
                Assert.AreEqual(roll ? DodgeResult.LastCallDodged : DodgeResult.Hit, Tried(ScriptedLaunches.Bar(), manoeuvre),
                    manoeuvre.ToString());
            }
        }

        [Test]
        public void A_salvo_is_escaped_only_by_the_move_into_its_gap([Values] DodgeLane lane)
        {
            foreach (DodgeSpot gap in DodgeControls.GapsFor(lane))
                foreach (DodgeManoeuvre manoeuvre in DodgeControls.Moves)
                {
                    DodgeResult expected = DodgeControls.SpotOf(manoeuvre) == gap ? DodgeResult.LastCallDodged : DodgeResult.Hit;
                    Assert.AreEqual(expected, Tried(ScriptedLaunches.Salvo(lane, gap), manoeuvre), gap + " " + manoeuvre);
                }
        }

        [Test]
        public void A_salvo_leaves_open_only_what_its_lane_allows()
        {
            // From the side along the rows, from below up the columns; from ahead to either side, where a move
            // reads as getting out of the way from the chase camera.
            CollectionAssert.AreEquivalent(new[] { DodgeSpot.Up, DodgeSpot.Down }, DodgeControls.GapsFor(DodgeLane.Left));
            CollectionAssert.AreEquivalent(new[] { DodgeSpot.Up, DodgeSpot.Down }, DodgeControls.GapsFor(DodgeLane.Right));
            CollectionAssert.AreEquivalent(new[] { DodgeSpot.Left, DodgeSpot.Right }, DodgeControls.GapsFor(DodgeLane.Below));
            CollectionAssert.AreEquivalent(new[] { DodgeSpot.Left, DodgeSpot.Right }, DodgeControls.GapsFor(DodgeLane.Front));
        }

        [Test]
        public void Every_threat_covers_the_middle_and_leaves_a_way_out([Values] DodgeLane lane)
        {
            var launches = new List<DodgeLaunch> { ScriptedLaunches.Bolt(lane) };
            if (lane == DodgeLane.Front) launches.Add(ScriptedLaunches.Bar());
            foreach (DodgeSpot gap in DodgeControls.GapsFor(lane))
                launches.Add(ScriptedLaunches.Salvo(lane, gap));

            foreach (DodgeLaunch launch in launches)
            {
                Assert.IsTrue(DodgeControls.Covers(lane, launch.Kind, launch.Gap, DodgeSpot.Center), launch.Kind + " " + launch.Gap);
                int ways = 0;
                foreach (DodgeManoeuvre manoeuvre in DodgeControls.Moves)
                    if (!DodgeControls.Covers(lane, launch.Kind, launch.Gap, DodgeControls.SpotOf(manoeuvre)))
                        ways++;
                Assert.That(ways, Is.GreaterThanOrEqualTo(1), launch.Kind + " " + launch.Gap);
                if (launch.Kind == IncomingKind.Salvo) Assert.AreEqual(1, ways, "a salvo leaves one way out");
            }
        }

        [Test]
        public void An_Orb_covers_no_spot([Values] DodgeSpot spot)
        {
            Assert.IsFalse(DodgeControls.Covers(DodgeLane.Front, IncomingKind.Orb, DodgeSpot.Center, spot));
        }

        // ------------------------------------------------------------ hits and safe dodges

        [Test]
        public void A_threat_left_alone_hits_the_Dart_and_earns_nothing([Values] DodgeLane lane, [Values] bool salvo)
        {
            DodgeLaunch launch = salvo ? ScriptedLaunches.Salvo(lane, DodgeControls.GapsFor(lane)[0]) : ScriptedLaunches.Bolt(lane);
            DodgeDriver driver = Driver(launch);

            DodgeOutcome outcome = driver.Finish(driver.Next());

            Assert.AreEqual(DodgeResult.Hit, outcome.Result);
            Assert.AreEqual(0, outcome.Xp);
            Assert.IsFalse(outcome.EarnedOrb);
            Assert.AreEqual(0, driver.XpEarned);
            Assert.AreEqual(0, driver.Run.Orbs);
            Assert.AreEqual(0, driver.Run.Streak);
        }

        [Test]
        public void An_escape_in_the_last_call_earns_an_Orb_and_two_more_in_the_streak([Values] DodgeLane lane)
        {
            DodgeDriver driver = Driver(ScriptedLaunches.Bolt(lane));
            Incoming incoming = driver.Next();

            driver.Tap(DodgeDriver.KeyFor(DodgeDriver.EscapeOf(incoming)), Mid(incoming));
            DodgeOutcome outcome = driver.Finish(incoming);

            Assert.AreEqual(DodgeResult.LastCallDodged, outcome.Result);
            Assert.IsTrue(outcome.EarnedOrb);
            Assert.AreEqual(2, outcome.Streak);
            Assert.AreEqual(2, driver.Run.Streak);
            Assert.AreEqual(1, driver.Run.Orbs);
            Assert.AreEqual(driver.Tuning.DodgeXp + driver.Tuning.OrbXp, outcome.Xp);
            Assert.AreEqual(outcome.Xp, driver.XpEarned);
            Assert.AreEqual(1, driver.Run.Progress.ChallengeCredits);
        }

        [Test]
        public void A_dodge_started_before_the_last_call_is_safe_but_earns_no_Orb()
        {
            DodgeDriver driver = Driver(ScriptedLaunches.Bolt(DodgeLane.Left));
            Incoming incoming = driver.Next();

            driver.Tap(DodgeKey.S, incoming.LastCallOpens - Moment);
            DodgeOutcome outcome = driver.Finish(incoming);

            Assert.AreEqual(DodgeResult.Dodged, outcome.Result);
            Assert.AreEqual(1, driver.Run.Streak);
            Assert.AreEqual(0, driver.Run.Orbs);
            Assert.AreEqual(driver.Tuning.DodgeXp, driver.XpEarned);
            Assert.AreEqual(0, driver.Run.Progress.ChallengeCredits);
        }

        [Test]
        public void A_dodge_started_after_the_last_call_is_too_late_and_a_hit()
        {
            DodgeDriver driver = Driver(ScriptedLaunches.Salvo(DodgeLane.Front, DodgeSpot.Left));
            Incoming incoming = driver.Next();

            driver.Tap(DodgeKey.A, incoming.LastCallCloses + Moment);
            DodgeOutcome outcome = driver.Finish(incoming);

            Assert.IsFalse(incoming.Qualified);
            Assert.AreEqual(DodgeResult.Hit, outcome.Result);
            Assert.AreEqual(0, outcome.Streak);
        }

        [Test]
        public void A_dodge_started_too_late_does_not_take_the_Dart_out_of_the_way()
        {
            DodgeDriver driver = Driver(ScriptedLaunches.Bolt(DodgeLane.Below));
            Incoming incoming = driver.Next();

            driver.Tap(DodgeKey.D, incoming.CrossingTime - Moment);

            Assert.AreEqual(DodgeResult.Hit, driver.Finish(incoming).Result);
        }

        [Test]
        public void Both_edges_of_the_last_call_qualify([Values] bool entry)
        {
            DodgeDriver driver = Driver(ScriptedLaunches.Salvo(DodgeLane.Right, DodgeSpot.Down));
            Incoming incoming = driver.Next();

            driver.Tap(DodgeKey.S, entry ? incoming.LastCallOpens : incoming.LastCallCloses);

            Assert.IsTrue(incoming.Qualified);
            Assert.AreEqual(DodgeResult.LastCallDodged, driver.Finish(incoming).Result);
        }

        [Test]
        public void The_last_call_ends_at_the_latest_escape_and_lasts_its_length_at_the_threats_speed()
        {
            DodgeDriver driver = Driver(ScriptedLaunches.Bolt(DodgeLane.Front));
            DodgeTuning tuning = driver.Tuning;
            Incoming incoming = driver.Next();

            // A move started as the last call ends is just halfway to its spot as the threat arrives.
            Assert.AreEqual(tuning.LatestEscapeLead, incoming.CrossingTime - incoming.LastCallCloses, 1e-9);
            Assert.AreEqual(tuning.ReachAmount, tuning.PulseAmount(tuning.LatestEscapeLead), 1e-9);
            Assert.AreEqual(tuning.LastCallSecondsAt(incoming.Speed), incoming.LastCallCloses - incoming.LastCallOpens, 1e-9);
            Assert.AreEqual(0d, incoming.DistanceAt(incoming.CrossingTime), 1e-9);
            Assert.IsFalse(incoming.InLastCallAt(incoming.LastCallOpens - Moment));
            Assert.IsFalse(incoming.InLastCallAt(incoming.LastCallCloses + Moment));
        }

        [Test]
        public void A_move_along_a_threats_path_in_its_last_call_does_not_qualify_and_is_a_hit()
        {
            // Rolling sideways slides the Dart along a side bolt's path: still in it.
            DodgeDriver driver = Driver(ScriptedLaunches.Bolt(DodgeLane.Left));
            Incoming incoming = driver.Next();

            driver.Tap(DodgeKey.D, Mid(incoming));
            DodgeOutcome outcome = driver.Finish(incoming);

            Assert.IsFalse(incoming.Qualified);
            Assert.AreEqual(DodgeResult.Hit, outcome.Result);
            Assert.AreEqual(0, driver.Run.Streak);
            Assert.AreEqual(0, driver.XpEarned);
        }

        [Test]
        public void A_qualifying_press_that_still_ends_in_a_hit_earns_no_Orb()
        {
            // A last call so long that a pulse started as it opens is over before the bolt arrives: the press
            // qualifies, the Dart is back in the middle and hit anyway.
            var tuning = new DodgeTuning { LastCallSeconds = 0.5d };
            DodgeDriver driver = Driver(tuning, ScriptedLaunches.Bolt(DodgeLane.Front));
            Incoming incoming = driver.Next();

            driver.Tap(DodgeKey.S, incoming.LastCallOpens);
            DodgeOutcome outcome = driver.Finish(incoming);

            Assert.IsTrue(incoming.Qualified);
            Assert.AreEqual(DodgeResult.Hit, outcome.Result);
            Assert.IsFalse(outcome.EarnedOrb);
            Assert.AreEqual(0, driver.Run.Orbs);
            Assert.AreEqual(0, driver.XpEarned);
            Assert.AreEqual(0, driver.Run.Progress.ChallengeCredits);
        }

        [Test]
        public void A_waiting_press_is_judged_for_the_last_call_when_its_move_starts()
        {
            DodgeDriver driver = Driver(ScriptedLaunches.Bolt(DodgeLane.Front));
            DodgeTuning tuning = driver.Tuning;
            Incoming incoming = driver.Next();

            // A lift that is free to be cut just inside the last call, and a roll pressed just before it opens.
            double free = incoming.LastCallOpens + 0.01d;
            driver.Tap(DodgeKey.W, free - tuning.FreeAfterSeconds);
            driver.Tap(DodgeKey.D, incoming.LastCallOpens - 0.04d);
            Assert.IsTrue(driver.Run.PressWaiting);
            Assert.IsFalse(incoming.Qualified, "the key went down before the last call");

            DodgeOutcome outcome = driver.Finish(incoming);
            CollectionAssert.AreEqual(new[] { DodgeManoeuvre.Lift, DodgeManoeuvre.RollRight }, driver.Manoeuvres);
            Assert.IsTrue(incoming.Qualified, "the roll started in the last call");
            Assert.AreEqual(DodgeResult.LastCallDodged, outcome.Result);
            Assert.IsTrue(outcome.EarnedOrb);
        }

        [Test]
        public void The_Dart_counts_as_at_its_spot_from_the_reach_amount()
        {
            var tuning = new DodgeTuning();

            Assert.AreEqual(DodgeSpot.Center, tuning.SpotOf(DartPose.Neutral));
            Assert.AreEqual(DodgeSpot.Center, tuning.SpotOf(tuning.PoseOf(DodgeManoeuvre.Lift, tuning.ReachAmount - 0.01)));
            Assert.AreEqual(DodgeSpot.Up, tuning.SpotOf(tuning.PoseOf(DodgeManoeuvre.Lift, tuning.ReachAmount)));
            Assert.AreEqual(DodgeSpot.Down, tuning.SpotOf(tuning.PoseOf(DodgeManoeuvre.Lower, 1d)));
            Assert.AreEqual(DodgeSpot.Left, tuning.SpotOf(tuning.PoseOf(DodgeManoeuvre.RollLeft, 1d)));
            Assert.AreEqual(DodgeSpot.Right, tuning.SpotOf(tuning.PoseOf(DodgeManoeuvre.RollRight, 1d)));
        }

        [Test]
        public void A_regular_safe_dodge_adds_one_to_the_streak_and_a_last_call_dodge_two()
        {
            DodgeDriver driver = Driver(ScriptedLaunches.Bolt(DodgeLane.Left), ScriptedLaunches.Salvo(DodgeLane.Below, DodgeSpot.Right));

            Incoming first = driver.Next();
            driver.Tap(DodgeKey.W, first.LastCallOpens - Moment);
            Assert.AreEqual(1, driver.Finish(first).Streak);

            Incoming second = driver.Next();
            driver.Tap(DodgeKey.D, second.LastCallOpens);
            Assert.AreEqual(3, driver.Finish(second).Streak);
        }

        [Test]
        public void The_help_hides_from_its_streak_and_a_hit_brings_it_back()
        {
            var tuning = new DodgeTuning { HelpUntilStreak = 3 };
            DodgeDriver driver = Driver(tuning, ScriptedLaunches.Bolt(DodgeLane.Left), ScriptedLaunches.Bolt(DodgeLane.Right),
                ScriptedLaunches.Bolt(DodgeLane.Below));
            Assert.IsTrue(driver.Run.ShowsHelp);

            driver.Play(1, incoming => incoming.LastCallOpens - Moment);
            driver.Play(1, incoming => incoming.LastCallOpens - Moment);
            Assert.AreEqual(2, driver.Run.Streak);
            Assert.IsTrue(driver.Run.ShowsHelp, "below the streak that hides it");

            driver.Play(1, incoming => incoming.LastCallOpens - Moment);
            Assert.IsFalse(driver.Run.ShowsHelp, "hidden from the streak on");

            driver.Play(1, incoming => double.NaN);
            Assert.AreEqual(DodgeResult.Hit, driver.LastOutcome.Result);
            Assert.IsTrue(driver.Run.ShowsHelp, "a hit brings it back");
        }

        // ------------------------------------------------------------ incoming Orbs

        [Test]
        public void An_incoming_Orb_is_no_threat()
        {
            DodgeDriver driver = Driver(ScriptedLaunches.Orb(DodgeLane.Left));

            Incoming orb = driver.Next();

            Assert.AreEqual(IncomingKind.Orb, orb.Kind);
            Assert.IsFalse(orb.IsThreat);
            foreach (DodgeManoeuvre manoeuvre in DodgeControls.Moves)
                Assert.IsFalse(orb.EscapedBy(manoeuvre), "nothing escapes an Orb");
        }

        [Test]
        public void Catching_an_Orb_grants_the_same_experience_and_credit_as_a_last_call_dodges_Orb_and_keeps_the_streak()
        {
            DodgeDriver driver = Driver(ScriptedLaunches.Bolt(DodgeLane.Front), ScriptedLaunches.Orb(DodgeLane.Right));
            Incoming bolt = driver.Next();
            driver.Tap(DodgeKey.S, bolt.LastCallOpens);
            DodgeOutcome lastCall = driver.Finish(bolt);
            int xpBefore = driver.XpEarned;

            DodgeOutcome caught = driver.Finish(driver.Next());

            Assert.AreEqual(DodgeResult.Caught, caught.Result);
            Assert.IsTrue(caught.EarnedOrb);
            Assert.AreEqual(lastCall.Xp - driver.Tuning.DodgeXp, caught.Xp, "the Orb's bonus, as a last-call dodge's Orb brings");
            Assert.AreEqual(xpBefore + driver.Tuning.OrbXp, driver.XpEarned);
            Assert.AreEqual(2, driver.Run.Progress.ChallengeCredits);
            Assert.AreEqual(2, driver.Run.Orbs);
            Assert.AreEqual(2, caught.Streak, "catching leaves the streak alone");
        }

        [Test]
        public void Missing_an_Orb_leaves_progress_and_the_streak_unchanged()
        {
            DodgeDriver driver = Driver(ScriptedLaunches.Bolt(DodgeLane.Front), ScriptedLaunches.Orb(DodgeLane.Below));
            Incoming bolt = driver.Next();
            driver.Tap(DodgeKey.S, bolt.LastCallOpens);
            driver.Finish(bolt);
            int xp = driver.XpEarned;
            int credits = driver.Run.Progress.ChallengeCredits;

            Incoming orb = driver.Next();
            driver.Tap(DodgeKey.A, orb.CrossingTime - driver.Tuning.RiseSeconds);
            DodgeOutcome missed = driver.Finish(orb);

            Assert.AreEqual(DodgeResult.Missed, missed.Result);
            Assert.IsFalse(missed.EarnedOrb);
            Assert.AreEqual(0, missed.Xp);
            Assert.AreEqual(xp, driver.XpEarned);
            Assert.AreEqual(credits, driver.Run.Progress.ChallengeCredits);
            Assert.AreEqual(1, driver.Run.Orbs);
            Assert.AreEqual(2, driver.Run.Streak, "missing leaves the streak alone");
        }

        [Test]
        public void An_Orb_is_caught_by_a_Dart_back_within_the_catch_tolerance_of_the_middle()
        {
            DodgeDriver driver = Driver(ScriptedLaunches.Orb(DodgeLane.Front));
            DodgeTuning tuning = driver.Tuning;
            Incoming orb = driver.Next();

            // A pulse that ends just before the Orb arrives.
            driver.Tap(DodgeKey.A, orb.CrossingTime - tuning.PulseSeconds + Moment / 10d);

            Assert.That(driver.Run.PoseAt(orb.CrossingTime).Amount, Is.LessThanOrEqualTo(tuning.CatchTolerance));
            Assert.AreEqual(DodgeResult.Caught, driver.Finish(orb).Result);
        }

        [Test]
        public void An_Orb_from_the_side_is_caught_by_a_roll_along_its_row(
            [Values(DodgeLane.Left, DodgeLane.Right)] DodgeLane lane, [Values(DodgeKey.A, DodgeKey.D)] DodgeKey key)
        {
            Assert.AreEqual(DodgeResult.Caught, MovedAsAnOrbArrives(lane, key));
        }

        [Test]
        public void An_Orb_from_the_side_passes_a_lift_or_a_lower(
            [Values(DodgeLane.Left, DodgeLane.Right)] DodgeLane lane, [Values(DodgeKey.W, DodgeKey.S)] DodgeKey key)
        {
            Assert.AreEqual(DodgeResult.Missed, MovedAsAnOrbArrives(lane, key));
        }

        [Test]
        public void An_Orb_from_below_is_caught_by_a_lift_or_a_lower_along_its_column([Values(DodgeKey.W, DodgeKey.S)] DodgeKey key)
        {
            Assert.AreEqual(DodgeResult.Caught, MovedAsAnOrbArrives(DodgeLane.Below, key));
        }

        [Test]
        public void An_Orb_from_below_passes_a_roll([Values(DodgeKey.A, DodgeKey.D)] DodgeKey key)
        {
            Assert.AreEqual(DodgeResult.Missed, MovedAsAnOrbArrives(DodgeLane.Below, key));
        }

        [Test]
        public void An_Orb_from_ahead_passes_every_move([Values(DodgeKey.W, DodgeKey.S, DodgeKey.A, DodgeKey.D)] DodgeKey key)
        {
            Assert.AreEqual(DodgeResult.Missed, MovedAsAnOrbArrives(DodgeLane.Front, key));
        }

        [TestCase(DodgeLane.Left, DodgeKey.A, DodgeKey.D)]
        [TestCase(DodgeLane.Right, DodgeKey.D, DodgeKey.A)]
        [TestCase(DodgeLane.Below, DodgeKey.W, DodgeKey.S)]
        public void What_is_left_of_a_cut_return_along_an_Orbs_line_still_catches_it(DodgeLane lane, DodgeKey first, DodgeKey second)
        {
            DodgeDriver driver = Driver(ScriptedLaunches.Orb(lane));
            DodgeTuning tuning = driver.Tuning;
            Incoming orb = driver.Next();

            // A move along the Orb's line, free to be cut just before it arrives, cut by the move the other way.
            driver.Tap(first, orb.CrossingTime - tuning.FreeAfterSeconds - Moment / 10d);
            driver.Tap(second, orb.CrossingTime - Moment / 10d);

            Assert.That(driver.Run.PoseAt(orb.CrossingTime).Trailing, Is.GreaterThan(tuning.CatchTolerance), "the first move is still half there");
            Assert.AreEqual(DodgeResult.Caught, driver.Finish(orb).Result);
        }

        [Test]
        public void What_is_left_of_a_cut_return_across_an_Orbs_line_keeps_it_from_being_caught(
            [Values(DodgeLane.Front, DodgeLane.Left, DodgeLane.Right)] DodgeLane lane)
        {
            DodgeDriver driver = Driver(ScriptedLaunches.Orb(lane));
            DodgeTuning tuning = driver.Tuning;
            Incoming orb = driver.Next();

            // A lift free to be cut just before the Orb arrives, cut by a roll that has barely begun.
            driver.Tap(DodgeKey.W, orb.CrossingTime - tuning.FreeAfterSeconds - Moment / 10d);
            driver.Tap(DodgeKey.A, orb.CrossingTime - Moment / 10d);

            DartPose pose = driver.Run.PoseAt(orb.CrossingTime);
            Assert.That(pose.Amount, Is.LessThanOrEqualTo(tuning.CatchTolerance), "the roll has barely begun");
            Assert.That(pose.Trailing, Is.GreaterThan(tuning.CatchTolerance), "the lift is still half there");
            Assert.AreEqual(DodgeResult.Missed, driver.Finish(orb).Result);
        }

        // The outcome of an Orb from <paramref name="lane"/> reaching a Dart fully moved by <paramref name="key"/>.
        static DodgeResult MovedAsAnOrbArrives(DodgeLane lane, DodgeKey key)
        {
            DodgeDriver driver = Driver(ScriptedLaunches.Orb(lane));
            DodgeTuning tuning = driver.Tuning;
            Incoming orb = driver.Next();

            driver.Tap(key, orb.CrossingTime - tuning.RiseSeconds - tuning.HoldSeconds * 0.5d);

            Assert.That(driver.Run.PoseAt(orb.CrossingTime).Amount, Is.EqualTo(1d), "fully moved as the Orb arrives");
            return driver.Finish(orb).Result;
        }

        // ------------------------------------------------------------ once each

        [Test]
        public void Every_launch_has_exactly_one_outcome_and_every_Orb_one_bonus()
        {
            // A shield that hits cost nothing, as a third of the launches hit.
            var driver = new DodgeDriver(new DodgeTuning { BoltDrain = 0, BarDrain = 0 },
                ScriptedLaunches.Bolt(DodgeLane.Left), ScriptedLaunches.Orb(DodgeLane.Front),
                ScriptedLaunches.Salvo(DodgeLane.Front, DodgeSpot.Right), ScriptedLaunches.Bar(), ScriptedLaunches.Bolt(DodgeLane.Below),
                ScriptedLaunches.Salvo(DodgeLane.Right, DodgeSpot.Down));
            int index = 0;

            // Last-call dodges, a safe dodge before the last call and left alone, in turn.
            driver.Play(40, incoming =>
            {
                switch (index++ % 3)
                {
                    case 0: return incoming.LastCallOpens;
                    case 1: return incoming.LastCallOpens - Moment;
                    default: return double.NaN;
                }
            });
            driver.Run.Advance(10d);

            var seen = new HashSet<int>();
            int orbs = 0;
            foreach (DodgeOutcome outcome in driver.Outcomes)
            {
                Assert.IsTrue(seen.Add(outcome.Incoming.Id), "launch " + outcome.Incoming.Id + " resolved twice");
                Assert.IsTrue(outcome.Incoming.Resolved);
                if (outcome.EarnedOrb) orbs++;
            }

            foreach (Incoming incoming in driver.Launches)
                Assert.IsTrue(seen.Contains(incoming.Id) || !incoming.Resolved);
            Assert.That(orbs, Is.GreaterThan(0));
            Assert.AreEqual(orbs, driver.Run.Orbs);
            Assert.AreEqual(orbs, driver.Run.Progress.ChallengeCredits);
            Assert.AreEqual(driver.XpEarned, Sum(driver.Outcomes));
            Assert.AreEqual(driver.XpEarned, driver.Run.Xp);
        }

        static int Sum(List<DodgeOutcome> outcomes)
        {
            int xp = 0;
            foreach (DodgeOutcome outcome in outcomes)
                xp += outcome.Xp;
            return xp;
        }
    }
}
