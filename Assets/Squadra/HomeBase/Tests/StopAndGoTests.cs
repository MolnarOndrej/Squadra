using System;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class StopAndGoTests
    {
        const int Stops = 6;
        static readonly StopAndGo Tram = new StopAndGo(16f, 6f);

        [Test]
        public void It_waits_at_every_stop()
        {
            for (int leg = 0; leg < 2 * Stops; leg++)
            {
                double arrived = leg * 22.0 + 16.0;
                float there = (leg + 1) % Stops;

                Assert.AreEqual(there, Tram.At(arrived + 0.01, Stops) % Stops, 1e-4f);
                Assert.AreEqual(there, Tram.At(arrived + 5.9, Stops) % Stops, 1e-4f);
            }
        }

        [Test]
        public void It_never_goes_back_nor_jumps()
        {
            float before = Tram.At(0.0, Stops);
            for (double t = 0.05; t < 22.0 * Stops * 2; t += 0.05)
            {
                float now = Tram.At(t, Stops);
                float step = now - before;
                if (step < -Stops / 2f) step += Stops;

                Assert.GreaterOrEqual(step, -1e-4f, "at " + t);
                Assert.LessOrEqual(step, 0.01f, "at " + t);
                before = now;
            }
        }

        [Test]
        public void It_sets_off_and_halts_gently()
        {
            float first = Tram.At(0.5, Stops);
            float middle = Tram.At(8.5, Stops) - Tram.At(8.0, Stops);
            float last = 1f - Tram.At(15.5, Stops);

            Assert.Less(first, middle * 0.2f);
            Assert.AreEqual(first, last, 1e-4f);
        }

        [Test]
        public void It_stays_on_the_line_and_exact_after_days()
        {
            double days = 22.0 * Stops * 10000;

            Assert.AreEqual(Tram.At(7.0, Stops), Tram.At(days + 7.0, Stops), 1e-3f);
            for (double t = days; t < days + 22.0 * Stops; t += 0.37)
                Assert.That(Tram.At(t, Stops), Is.InRange(0f, Stops - 1e-7f));
        }

        [Test]
        public void A_ride_takes_time()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new StopAndGo(0f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StopAndGo(1f, -1f));
        }
    }
}
