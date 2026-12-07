using System;
using System.Collections.Generic;
using NUnit.Framework;
using Squadra.DodgePractice;

namespace Squadra.Tests
{
    /// <summary>
    /// The pace: faster and closer launches as the streak rises, up to the caps; hit recovery; room to respond to
    /// each launch after the latest valid response to the one before, Orbs included; which threat awaits the next
    /// response and when each last call is announced; and the same outcomes and announcements whatever the size of
    /// the time steps.
    /// </summary>
    public class DodgePaceTests
    {
        static readonly DodgeLaunch[] AllLanes =
        {
            ScriptedLaunches.Bolt(DodgeLane.Left), ScriptedLaunches.Bolt(DodgeLane.Right),
            ScriptedLaunches.Bolt(DodgeLane.Front), ScriptedLaunches.Bolt(DodgeLane.Below),
            ScriptedLaunches.Orb(DodgeLane.Left),
            // Salvos, bars, repeats and changes of direction.
            ScriptedLaunches.Salvo(DodgeLane.Front, DodgeSpot.Left), ScriptedLaunches.Salvo(DodgeLane.Front, DodgeSpot.Right),
            ScriptedLaunches.Bolt(DodgeLane.Below), ScriptedLaunches.Orb(DodgeLane.Front), ScriptedLaunches.Bar(),
            ScriptedLaunches.Salvo(DodgeLane.Left, DodgeSpot.Up), ScriptedLaunches.Salvo(DodgeLane.Right, DodgeSpot.Down),
            ScriptedLaunches.Bolt(DodgeLane.Right), ScriptedLaunches.Orb(DodgeLane.Below), ScriptedLaunches.Bar(),
            ScriptedLaunches.Salvo(DodgeLane.Below, DodgeSpot.Left), ScriptedLaunches.Orb(DodgeLane.Right),
        };

        [Test]
        public void The_streak_speeds_launches_up_and_closes_their_gaps_up_to_the_caps()
        {
            var tuning = new DodgeTuning();

            Assert.AreEqual(tuning.BaseSpeed, tuning.SpeedAt(0));
            Assert.That(tuning.SpeedAt(4), Is.GreaterThan(tuning.SpeedAt(2)));
            Assert.AreEqual(tuning.MaxSpeed, tuning.SpeedAt(10000));
            Assert.AreEqual(tuning.StartGap, tuning.GapAt(0));
            Assert.That(tuning.GapAt(4), Is.LessThan(tuning.GapAt(2)));
            Assert.AreEqual(tuning.MinGap, tuning.GapAt(10000));
        }

        // A player who presses an escape from each threat at the given point of its last call and stays
        // centered for every Orb dodges everything for an Orb and catches every Orb, from the base pace to the cap.
        [TestCase(0d)]
        [TestCase(0.5d)]
        [TestCase(1d)]
        public void Every_launch_leaves_time_for_its_cue_its_dodge_and_the_return_from_the_base_pace_to_the_caps(double point)
        {
            var driver = new DodgeDriver(new DodgeTuning(), AllLanes);
            DodgeTuning tuning = driver.Tuning;

            driver.Play(300, incoming => incoming.LastCallOpens + (incoming.LastCallCloses - incoming.LastCallOpens) * point);

            int threats = 0;
            foreach (DodgeOutcome outcome in driver.Outcomes)
            {
                if (outcome.Incoming.Kind == IncomingKind.Orb)
                {
                    Assert.AreEqual(DodgeResult.Caught, outcome.Result, "launch " + outcome.Incoming.Id);
                    continue;
                }

                threats++;
                Assert.AreEqual(DodgeResult.LastCallDodged, outcome.Result, "launch " + outcome.Incoming.Id);
            }

            Assert.That(threats, Is.GreaterThan(200));
            CheckSpacing(driver.Launches, tuning);
            Assert.AreEqual(tuning.MaxSpeed, driver.Launches[driver.Launches.Count - 1].Speed, "the cap is reached and holds");
        }

