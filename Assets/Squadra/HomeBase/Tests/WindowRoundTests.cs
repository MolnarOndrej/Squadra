using System;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class WindowRoundTests
    {
        static WindowRound Round() => new WindowRound(5, 8f, 2f);

        [Test]
        public void It_wipes_every_pane_on_the_way_out_and_on_the_way_back()
        {
            WindowRound round = Round();
            var wiped = new System.Collections.Generic.List<int>();
            bool before = false;
            for (double t = 0.0; t < round.Seconds; t += 0.05)
            {
                bool wipes = round.At(t, out float along, out _);
                if (wipes && !before) wiped.Add((int)Math.Round(along));
                before = wipes;
            }

            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 3, 2, 1 }, wiped);
            Assert.AreEqual(80.0, round.Seconds, 1e-9);
        }

        [Test]
        public void It_never_jumps_nor_jolts()
        {
            WindowRound round = Round();
            const double step = 0.02;
            round.At(0.0, out float along, out float high);
            float along2 = 0f;
            float high2 = 0f;
            for (double t = step; t < 2.0 * round.Seconds; t += step)
            {
                round.At(t, out float nowAlong, out float nowHigh);
                float speed = (nowAlong - along) / (float)step;
                float climb = (nowHigh - high) / (float)step;
                Assert.AreEqual(along2, speed, 0.06f, "along at " + t);
                Assert.AreEqual(high2, climb, 0.06f, "high at " + t);
                along = nowAlong;
                high = nowHigh;
                along2 = speed;
                high2 = climb;
            }
        }

        [Test]
        public void It_wipes_from_the_top_down_and_stays_on_its_pane()
        {
            WindowRound round = Round();
            float before = 1f;
            for (double t = 10.0; t < 18.0; t += 0.1)
            {
                Assert.IsTrue(round.At(t, out float along, out float high));
                Assert.LessOrEqual(high, before + 1e-5f);
                Assert.AreEqual(1f, along, 0.31f);
                before = high;
            }

            Assert.Less(before, 0.01f);
        }

        [Test]
        public void Any_time_is_on_its_round()
        {
            WindowRound round = Round();
            round.At(13.0, out float along, out float high);
            round.At(13.0 - 3.0 * round.Seconds, out float earlier, out float earlierHigh);
            Assert.AreEqual(along, earlier, 1e-4f);
            Assert.AreEqual(high, earlierHigh, 1e-4f);
            Assert.Throws<ArgumentOutOfRangeException>(() => new WindowRound(1, 8f, 2f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WindowRound(5, 0f, 2f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WindowRound(5, 8f, 0f));
        }
    }
}
