using System;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>
    /// Exercises how a Dart's motion becomes what its look shows: the engine state from its speed and its
    /// acceleration along its nose, and the bank from how fast it turns.
    /// </summary>
    public class DartMotionTests
    {
        const double Tolerance = 1e-9;

        readonly DartMotion motion = new DartMotion();

        // ------------------------------------------------------------ the engine

        [Test]
        public void Speeding_up_is_pushing()
        {
            Assert.AreEqual(EngineState.Pushing, motion.Engine(1.0, 0.5));
        }

        [Test]
        public void A_steady_speed_is_cruising()
        {
            Assert.AreEqual(EngineState.Cruising, motion.Engine(1.0, 0.0));
        }

        [Test]
        public void Slowing_down_is_braking()
        {
            Assert.AreEqual(EngineState.Braking, motion.Engine(1.0, -0.5));
        }

        [Test]
        public void No_speed_is_holding_still()
        {
            Assert.AreEqual(EngineState.HoldingStill, motion.Engine(0.0, 0.0));
        }

        [Test]
        public void Pushing_away_from_a_hold_is_pushing()
        {
            Assert.AreEqual(EngineState.Pushing, motion.Engine(0.0, 0.5));
        }

        [Test]
        public void Braking_down_to_a_stop_is_holding_still_once_stopped()
        {
            Assert.AreEqual(EngineState.HoldingStill, motion.Engine(0.0, -0.5));
        }

        // A speed change as large as the threshold counts; anything less is a steady speed.
        [TestCase(DartMotion.DefaultSpeedChange, EngineState.Pushing)]
        [TestCase(DartMotion.DefaultSpeedChange * 0.999, EngineState.Cruising)]
        [TestCase(-DartMotion.DefaultSpeedChange, EngineState.Braking)]
        [TestCase(-DartMotion.DefaultSpeedChange * 0.999, EngineState.Cruising)]
        public void The_speed_change_threshold_belongs_to_pushing_and_braking(double acceleration, EngineState expected)
        {
            Assert.AreEqual(expected, motion.Engine(1.0, acceleration));
        }

        // A speed as low as the threshold is still; anything faster moves.
        [TestCase(DartMotion.DefaultStillSpeed, EngineState.HoldingStill)]
        [TestCase(DartMotion.DefaultStillSpeed * 1.001, EngineState.Cruising)]
        public void The_still_speed_threshold_belongs_to_holding_still(double speed, EngineState expected)
        {
            Assert.AreEqual(expected, motion.Engine(speed, 0.0));
        }

        [Test]
        public void The_thresholds_can_be_set()
        {
            var own = new DartMotion(1.0, 2.0, 3.0);

            Assert.AreEqual(EngineState.HoldingStill, own.Engine(1.0, 0.0));
            Assert.AreEqual(EngineState.Cruising, own.Engine(1.5, 1.9));
            Assert.AreEqual(EngineState.Pushing, own.Engine(1.5, 2.0));
            Assert.AreEqual(1.0, own.Bank(-3.0), Tolerance);
        }

        [TestCase(-0.1, 0.0)]
        [TestCase(double.NaN, 0.0)]
        [TestCase(1.0, double.NaN)]
        [TestCase(double.PositiveInfinity, 0.0)]
        public void A_speed_or_acceleration_that_is_no_motion_is_refused(double speed, double acceleration)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => motion.Engine(speed, acceleration));
        }

        [TestCase(0.0, 1.0, 1.0)]
        [TestCase(1.0, -1.0, 1.0)]
        [TestCase(1.0, 1.0, 0.0)]
        [TestCase(double.NaN, 1.0, 1.0)]
        public void Thresholds_that_are_not_positive_are_refused(double still, double change, double fullBank)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DartMotion(still, change, fullBank));
        }

        // ------------------------------------------------------------ the bank

        [Test]
        public void Flying_straight_is_level()
        {
            Assert.AreEqual(0.0, motion.Bank(0.0), Tolerance);
        }

        // Turn rates are counterclockwise seen from above, as the battlefield measures angles: a left turn
        // is positive and banks to the left, which the bank gives as negative.
        [Test]
        public void A_turn_to_the_left_banks_to_the_left()
        {
            Assert.That(motion.Bank(1.0), Is.LessThan(0.0));
        }

        [Test]
        public void A_turn_to_the_right_banks_to_the_right()
        {
            Assert.That(motion.Bank(-1.0), Is.GreaterThan(0.0));
        }

        [Test]
        public void The_bank_grows_with_the_turn_rate()
        {
            Assert.That(motion.Bank(-1.0), Is.GreaterThan(motion.Bank(-0.5)));
            Assert.AreEqual(0.5, motion.Bank(-DartMotion.DefaultFullBankTurnRate * 0.5), Tolerance);
        }

        [TestCase(1.0)]
        [TestCase(-1.0)]
        public void The_largest_bank_is_reached_at_the_full_bank_turn_rate(double side)
        {
            Assert.AreEqual(-side, motion.Bank(side * DartMotion.DefaultFullBankTurnRate), Tolerance);
        }

        [TestCase(1.0)]
        [TestCase(-1.0)]
        public void The_bank_never_goes_past_the_largest(double side)
        {
            Assert.AreEqual(-side, motion.Bank(side * DartMotion.DefaultFullBankTurnRate * 10.0), Tolerance);
        }

        [Test]
        public void A_turn_rate_that_is_no_number_is_refused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => motion.Bank(double.NaN));
        }
    }
}
