using NUnit.Framework;
using Squadra.DodgePractice;

namespace Squadra.Tests
{
    /// <summary>
    /// How keys become pulses: both key sets, a quick tap, a sustained hold, release and re-press, presses during a
    /// pulse that cut its return short, wait for it or are dropped, and the Dart's return to the middle on schedule.
    /// Nothing is launched before the starting gap, so these runs have the Dart to themselves.
    /// </summary>
    public class DodgeInputTests
    {
        static DodgeDriver Driver()
        {
            return new DodgeDriver(new DodgeTuning(), ScriptedLaunches.Bolt(DodgeLane.Front));
        }

        [TestCase(DodgeKey.W, DodgeManoeuvre.Lift)]
        [TestCase(DodgeKey.Up, DodgeManoeuvre.Lift)]
        [TestCase(DodgeKey.S, DodgeManoeuvre.Lower)]
        [TestCase(DodgeKey.Down, DodgeManoeuvre.Lower)]
        [TestCase(DodgeKey.A, DodgeManoeuvre.RollLeft)]
        [TestCase(DodgeKey.Left, DodgeManoeuvre.RollLeft)]
        [TestCase(DodgeKey.D, DodgeManoeuvre.RollRight)]
        [TestCase(DodgeKey.Right, DodgeManoeuvre.RollRight)]
        public void Both_key_sets_start_the_same_manoeuvre(DodgeKey key, DodgeManoeuvre manoeuvre)
        {
            DodgeDriver driver = Driver();

            driver.Run.Press(key);
            driver.Run.Advance(driver.Tuning.RiseSeconds);

            CollectionAssert.AreEqual(new[] { manoeuvre }, driver.Manoeuvres);
            DartPose pose = driver.Run.Pose;
            Assert.AreEqual(manoeuvre, pose.Manoeuvre);
            Assert.AreEqual(1d, pose.Amount, 1e-9);
        }

        [Test]
        public void Lift_and_Lower_move_the_Dart_up_and_down_by_the_travel()
        {
            var tuning = new DodgeTuning();

            Assert.AreEqual(tuning.LiftTravel, tuning.PoseOf(DodgeManoeuvre.Lift, 1d).Lift, 1e-9);
            Assert.AreEqual(-tuning.LiftTravel, tuning.PoseOf(DodgeManoeuvre.Lower, 1d).Lift, 1e-9);
            Assert.AreEqual(0d, tuning.PoseOf(DodgeManoeuvre.Lift, 1d).Roll);
        }

        [Test]
        public void A_roll_raises_the_wing_on_the_far_side_by_90_degrees_and_slides_the_Dart_toward_the_roll()
        {
            var tuning = new DodgeTuning();
            DartPose left = tuning.PoseOf(DodgeManoeuvre.RollLeft, 1d);
            DartPose right = tuning.PoseOf(DodgeManoeuvre.RollRight, 1d);

            Assert.AreEqual(90d, left.Roll, 1e-9);
            Assert.AreEqual(-tuning.SlideTravel, left.Slide, 1e-9);
            Assert.AreEqual(-90d, right.Roll, 1e-9);
            Assert.AreEqual(tuning.SlideTravel, right.Slide, 1e-9);
            Assert.AreEqual(0d, left.Lift);
            Assert.AreEqual(0d, tuning.PoseOf(DodgeManoeuvre.Lift, 1d).Slide);
        }

        [Test]
        public void A_quick_tap_runs_the_whole_pulse_and_returns_the_Dart_to_the_middle_on_schedule()
        {
            DodgeDriver driver = Driver();
            DodgeTuning tuning = driver.Tuning;

            driver.Run.Press(DodgeKey.W);
            driver.Run.Release(DodgeKey.W);

            driver.Run.Advance(tuning.RiseSeconds * 0.5);
            Assert.That(driver.Run.Pose.Amount, Is.GreaterThan(0d).And.LessThan(1d), "easing into the lift");
            driver.Run.AdvanceTo(tuning.RiseSeconds + tuning.HoldSeconds);
            Assert.AreEqual(1d, driver.Run.Pose.Amount, 1e-9, "held at full lift until the hold ends");
            driver.Run.AdvanceTo(tuning.PulseSeconds - 0.01);
            Assert.That(driver.Run.Pose.Amount, Is.GreaterThan(0d), "still on the way back");
            driver.Run.AdvanceTo(tuning.PulseSeconds);
            Assert.IsTrue(driver.Run.Pose.IsNeutral, "back in the middle when the pulse ends");
            Assert.IsFalse(driver.Run.PulseActive);
        }

        [Test]
        public void A_sustained_hold_returns_to_the_middle_and_never_repeats_the_manoeuvre()
        {
            DodgeDriver driver = Driver();

            driver.Run.Press(DodgeKey.D);
            driver.Run.AdvanceTo(driver.Tuning.PulseSeconds);
            Assert.IsTrue(driver.Run.Pose.IsNeutral, "the Dart returns while the key is held");

            driver.Run.Advance(1d);
            Assert.IsTrue(driver.Run.Pose.IsNeutral);
            Assert.AreEqual(1, driver.Manoeuvres.Count, "a held key starts one pulse");
            Assert.IsTrue(driver.Run.IsHeld(DodgeKey.D));
        }