        // The latest valid dodge of each threat, then an Orb: the Dart is back in the middle when it arrives.
        [Test]
        public void An_Orb_can_be_caught_after_the_latest_valid_dodge_of_the_threat_before_it()
        {
            var driver = new DodgeDriver(new DodgeTuning(),
                ScriptedLaunches.Bolt(DodgeLane.Front), ScriptedLaunches.Orb(DodgeLane.Left),
                ScriptedLaunches.Salvo(DodgeLane.Left, DodgeSpot.Down), ScriptedLaunches.Orb(DodgeLane.Below),
                ScriptedLaunches.Bolt(DodgeLane.Below), ScriptedLaunches.Orb(DodgeLane.Right),
                ScriptedLaunches.Salvo(DodgeLane.Front, DodgeSpot.Left), ScriptedLaunches.Orb(DodgeLane.Front));
            DodgeTuning tuning = driver.Tuning;

            // The latest valid dodge ends the last call.
            driver.Play(400, incoming => incoming.LastCallCloses);

            foreach (DodgeOutcome outcome in driver.Outcomes)
            {
                DodgeResult expected = outcome.Incoming.Kind == IncomingKind.Orb ? DodgeResult.Caught : DodgeResult.LastCallDodged;
                Assert.AreEqual(expected, outcome.Result, "launch " + outcome.Incoming.Id);
            }

            Assert.AreEqual(tuning.MaxSpeed, driver.Launches[driver.Launches.Count - 1].Speed);
        }

        static void CheckSpacing(List<Incoming> launches, DodgeTuning tuning)
        {
            for (int i = 0; i < launches.Count; i++)
            {
                Incoming incoming = launches[i];
                Assert.That(incoming.Speed, Is.InRange(tuning.BaseSpeed, tuning.MaxSpeed));
                Assert.AreEqual(tuning.CueLeadSeconds, incoming.LastCallOpens - incoming.LaunchTime, 1e-9, "time to read the cue");
                if (i == 0) continue;

                Incoming before = launches[i - 1];
                Assert.That(incoming.LaunchTime - before.LaunchTime, Is.GreaterThanOrEqualTo(tuning.MinGap - 1e-9));

                // The latest valid response to the one before is over a pulse after it reaches the Dart.
                double free = before.CrossingTime + tuning.ResponseMargin
                    + (before.IsThreat ? tuning.PulseSeconds : 0d);
                double attention = incoming.IsThreat ? incoming.LastCallOpens : incoming.CrossingTime;
                Assert.That(attention, Is.GreaterThanOrEqualTo(free - 1e-9), "launch " + incoming.Id + " crowds the one before");
            }
        }

        // ------------------------------------------------------------ hits

        [Test]
        public void A_hit_resets_the_streak_and_the_next_launch_comes_at_base_speed_after_the_starting_gap()
        {
            var driver = new DodgeDriver(new DodgeTuning(), AllLanes);
            DodgeTuning tuning = driver.Tuning;
            driver.Play(12, incoming => incoming.LastCallOpens);
            Assert.That(driver.Run.Streak, Is.GreaterThan(10));

            Incoming missed = NextThreat(driver);
            Assert.That(missed.Speed, Is.GreaterThan(tuning.BaseSpeed));
            Assert.AreEqual(DodgeResult.Hit, driver.Finish(missed).Result);

            Assert.AreEqual(0, driver.Run.Streak);
            Assert.AreEqual(tuning.BaseSpeed, driver.Run.NextSpeed);
            Incoming latest = driver.Launches[driver.Launches.Count - 1];
            Assert.That(driver.Run.NextLaunch, Is.GreaterThanOrEqualTo(latest.LaunchTime + tuning.StartGap - 1e-9),
                "the launch gap returns to its starting value");
            Assert.That(driver.Run.Progress.Xp, Is.GreaterThan(0), "earned progress is kept");
        }

