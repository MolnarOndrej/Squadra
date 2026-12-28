using System;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class NozzleMoveTests
    {
        static readonly NozzleMove Move = new NozzleMove(3f, 0.4f);

        [Test]
        public void It_goes_from_one_rest_to_the_other()
        {
            Assert.AreEqual(0.0, Move.At(-1.0));
            Assert.AreEqual(0.0, Move.At(0.0));
            Assert.AreEqual(0.5, Move.At(1.5), 1e-9);
            Assert.AreEqual(1.0, Move.At(3.0));
            Assert.AreEqual(1.0, Move.At(9.0));
        }

        [Test]
        public void Its_speed_never_jumps()
        {
            const double step = 0.001;
            double before = 0.0;
            for (double t = -0.1; t < 3.2; t += step)
            {
                double speed = (Move.At(t + step) - Move.At(t)) / step;
                Assert.GreaterOrEqual(speed, -1e-9, "at " + t);
                Assert.AreEqual(before, speed, 0.0025, "at " + t);
                before = speed;
            }
        }

        [Test]
        public void One_burst_starts_it_and_one_as_strong_stops_it()
        {
            Assert.AreEqual(1.0, Move.PushAt(0.2), 1e-6);
            Assert.AreEqual(0.0, Move.PushAt(0.5));
            Assert.AreEqual(0.0, Move.PushAt(2.5));
            Assert.AreEqual(-1.0, Move.PushAt(2.8), 1e-6);
            Assert.AreEqual(0.0, Move.PushAt(-0.1));
            Assert.AreEqual(0.0, Move.PushAt(3.1));
        }

        [Test]
        public void The_push_it_shows_is_the_one_that_moves_it()
        {
            const double step = 0.01;
            double most = 0.0;
            for (double t = 0.05; t < 0.36; t += step) most = Math.Max(most, Speeding(t, step));
            for (double t = 0.05; t < 2.95; t += step) Assert.AreEqual(Move.PushAt(t), Speeding(t, step) / most, 0.05, "at " + t);
        }

        static double Speeding(double t, double step) => Move.At(t + step) - 2.0 * Move.At(t) + Move.At(t - step);

        [Test]
        public void A_move_takes_time_and_has_room_for_both_bursts()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new NozzleMove(0f, 0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new NozzleMove(1f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new NozzleMove(1f, 0.6f));
        }
    }
}
