using System;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class SeamHeatTests
    {
        [Test]
        public void It_is_hot_under_the_torch_and_cools_behind_it()
        {
            var seam = new SeamHeat(5);
            for (int i = 0; i <= 100; i++) seam.Advance(0.01f, 1f, i / 100f);

            Assert.AreEqual(1f, seam[4], 1e-4f);
            for (int i = 0; i < 3; i++) Assert.Less(seam[i], seam[i + 1]);
            Assert.AreEqual(0.55f, seam[0], 0.03f);
        }

        [Test]
        public void The_glow_under_the_torch_is_as_bright_between_two_points()
        {
            var seam = new SeamHeat(8);
            for (int i = 0; i <= 70; i++)
            {
                float along = i / 70f;
                seam.Advance(0.01f, 1f, along);
                // Blended from the points on both sides, as the shader does.
                int before = Math.Min((int)(along * 7f), 6);
                float share = along * 7f - before;
                Assert.Greater(seam[before] + (seam[before + 1] - seam[before]) * share, 0.93f, "at " + along);
            }
        }

        [Test]
        public void It_is_cold_again_within_two_seconds_of_the_torch_going_out()
        {
            var seam = new SeamHeat(8);
            seam.Advance(0.02f, 1f, 0.5f);
            Assert.IsTrue(seam.Glows);

            seam.Advance(1.9f, 0f, 0.5f);
            Assert.IsTrue(seam.Glows);
            seam.Advance(0.11f, 0f, 0.5f);
            Assert.IsFalse(seam.Glows);
            for (int i = 0; i < 8; i++) Assert.AreEqual(0f, seam[i]);
        }

        [Test]
        public void One_long_wait_cools_it_like_many_short_ones()
        {
            var once = new SeamHeat(4);
            var often = new SeamHeat(4);
            once.Advance(0f, 1f, 1f);
            often.Advance(0f, 1f, 1f);

            once.Advance(1.2f, 0f, 1f);
            for (int i = 0; i < 120; i++) often.Advance(0.01f, 0f, 1f);

            Assert.AreEqual(once[3], often[3], 1e-4f);
        }

        [Test]
        public void A_new_seam_is_cold()
        {
            var seam = new SeamHeat(3);
            Assert.IsFalse(seam.Glows);
            seam.Advance(0.1f, 1f, 0f);

            seam.Begin();

            Assert.IsFalse(seam.Glows);
            Assert.AreEqual(0f, seam[0]);
            Assert.Throws<ArgumentOutOfRangeException>(() => new SeamHeat(1));
        }
    }
}