        [Test]
        public void After_a_hit_a_faster_threat_in_flight_keeps_its_speed_can_earn_an_Orb_and_leaves_time_for_the_next()
        {
            // Only threats, so the streak climbs until a launch comes before the one ahead of it has arrived.
            DodgeLaunch[] script =
            {
                ScriptedLaunches.Bolt(DodgeLane.Front), ScriptedLaunches.Salvo(DodgeLane.Left, DodgeSpot.Up),
                ScriptedLaunches.Bolt(DodgeLane.Below), ScriptedLaunches.Salvo(DodgeLane.Right, DodgeSpot.Down),
            };
            var probe = new DodgeDriver(new DodgeTuning(), script);
            probe.Play(60, incoming => incoming.LastCallOpens);
            int overlap = -1;
            for (int i = 0; i + 1 < probe.Launches.Count && overlap < 0; i++)
                if (probe.Launches[i + 1].LaunchTime < probe.Launches[i].CrossingTime)
                    overlap = i;
            Assert.That(overlap, Is.GreaterThan(0), "launches never overlapped");

            // The same run, up to the first threat with another behind it in flight, which is let through.
            var driver = new DodgeDriver(new DodgeTuning(), script);
            DodgeTuning tuning = driver.Tuning;
            driver.Play(overlap, incoming => incoming.LastCallOpens);
            Incoming missed = driver.Next();
            Assert.AreEqual(DodgeResult.Hit, driver.Finish(missed).Result);
            Assert.AreEqual(0, driver.Run.Streak);

            Incoming following = driver.Next();
            double speed = following.Speed;
            Assert.That(following.LaunchTime, Is.LessThan(missed.CrossingTime), "it was in flight at the hit");
            Assert.That(speed, Is.GreaterThan(tuning.BaseSpeed));
            driver.Tap(DodgeDriver.KeyFor(DodgeDriver.EscapeOf(following)), following.LastCallOpens);
            Assert.AreEqual(DodgeResult.LastCallDodged, driver.Finish(following).Result);
            Assert.AreEqual(speed, following.Speed, "it kept the speed it was launched with");
            Assert.AreEqual(2, driver.Run.Streak);

            Incoming next = driver.Next();
            Assert.AreEqual(tuning.BaseSpeed, next.Speed, "the first launch after a hit comes at base speed");
            Assert.That(next.LaunchTime, Is.GreaterThanOrEqualTo(following.LaunchTime + tuning.StartGap - 1e-9));
            Assert.That(next.LastCallOpens, Is.GreaterThanOrEqualTo(following.CrossingTime + tuning.PulseSeconds));
            driver.Tap(DodgeDriver.KeyFor(DodgeDriver.EscapeOf(next)), next.LastCallOpens);
            Assert.AreEqual(DodgeResult.LastCallDodged, driver.Finish(next).Result);

            Incoming after = driver.Next();
            Assert.AreEqual(tuning.SpeedAt(4), after.Speed, 1e-9, "later launches follow the ramp as the streak rebuilds");
        }

        static Incoming NextThreat(DodgeDriver driver)
        {
            while (true)
            {
                Incoming incoming = driver.Next();
                if (incoming.IsThreat) return incoming;
                driver.Finish(incoming);
            }
        }

        // ------------------------------------------------------------ the next response

        [Test]
        public void Each_threat_announces_its_last_call_once_as_it_opens_and_an_Orb_never()
        {
            var driver = new DodgeDriver(new DodgeTuning(), AllLanes);
            while (driver.Run.Time < 40d)
                driver.Run.Advance(1d / 60d);

            var announced = new HashSet<int>();
            for (int i = 0; i < driver.LastCalls.Count; i++)
            {
                Incoming incoming = driver.LastCalls[i];
                Assert.IsTrue(incoming.IsThreat, "launch " + incoming.Id + " is an Orb");
                Assert.IsTrue(announced.Add(incoming.Id), "launch " + incoming.Id + " was announced twice");
                Assert.AreEqual(incoming.LastCallOpens, driver.LastCallTimes[i], 1e-9);
            }

            foreach (Incoming incoming in driver.Launches)
                if (incoming.IsThreat && incoming.LastCallOpens <= driver.Run.Time)
                    Assert.IsTrue(announced.Contains(incoming.Id), "launch " + incoming.Id + " was never announced");
        }

