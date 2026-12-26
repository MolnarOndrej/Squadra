using System;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>Exercises how many hulls show a side of a battle.</summary>
    public class BattleHullsTests
    {
        [Test]
        public void A_side_that_is_wiped_out_loses_its_hulls_evenly()
        {
            var hulls = new BattleHulls(150, 0, 52, 0);
            Assert.That(hulls.Of(150), Is.EqualTo(52));
            Assert.That(hulls.Of(75), Is.EqualTo(26));
            Assert.That(hulls.Of(15), Is.EqualTo(6));
            Assert.That(hulls.Of(1), Is.EqualTo(1), "the last hull goes with the last Dart");
            Assert.That(hulls.Of(0), Is.Zero);
        }

        [Test]
        public void The_other_side_ends_with_as_many_as_show_it_afterwards()
        {
            var hulls = new BattleHulls(210, 60, 58, 39);
            Assert.That(hulls.Of(210), Is.EqualTo(58));
            Assert.That(hulls.Of(135), Is.InRange(48, 49));
            Assert.That(hulls.Of(60), Is.EqualTo(39));
        }

        [Test]
        public void Few_Darts_are_shown_one_by_one([Range(0, 5)] int lost)
        {
            Assert.That(new BattleHulls(12, 7, 12, 7).Of(12 - lost), Is.EqualTo(12 - lost));
            Assert.That(new BattleHulls(5, 0, 5, 0).Of(5 - lost), Is.EqualTo(5 - lost));
        }

        [Test]
        public void Nobody_ever_appears_during_the_losses()
        {
            // After another fleet has joined, fewer hulls may be there than would show so many Darts otherwise.
            var hulls = new BattleHulls(140, 49, 40, 41);
            int before = 40;
            for (int darts = 140; darts >= 49; darts--)
            {
                Assert.That(hulls.Of(darts), Is.LessThanOrEqualTo(before));
                before = hulls.Of(darts);
            }
        }

        [TestCase(5, 0, 5, 0)]
        [TestCase(34, 10, 34, 10)]
        [TestCase(210, 60, 58, 40)]
        [TestCase(12, 0, 12, 0)]
        [TestCase(40, 28, 34, 26)]
        [TestCase(2000, 1500, 64, 64)]
        public void It_is_known_after_how_many_losses_the_next_hulls_go(int start, int left, int hulls, int hullsLeft)
        {
            var side = new BattleHulls(start, left, hulls, hullsLeft);
            for (int darts = start; darts >= left; darts--)
            {
                for (int fewer = 1; fewer <= side.Of(darts) - hullsLeft; fewer++)
                {
                    int losses = side.LossesUntil(darts, fewer);
                    Assert.That(losses, Is.InRange(1, darts - left));
                    Assert.That(side.Of(darts) - side.Of(darts - losses), Is.GreaterThanOrEqualTo(fewer), $"{fewer} fewer than of {darts}");
                    if (losses > 1) Assert.That(side.Of(darts) - side.Of(darts - losses + 1), Is.LessThan(fewer), "and no sooner");
                }
                Assert.That(side.LossesUntil(darts, side.Of(darts) - hullsLeft + 1), Is.Zero, "those who are left never go");
            }
        }
    }
}