        [Test]
        public void A_direction_must_be_released_before_it_can_be_pressed_again()
        {
            DodgeDriver driver = Driver();

            driver.Run.Press(DodgeKey.S);
            driver.Run.AdvanceTo(driver.Tuning.PulseSeconds + 0.1);
            driver.Run.Press(DodgeKey.S);
            Assert.AreEqual(1, driver.Manoeuvres.Count, "a held key pressed again is no fresh press");

            driver.Run.Release(DodgeKey.S);
            driver.Run.Press(DodgeKey.S);
            CollectionAssert.AreEqual(new[] { DodgeManoeuvre.Lower, DodgeManoeuvre.Lower }, driver.Manoeuvres);
        }

        [Test]
        public void The_two_keys_of_a_direction_are_aliases()
        {
            DodgeDriver driver = Driver();

            driver.Run.Press(DodgeKey.W);
            driver.Run.AdvanceTo(driver.Tuning.PulseSeconds + 0.1);
            driver.Run.Press(DodgeKey.Up);
            Assert.AreEqual(1, driver.Manoeuvres.Count, "Up while W is held is the same held direction");

            driver.Run.Release(DodgeKey.W);
            Assert.AreEqual(1, driver.Manoeuvres.Count);
            driver.Run.Release(DodgeKey.Up);
            driver.Run.Press(DodgeKey.Up);
            Assert.AreEqual(2, driver.Manoeuvres.Count, "released on both keys, either key presses afresh");
        }

        [Test]
        public void Presses_too_early_in_a_pulse_to_wait_are_dropped_and_one_manoeuvre_runs_at_a_time()
        {
            DodgeDriver driver = Driver();
            DodgeTuning tuning = driver.Tuning;

            driver.Run.Press(DodgeKey.W);
            driver.Run.Release(DodgeKey.W);
            driver.Run.Advance(0.1);
            driver.Run.Press(DodgeKey.A);
            driver.Run.Release(DodgeKey.A);
            driver.Run.Press(DodgeKey.S);
            Assert.AreEqual(DodgeManoeuvre.Lift, driver.Run.Pose.Manoeuvre, "the first pulse carries on");
            CollectionAssert.AreEqual(new[] { DodgeManoeuvre.RollLeft, DodgeManoeuvre.Lower }, driver.Dropped);
            Assert.IsFalse(driver.Run.PressWaiting);

            driver.Run.AdvanceTo(tuning.PulseSeconds + 0.1);
            Assert.IsTrue(driver.Run.Pose.IsNeutral, "the dropped presses left nothing waiting");
            CollectionAssert.AreEqual(new[] { DodgeManoeuvre.Lift }, driver.Manoeuvres);

            // S went down during the pulse and is still held: it must come up before it can lower the Dart.
            driver.Run.Press(DodgeKey.Down);
            Assert.AreEqual(1, driver.Manoeuvres.Count);
            driver.Run.Release(DodgeKey.S);
            driver.Run.Release(DodgeKey.Down);
            driver.Run.Press(DodgeKey.S);
            CollectionAssert.AreEqual(new[] { DodgeManoeuvre.Lift, DodgeManoeuvre.Lower }, driver.Manoeuvres);
        }

        [Test]
        public void A_press_once_the_Dart_is_back_past_halfway_cuts_the_return_short()
        {
            DodgeDriver driver = Driver();
            DodgeTuning tuning = driver.Tuning;

            driver.Tap(DodgeKey.W, 0d);
            driver.Tap(DodgeKey.D, tuning.FreeAfterSeconds);

            CollectionAssert.AreEqual(new[] { DodgeManoeuvre.Lift, DodgeManoeuvre.RollRight }, driver.Manoeuvres);
            CollectionAssert.IsEmpty(driver.Dropped);
            DartPose pose = driver.Run.Pose;
            Assert.AreEqual(0d, pose.Amount, "the roll is only starting");
            Assert.AreEqual(DodgeSpot.Center, tuning.SpotOf(pose), "the new move alone decides the spot");
            Assert.AreEqual(tuning.ReachAmount, pose.Trailing, 1e-9, "what is left of the lift");
            Assert.AreEqual(tuning.LiftTravel * tuning.ReachAmount, pose.Lift, 1e-9);
            Assert.IsFalse(pose.IsNeutral);

            // The rest of the lift eases out under the roll, gone by the time the roll is full.
            driver.Run.Advance(tuning.RiseSeconds);
            pose = driver.Run.Pose;
            Assert.AreEqual(1d, pose.Amount, 1e-9);
            Assert.AreEqual(0d, pose.Trailing);
            Assert.AreEqual(0d, pose.Lift);
            Assert.AreEqual(tuning.SlideTravel, pose.Slide, 1e-9);
            Assert.AreEqual(DodgeSpot.Right, tuning.SpotOf(pose));
        }

