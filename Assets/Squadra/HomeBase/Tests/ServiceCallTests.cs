using System;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class ServiceCallTests
    {
        const double Stands = 37.5;
        const double After = 3.0;
        const double Before = 5.0;
        const double Ride = 9.0;

        static readonly ServiceCall Call = new ServiceCall(Stands, After, Before, Ride);

        [Test]
        public void Nobody_leaves_the_edge_while_the_pair_is_out_or_moves_on_its_nozzles()
        {
            foreach (double standing in new[] { -80.0, -1.0, 0.0, After, Stands - Before, Stands - 1.0, Stands, Stands + 40.0 })
                Assert.AreEqual(0f, Call.At(standing), 1e-6f, "at " + standing);
        }

        [Test]
        public void They_are_with_the_Darts_in_between()
        {
            Assert.AreEqual(1f, Call.At(After + Ride), 1e-6f);
            Assert.AreEqual(1f, Call.At(Stands - Before - Ride), 1e-6f);
            Assert.IsFalse(Call.Done(After + Ride));
            Assert.IsTrue(Call.Done(Stands - Before - Ride));
        }

        [Test]
        public void They_never_jump()
        {
            float before = Call.At(-1.0);
            for (double t = -1.0; t < Stands + 1.0; t += 0.05)
            {
                float now = Call.At(t);
                Assert.Less(Math.Abs(now - before), 1.6 * 0.05 / Ride, "at " + t);
                before = now;
            }
        }

        [Test]
        public void They_need_the_time_for_both_ways()
        {
            Assert.Throws<ArgumentException>(() => new ServiceCall(20.0, After, Before, Ride));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ServiceCall(Stands, After, Before, 0.0));
        }
    }
}