        [Test]
        public void The_threat_that_reaches_the_Dart_first_awaits_a_response_until_its_last_call_ends()
        {
            var driver = new DodgeDriver(new DodgeTuning(), AllLanes);
            Assert.IsNull(driver.Run.Awaiting, "nothing awaits before the first launch");

            var seen = new List<Incoming>();
            while (driver.Run.Time < 40d)
            {
                driver.Run.Advance(1d / 60d);
                Incoming awaiting = driver.Run.Awaiting;
                if (awaiting == null) continue;

                Assert.IsTrue(awaiting.IsThreat, "launch " + awaiting.Id + " is an Orb");
                Assert.LessOrEqual(driver.Run.Time, awaiting.LastCallCloses + 1e-9);
                foreach (Incoming other in driver.Run.InFlight)
                    if (other.IsThreat && other != awaiting && driver.Run.Time <= other.LastCallCloses)
                        Assert.Less(awaiting.CrossingTime, other.CrossingTime);
                if (seen.Count == 0 || seen[seen.Count - 1] != awaiting) seen.Add(awaiting);
            }

            var threats = new List<Incoming>();
            foreach (Incoming incoming in driver.Launches)
                if (incoming.IsThreat && incoming.LastCallCloses <= driver.Run.Time)
                    threats.Add(incoming);
            CollectionAssert.AreEqual(threats, seen.GetRange(0, threats.Count),
                "each threat awaits in turn, in the order they reach the Dart");
        }

        [Test]
        public void A_threat_awaits_through_its_last_call_and_no_longer()
        {
            DodgeDriver driver = new DodgeDriver(new DodgeTuning(), ScriptedLaunches.Bolt(DodgeLane.Left));
            Incoming bolt = driver.Next();

            Assert.AreSame(bolt, driver.Run.Awaiting, "it awaits from its launch");
            driver.Run.AdvanceTo(bolt.LastCallCloses);
            Assert.AreSame(bolt, driver.Run.Awaiting, "it awaits through the end of its last call");
            driver.Run.AdvanceTo(bolt.LastCallCloses + 0.001);
            Assert.AreNotSame(bolt, driver.Run.Awaiting, "it no longer awaits once its last call has ended");
        }

        // ------------------------------------------------------------ time steps

        [Test]
        public void The_size_of_the_time_steps_does_not_change_the_outcomes()
        {
            string reference = Record(1d / 240d);
            Assert.AreEqual(reference, Record(1d / 30d));
            Assert.AreEqual(reference, Record(0.37d));
            Assert.AreEqual(reference, Record(5d));
        }

        // Presses at fixed moments, reached in steps of the given size; every outcome and last call as text. The one at 3.7 waits
        // for the pulse pressed at 3.3 to be free and starts its own then.
        static string Record(double step)
        {
            var driver = new DodgeDriver(new DodgeTuning(), AllLanes);
            double[] presses = { 3.3, 3.7, 5.5, 7.1, 8.6, 9.3, 11.0, 12.45, 13.2, 14.9, 16.05, 18.0, 19.7 };
            DodgeKey[] keys = { DodgeKey.D, DodgeKey.A, DodgeKey.Down, DodgeKey.W, DodgeKey.Right, DodgeKey.S };

            for (int i = 0; i < presses.Length; i++)
            {
                while (driver.Run.Time + step < presses[i])
                    driver.Run.Advance(step);
                driver.Run.AdvanceTo(presses[i]);
                driver.Run.Press(keys[i % keys.Length]);
                driver.Run.Release(keys[i % keys.Length]);
            }

            while (driver.Run.Time < 30d)
                driver.Run.AdvanceTo(Math.Min(30d, driver.Run.Time + step));

            var text = new System.Text.StringBuilder();
            foreach (DodgeOutcome outcome in driver.Outcomes)
                text.Append(outcome.Incoming.Id).Append(' ').Append(outcome.Result).Append(' ').Append(outcome.Xp)
                    .Append(' ').Append(outcome.Streak).Append(' ').Append(outcome.Incoming.CrossingTime.ToString("R"))
                    .Append('\n');
            for (int i = 0; i < driver.LastCalls.Count; i++)
                text.Append("call ").Append(driver.LastCalls[i].Id).Append(' ').Append(driver.LastCallTimes[i].ToString("R"))
                    .Append('\n');
            text.Append(driver.Run.Orbs).Append(' ').Append(driver.Run.Progress.Xp);
            return text.ToString();
        }
    }
}
