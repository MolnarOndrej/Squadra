using System;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>
    /// Exercises how a change of speed becomes a burst of thrust: paid out over the burst's length, adding up to
    /// the change, steady for a steady acceleration and the same whatever the steps are.
    /// </summary>
    public class ThrustBurstTests
    {
        const double Length = 0.1;

        // Shows the thrust over time in small steps and adds it up, for as long as the burst takes to die away.
        static double ShownOver(ThrustBurst burst, double seconds, double step)
        {
            double shown = 0;
            double previous = burst.Thrust;
            for (double t = 0; t < seconds; t += step)
            {
                double next = burst.Advance(step, 0);
                shown += (previous + next) * 0.5 * step;
                previous = next;
            }
            return shown;
        }

        [Test]
        public void A_change_at_once_becomes_a_burst_that_adds_up_to_the_change()
        {
            var burst = new ThrustBurst(Length);
            const double step = 1e-4;

            double first = burst.Advance(step, 2.0);
            double shown = first * step * 0.5 + ShownOver(burst, 20 * Length, step);

            Assert.That(first, Is.GreaterThan(0.0));
            Assert.AreEqual(2.0, shown, 2.0 * 1e-3);
            Assert.AreEqual(0.0, burst.Pending, 1e-6);
        }

        [Test]
        public void A_burst_dies_away_over_its_length()
        {
            var burst = new ThrustBurst(Length);
            const double step = 1e-4;
            double start = burst.Advance(step, 1.0);

            for (int i = 0; i < Math.Round(Length / step); i++) burst.Advance(step, 0);

            Assert.AreEqual(start / Math.E, burst.Thrust, start * 1e-2);
        }

        [Test]
        public void A_steady_acceleration_shows_a_steady_jet()
        {
            var burst = new ThrustBurst(Length);
            const double acceleration = 3.0, step = 1.0 / 60;

            double thrust = 0;
            for (int i = 0; i < 120; i++) thrust = burst.Advance(step, acceleration * step);
            double later = burst.Advance(step, acceleration * step);

            Assert.AreEqual(acceleration, thrust, 1e-6);
            Assert.AreEqual(thrust, later, 1e-9);
        }

        [Test]
        public void Braking_shows_thrust_the_other_way()
        {
            var burst = new ThrustBurst(Length);

            for (int i = 0; i < 10; i++) burst.Advance(0.01, 0.1);
            for (int i = 0; i < 40; i++) burst.Advance(0.01, -0.1);

            Assert.That(burst.Thrust, Is.LessThan(0.0));
        }

        // The same motion, a push for half a second then a hold, in steps of a thirtieth and of a hundred and
        // twentieth of a second: the thrust is the same at the moments both reach.
        [Test]
        public void The_same_motion_shows_the_same_thrust_whatever_the_steps()
        {
            var coarse = new ThrustBurst(Length);
            var fine = new ThrustBurst(Length);
            const double acceleration = 2.0;

            for (int i = 0; i < 15; i++) coarse.Advance(1.0 / 30, acceleration / 30);
            for (int i = 0; i < 60; i++) fine.Advance(1.0 / 120, acceleration / 120);
            Assert.AreEqual(coarse.Thrust, fine.Thrust, 1e-9);

            for (int i = 0; i < 3; i++) coarse.Advance(1.0 / 30, 0);
            for (int i = 0; i < 12; i++) fine.Advance(1.0 / 120, 0);
            Assert.AreEqual(coarse.Thrust, fine.Thrust, 1e-9);
        }

        [Test]
        public void A_step_that_takes_no_time_holds_the_thrust()
        {
            var burst = new ThrustBurst(Length);
            double thrust = burst.Advance(0.02, 1.0);

            Assert.AreEqual(thrust, burst.Advance(0, 0));
            Assert.AreEqual(thrust, burst.Advance(0, 0));
        }

        [Test]
        public void Clear_forgets_every_change()
        {
            var burst = new ThrustBurst(Length);
            burst.Advance(0.02, 1.0);

            burst.Clear();

            Assert.AreEqual(0.0, burst.Thrust);
            Assert.AreEqual(0.0, burst.Pending);
        }

        [TestCase(0.0)]
        [TestCase(-0.1)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void A_length_that_is_not_a_positive_number_is_rejected(double length)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ThrustBurst(length));
        }

        [TestCase(-0.01, 0.0)]
        [TestCase(double.NaN, 0.0)]
        [TestCase(double.PositiveInfinity, 0.0)]
        [TestCase(0.01, double.NaN)]
        [TestCase(0.01, double.NegativeInfinity)]
        public void Steps_and_changes_that_are_not_numbers_are_rejected(double deltaTime, double change)
        {
            var burst = new ThrustBurst(Length);

            Assert.Throws<ArgumentOutOfRangeException>(() => burst.Advance(deltaTime, change));
        }
    }
}
