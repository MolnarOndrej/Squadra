using NUnit.Framework;
using Squadra.Training;

namespace Squadra.Tests
{
    /// <summary>
    /// The wait after a failed training, before the player may fly again: how long it lasts, how it counts down and when it
    /// is over.
    /// </summary>
    public class GroundingTests
    {
        [Test]
        public void A_player_who_has_not_failed_may_fly()
        {
            var grounding = new Grounding();

            Assert.AreEqual(0, grounding.SecondsLeft(0d));
            Assert.AreEqual(1d, grounding.Passed(0d));
        }

        [Test]
        public void The_wait_lasts_as_long_as_it_is_given()
        {
            var grounding = new Grounding();
            grounding.Begin(1000d, 300d);

            Assert.AreEqual(300, grounding.SecondsLeft(1000d));
            Assert.AreEqual(150, grounding.SecondsLeft(1150d));
            Assert.AreEqual(1, grounding.SecondsLeft(1299.99d), "a started second still counts");
            Assert.AreEqual(0, grounding.SecondsLeft(1300d));
            Assert.AreEqual(0, grounding.SecondsLeft(9999d));
        }

        [Test]
        public void A_whole_wait_never_reads_as_a_second_more()
        {
            // 1000.1 + 300 - 1000.1 is a hair over 300.
            for (int i = 0; i < 1000; i++)
            {
                double now = 1000d + i * 0.1d;
                var grounding = new Grounding();
                grounding.Begin(now, 300d);

                Assert.AreEqual(300, grounding.SecondsLeft(now), "from " + now);
            }
        }

        [Test]
        public void Failing_one_training_leaves_another_open()
        {
            var failed = new Grounding();
            var other = new Grounding();
            failed.Begin(100d, 300d);

            Assert.AreEqual(300, failed.SecondsLeft(100d));
            Assert.AreEqual(0, other.SecondsLeft(100d));
        }

        [Test]
        public void The_wait_passes_evenly_and_has_all_passed_as_it_ends()
        {
            var grounding = new Grounding();
            grounding.Begin(50d, 200d);

            Assert.AreEqual(0d, grounding.Passed(50d), 1e-9);
            Assert.AreEqual(0.25d, grounding.Passed(100d), 1e-9);
            Assert.AreEqual(0.75d, grounding.Passed(200d), 1e-9);
            Assert.That(grounding.Passed(249.9d), Is.LessThan(1d));
            Assert.AreEqual(1d, grounding.Passed(250d));
        }

        [Test]
        public void Another_failure_starts_the_wait_over()
        {
            var grounding = new Grounding();
            grounding.Begin(0d, 300d);
            grounding.Begin(400d, 300d);

            Assert.AreEqual(300, grounding.SecondsLeft(400d));
            Assert.AreEqual(0d, grounding.Passed(400d), 1e-9);
        }

        [TestCase(0d)]
        [TestCase(-5d)]
        public void A_wait_that_takes_no_time_is_over_at_once(double seconds)
        {
            var grounding = new Grounding();
            grounding.Begin(10d, seconds);

            Assert.AreEqual(0, grounding.SecondsLeft(10d));
            Assert.AreEqual(1d, grounding.Passed(10d));
        }
    }
}
