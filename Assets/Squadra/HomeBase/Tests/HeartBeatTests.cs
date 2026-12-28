using System;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class HeartBeatTests
    {
        static readonly HeartBeat Beat = new HeartBeat(12f, 2f, 2.5f, 15f);

        [Test]
        public void It_runs_down_the_heart_first_and_then_out_along_the_roads()
        {
            Beat.At(1.0, out float sunk, out float swell, out float front, out float strength);
            Assert.AreEqual(0.5f, sunk, 1e-5f);
            Assert.AreEqual(0.5f, swell, 1e-5f);
            Assert.AreEqual(0f, front);
            Assert.AreEqual(0f, strength);

            Beat.At(4.0, out sunk, out swell, out front, out strength);
            Assert.AreEqual(1f, sunk);
            Assert.AreEqual(0f, swell, 1e-5f);
            Assert.AreEqual(5f, front, 1e-4f);
            Assert.AreEqual(1f, strength);
        }

        [Test]
        public void It_is_gone_by_the_end_of_the_roads_and_rests_until_the_next()
        {
            Beat.At(7.999, out _, out _, out _, out float strength);
            Assert.AreEqual(0f, strength, 0.01f);
            for (double t = 8.0; t < 12.0; t += 0.25)
            {
                Beat.At(t, out _, out float swell, out _, out strength);
                Assert.AreEqual(0f, swell, 1e-5f);
                Assert.AreEqual(0f, strength);
            }

            Beat.At(13.0, out float sunk, out _, out _, out _);
            Assert.AreEqual(0.5f, sunk, 1e-5f);
        }

        [Test]
        public void Its_glow_never_jumps()
        {
            const double Step = 1.0 / 120.0;
            Beat.At(0.0, out _, out float before, out _, out _);
            for (double t = Step; t < 24.0; t += Step)
            {
                Beat.At(t, out _, out float swell, out float front, out float strength);
                Assert.Less(Math.Abs(swell - before), 0.02f, "at " + t);
                // Out on the roads it thins out before they end.
                if (front > 12f) Assert.Less(strength, 0.6f);
                before = swell;
            }
        }

        [Test]
        public void Before_its_first_beat_it_rests()
        {
            Beat.At(-0.5, out float sunk, out float swell, out float front, out float strength);

            Assert.AreEqual(0f, sunk + swell + front + strength);
        }

        [Test]
        public void A_beat_never_starts_before_the_last_one_is_over()
        {
            Assert.AreEqual(12.0, Beat.Seconds);
            Assert.AreEqual(8.0, new HeartBeat(3f, 2f, 2.5f, 15f).Seconds, 1e-6);
            Assert.Throws<ArgumentOutOfRangeException>(() => new HeartBeat(12f, 0f, 1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HeartBeat(12f, 1f, float.NaN, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HeartBeat(12f, 1f, 1f, -1f));
        }
    }
}
