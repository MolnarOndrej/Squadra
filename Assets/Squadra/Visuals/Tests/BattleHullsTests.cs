using System;
using System.Collections.Generic;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>Exercises how many hulls show each side of a battle.</summary>
    public class BattleHullsTests
    {
        [Test]
        public void A_side_that_is_wiped_out_loses_its_hulls_evenly()
        {
            var hulls = new BattleHulls(210, 58, 150, 52, 39);
            Assert.That(hulls.Arriving(150), Is.EqualTo(52));
            Assert.That(hulls.Arriving(75), Is.EqualTo(26));
            Assert.That(hulls.Arriving(15), Is.EqualTo(6));
            Assert.That(hulls.Arriving(1), Is.EqualTo(1), "the last hull goes with the last Dart");
            Assert.That(hulls.Arriving(0), Is.Zero);
        }

        [Test]
        public void The_other_side_ends_with_as_many_as_show_it_afterwards()
        {
            var hulls = new BattleHulls(210, 58, 150, 52, 39);
            Assert.That(hulls.Stationed(210), Is.EqualTo(58));
            Assert.That(hulls.Stationed(135), Is.InRange(48, 49));
            Assert.That(hulls.Stationed(60), Is.EqualTo(39));
        }

        [Test]
        public void Few_Darts_are_shown_one_by_one([Range(0, 5)] int lost)
        {
            var hulls = new BattleHulls(12, 12, 5, 5, 7);
            Assert.That(hulls.Stationed(12 - lost), Is.EqualTo(12 - lost));
            Assert.That(hulls.Arriving(5 - lost), Is.EqualTo(5 - lost));
        }

        [Test]
        public void Equal_sides_both_go_to_nothing()
        {
            var hulls = new BattleHulls(200, 57, 200, 57, 0);
            Assert.That(hulls.Stationed(100), Is.EqualTo(29));
            Assert.That(hulls.Stationed(0), Is.Zero);
            Assert.That(hulls.Arriving(0), Is.Zero);
        }

        [Test]
        public void Nobody_ever_appears_during_the_losses()
        {
            // After another fleet has joined, fewer hulls may be there than would show so many Darts otherwise.
            var hulls = new BattleHulls(140, 40, 91, 38, 41);
            int stationed = 40, arriving = 38;
            for (int lost = 0; lost <= 91; lost++)
            {
                Assert.That(hulls.Stationed(140 - lost), Is.LessThanOrEqualTo(stationed));
                Assert.That(hulls.Arriving(91 - lost), Is.LessThanOrEqualTo(arriving));
                stationed = hulls.Stationed(140 - lost);
                arriving = hulls.Arriving(91 - lost);
            }
        }

        [Test]
        public void It_holds_as_long_as_they_only_fall_in_pairs()
        {
            var hulls = new BattleHulls(210, 58, 150, 52, 39);
            Assert.That(hulls.Holds(210, 150));
            Assert.That(hulls.Holds(180, 120));
            Assert.That(hulls.Holds(180, 136), Is.False, "another fleet has joined");
            Assert.That(hulls.Holds(166, 120), Is.False, "some have been taken away");
            Assert.That(default(BattleHulls).Holds(0, 0), Is.False);
        }

        [TestCase(5, 5, 5, 5, 0)]
        [TestCase(24, 34, 24, 34, 10)]
        [TestCase(150, 210, 52, 58, 40)]
        [TestCase(40, 12, 34, 12, 26)]
        public void It_is_known_when_the_next_hulls_go(int stationed, int arriving, int stationedHulls, int arrivingHulls, int survivors)
        {
            var hulls = new BattleHulls(stationed, stationedHulls, arriving, arrivingHulls, survivors);
            const double Every = 0.1;
            int pairs = Math.Min(stationed, arriving);
            var falls = new List<float>();
            for (int lost = 0; lost < pairs; lost++)
            {
                foreach (bool defends in new[] { true, false })
                {
                    int Left(int gone) => defends ? hulls.Stationed(stationed - gone) : hulls.Arriving(arriving - gone);
                    if (defends) hulls.StationedFalls(stationed - lost, 0.04, Every, 0.5f, falls);
                    else hulls.ArrivingFalls(arriving - lost, 0.04, Every, 0.5f, falls);
                    var expected = new List<float>();
                    for (int k = 0; k < 5 && lost + k < pairs; k++)
                        for (int gone = Left(lost + k) - Left(lost + k + 1); gone > 0; gone--) expected.Add((float)(0.04 + k * Every));
                    Assert.That(falls, Is.EqualTo(expected).Within(1e-4f), $"after {lost} pairs");
                }
            }
        }
    }
}