        [Test]
        public void A_press_just_before_the_return_is_free_waits_and_starts_its_move_then()
        {
            DodgeDriver driver = Driver();
            DodgeTuning tuning = driver.Tuning;
            double free = tuning.FreeAfterSeconds;

            driver.Tap(DodgeKey.S, 0d);
            driver.Tap(DodgeKey.A, free - tuning.PressBufferSeconds);
            Assert.IsTrue(driver.Run.PressWaiting);
            Assert.AreEqual(1, driver.Manoeuvres.Count, "nothing starts before the return is free");

            driver.Run.AdvanceTo(free - 1e-6);
            Assert.AreEqual(DodgeManoeuvre.Lower, driver.Run.Pose.Manoeuvre);
            driver.Run.AdvanceTo(free);
            CollectionAssert.AreEqual(new[] { DodgeManoeuvre.Lower, DodgeManoeuvre.RollLeft }, driver.Manoeuvres);
            driver.Run.Advance(0.001d);
            Assert.AreEqual(DodgeManoeuvre.RollLeft, driver.Run.Pose.Manoeuvre);
            Assert.IsFalse(driver.Run.PressWaiting);
            CollectionAssert.IsEmpty(driver.Dropped);
        }

        [Test]
        public void A_later_waiting_press_replaces_an_earlier_one()
        {
            DodgeDriver driver = Driver();
            DodgeTuning tuning = driver.Tuning;
            double free = tuning.FreeAfterSeconds;

            driver.Tap(DodgeKey.W, 0d);
            driver.Tap(DodgeKey.A, free - 0.1d);
            driver.Tap(DodgeKey.D, free - 0.05d);
            CollectionAssert.AreEqual(new[] { DodgeManoeuvre.RollLeft }, driver.Dropped);

            driver.Run.AdvanceTo(free);
            CollectionAssert.AreEqual(new[] { DodgeManoeuvre.Lift, DodgeManoeuvre.RollRight }, driver.Manoeuvres);
        }

        [Test]
        public void A_press_before_the_buffer_is_dropped_and_none_waits_without_one()
        {
            DodgeDriver driver = Driver();
            DodgeTuning tuning = driver.Tuning;

            driver.Tap(DodgeKey.W, 0d);
            driver.Tap(DodgeKey.D, tuning.FreeAfterSeconds - tuning.PressBufferSeconds - 0.01d);
            CollectionAssert.AreEqual(new[] { DodgeManoeuvre.RollRight }, driver.Dropped);
            Assert.IsFalse(driver.Run.PressWaiting);

            var none = new DodgeDriver(new DodgeTuning { PressBufferSeconds = 0d }, ScriptedLaunches.Bolt(DodgeLane.Front));
            none.Tap(DodgeKey.W, 0d);
            none.Tap(DodgeKey.D, none.Tuning.FreeAfterSeconds - 0.001d);
            CollectionAssert.AreEqual(new[] { DodgeManoeuvre.RollRight }, none.Dropped);
            none.Run.AdvanceTo(none.Tuning.PulseSeconds);
            Assert.AreEqual(1, none.Manoeuvres.Count);
        }

        [Test]
        public void A_press_as_a_pulse_ends_starts_the_next()
        {
            DodgeDriver driver = Driver();

            driver.Run.Press(DodgeKey.A);
            driver.Run.Release(DodgeKey.A);
            driver.Run.AdvanceTo(driver.Tuning.PulseSeconds);
            driver.Run.Press(DodgeKey.D);

            CollectionAssert.AreEqual(new[] { DodgeManoeuvre.RollLeft, DodgeManoeuvre.RollRight }, driver.Manoeuvres);
        }

        [Test]
        public void A_key_held_while_the_run_takes_no_directions_starts_nothing_until_pressed_afresh()
        {
            DodgeDriver driver = Driver();

            driver.Run.Hold(DodgeKey.W);
            Assert.IsEmpty(driver.Manoeuvres);
            driver.Run.Press(DodgeKey.Up);
            Assert.IsEmpty(driver.Manoeuvres, "its alias is held");

            driver.Run.Release(DodgeKey.W);
            driver.Run.Release(DodgeKey.Up);
            driver.Run.Press(DodgeKey.W);
            CollectionAssert.AreEqual(new[] { DodgeManoeuvre.Lift }, driver.Manoeuvres);
        }

        [Test]
        public void A_fresh_run_starts_centered_and_level()
        {
            DodgeDriver driver = Driver();

            Assert.IsTrue(driver.Run.Pose.IsNeutral);
            Assert.AreEqual(0d, driver.Run.Pose.Lift);
            Assert.AreEqual(0d, driver.Run.Pose.Slide);
            Assert.AreEqual(0d, driver.Run.Pose.Roll);
        }
    }
}
