using System;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class PulseRoundTests
    {
        [Test]
        public void A_pulse_spreads_evenly_and_is_gone_before_the_next()
        {
            var ripple = new PulseRound(0.5f, 1.5f, 5f, 1);

            Assert.AreEqual(0, ripple.At(1.0, out float front, out float strength));
            Assert.AreEqual(0.5f, front, 1e-4f);
            Assert.AreEqual(1f, strength, 1e-4f);

            ripple.At(2.9, out _, out strength);
            Assert.Less(strength, 0.05f);

            Assert.AreEqual(0, ripple.At(4.9, out front, out strength));
            Assert.AreEqual(1.5f, front, 1e-4f);
            Assert.AreEqual(0f, strength, 1e-4f);

            Assert.AreEqual(1, ripple.At(5.1, out front, out strength));
            Assert.AreEqual(0.05f, front, 1e-4f);
            Assert.AreEqual(1f, strength, 1e-4f);
        }

        [Test]
        public void The_pulses_of_a_burst_follow_each_other_and_then_pause()
        {
            var burst = new PulseRound(4f, 2f, 4f, 3);

            Assert.AreEqual(1.5f, burst.BurstSeconds, 1e-4f);
            for (int shot = 0; shot < 3; shot++)
            {
                Assert.AreEqual(shot, burst.At(shot * 0.5 + 0.1, out float front, out _));
                Assert.AreEqual(0.4f, front, 1e-3f);
            }

            Assert.AreEqual(2, burst.At(3.0, out _, out float paused));
            Assert.AreEqual(0f, paused, 1e-4f);
            Assert.AreEqual(3, burst.At(4.1, out _, out _));
        }

        [Test]
        public void A_burst_tells_how_long_it_still_runs()
        {
            var burst = new PulseRound(4f, 2f, 4f, 3);

            Assert.AreEqual(1.5f, burst.LeftAt(0.0), 1e-4f, "about to start");
            Assert.AreEqual(0.4f, burst.LeftAt(1.1), 1e-4f, "in its last pulse");
            Assert.AreEqual(0f, burst.LeftAt(1.6), "in the pause");
            Assert.AreEqual(0f, burst.LeftAt(3.9), "in the pause");
            Assert.AreEqual(1f, burst.LeftAt(4.5), 1e-4f, "in the next burst");
        }

        [Test]
        public void A_burst_longer_than_its_round_is_not_cut_short()
        {
            var slow = new PulseRound(1f, 2f, 1f, 2);

            Assert.AreEqual(1, slow.At(3.9, out float front, out _));
            Assert.AreEqual(1.9f, front, 1e-3f);
            Assert.AreEqual(2, slow.At(4.1, out _, out _));
        }

        [Test]
        public void A_pulse_that_gets_nowhere_is_turned_down()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PulseRound(0f, 1f, 1f, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PulseRound(1f, 0f, 1f, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PulseRound(1f, 1f, 1f, 0));
        }
    }
}
