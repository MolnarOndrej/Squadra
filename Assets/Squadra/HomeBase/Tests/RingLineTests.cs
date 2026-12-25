using System;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class RingLineTests
    {
        const float Radius = 9.374f;
        const float Turn = 2f * MathF.PI;
        // The base's own, in degrees.
        static readonly float[] Degrees = { 9.6f, 61.6f, 102f, 134.3f, 159.4f, 181.4f, 214.4f, 242.9f, 302.1f };

        static RingLine Line(float wait = 5f)
        {
            var angles = new float[Degrees.Length];
            for (int i = 0; i < angles.Length; i++) angles[i] = Degrees[i] * MathF.PI / 180f;
            return new RingLine(angles, Radius, 0.75f, 3f, wait);
        }

        static float Ahead(float from, float to) => ((to - from) % Turn + Turn) % Turn;

        [Test]
        public void It_waits_at_every_stop_wherever_that_is()
        {
            RingLine line = Line();
            int waits = 0;
            float before = line.At(0.0);
            bool stood = false;
            for (double t = 0.05; t < line.RoundSeconds; t += 0.05)
            {
                float at = line.At(t);
                bool stands = Ahead(before, at) < 1e-6f;
                if (stands && !stood)
                {
                    float nearest = 360f;
                    foreach (float stop in Degrees) nearest = MathF.Min(nearest, MathF.Abs(stop - at * 180f / MathF.PI));
                    Assert.Less(nearest, 0.05f);
                    waits++;
                }

                stood = stands;
                before = at;
            }

            Assert.AreEqual(Degrees.Length, waits);
        }

        [Test]
        public void It_never_jumps_nor_goes_back_nor_jolts()
        {
            RingLine line = Line();
            const double step = 0.05;
            float before = line.At(0.0);
            float speed = 0f;
            for (double t = step; t < 2.0 * line.RoundSeconds; t += step)
            {
                float at = line.At(t);
                float now = Ahead(before, at) * Radius / (float)step;
                Assert.Less(now, 0.76f);
                // The hardest pull is 1.5 times the even one.
                Assert.Less(MathF.Abs(now - speed), 0.75f / 3f * 1.5f * (float)step + 0.004f);
                before = at;
                speed = now;
            }
        }

        [Test]
        public void Three_trams_a_third_of_the_round_apart_never_meet()
        {
            RingLine line = Line();
            for (double t = 0.0; t < line.RoundSeconds; t += 0.1)
            {
                float gap = Ahead(line.At(t - line.RoundSeconds / 3.0), line.At(t)) * Radius;
                Assert.Greater(gap, 4f * 0.56f + 0.5f);
            }
        }

        [Test]
        public void A_leg_too_short_for_full_speed_is_ridden_gently_all_the_same()
        {
            var line = new RingLine(new[] { 0f, 0.1f }, Radius, 0.75f, 3f, 5f);

            Assert.AreEqual(0.05f, line.At(5.0 + 3.0), 1e-4f);
            Assert.AreEqual(0.1f, line.At(5.0 + 6.0 + 2.0), 1e-4f);
        }

        [Test]
        public void A_line_needs_stops_and_speed()
        {
            Assert.Throws<ArgumentException>(() => new RingLine(new[] { 1f }, Radius, 1f, 3f, 5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RingLine(new[] { 1f, 2f }, Radius, 0f, 3f, 5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RingLine(new[] { 1f, 2f }, Radius, 1f, 0f, 5f));
        }

        [Test]
        public void A_stop_expects_a_tram_as_it_slows_down_and_lets_go_of_it_as_it_leaves()
        {
            var stops = new[] { 0f, 2f, 4f };
            var line = new RingLine(stops, 9f, 0.75f, 3f, 5f);

            float before = 1f;
            for (double t = 0.0; t < line.RoundSeconds; t += 0.05)
            {
                float stop = line.StopNear(t, out float there);
                Assert.AreEqual(before, there, 0.03f, "at " + t);
                before = there;
                CollectionAssert.Contains(stops, stop);
                if (there <= 0f) continue;

                float off = Math.Abs(line.At(t) - stop);
                Assert.Less(Math.Min(off, 2f * (float)Math.PI - off) * 9f, 0.5f * 0.75f * 3f + 0.01f);
            }
        }

        [Test]
        public void A_stop_is_lit_fully_while_the_tram_stands_there()
        {
            var line = new RingLine(new[] { 0f, 2f, 4f }, 9f, 0.75f, 3f, 5f);

            Assert.AreEqual(0f, line.StopNear(2.5, out float there));
            Assert.AreEqual(1f, there);
            line.StopNear(5.0 + 3.0, out there);
            Assert.AreEqual(0f, there, 1e-5f);
        }
    }
}
