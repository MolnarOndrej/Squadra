using System;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class ShuttleRoundTests
    {
        static readonly ShuttleRound Round = new ShuttleRound(30f, 10f, 4f, 12f);

        [TestCase(0.0, ShuttleState.Away, 0f)]
        [TestCase(15.0, ShuttleState.Away, 0.5f)]
        [TestCase(35.0, ShuttleState.Coming, 0.5f)]
        [TestCase(41.0, ShuttleState.Landing, 0.25f)]
        [TestCase(50.0, ShuttleState.Standing, 0.5f)]
        [TestCase(57.0, ShuttleState.Lifting, 0.25f)]
        [TestCase(65.0, ShuttleState.Leaving, 0.5f)]
        [TestCase(85.0, ShuttleState.Away, 0.5f)]
        public void It_comes_stands_and_leaves(double seconds, ShuttleState expected, float expectedShare)
        {
            ShuttleState state = Round.At(seconds, out float share);

            Assert.AreEqual(expected, state);
            Assert.AreEqual(expectedShare, share, 1e-4f);
        }

        [Test]
        public void Every_part_of_the_round_starts_where_the_last_one_ended()
        {
            Assert.AreEqual(70f, Round.Length);

            ShuttleState before = Round.At(0.0, out float reached);
            for (double t = 0.05; t < 140.0; t += 0.05)
            {
                ShuttleState now = Round.At(t, out float share);
                if (now == before)
                {
                    Assert.GreaterOrEqual(share, reached, "at " + t);
                }
                else
                {
                    Assert.AreEqual(((int)before + 1) % 6, (int)now, "at " + t);
                    Assert.Greater(reached, 0.98f, "at " + t);
                    Assert.Less(share, 0.02f, "at " + t);
                }

                before = now;
                reached = share;
            }
        }

        [Test]
        public void It_tells_when_it_touches_down()
        {
            Assert.AreEqual(44.0, Round.LandsAt, 1e-9);
            Assert.AreEqual(ShuttleState.Landing, Round.At(Round.LandsAt - 0.01, out _));
            Assert.AreEqual(ShuttleState.Standing, Round.At(Round.LandsAt + 0.01, out _));
        }

        [Test]
        public void Flying_takes_time()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ShuttleRound(1f, 0f, 1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ShuttleRound(1f, 1f, 0f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ShuttleRound(-1f, 1f, 1f, 1f));
        }
    }
}
