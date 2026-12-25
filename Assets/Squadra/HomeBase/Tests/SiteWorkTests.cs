using System;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class SiteWorkTests
    {
        [Test]
        public void Bare_points_go_out_in_order_and_to_one_drone_each()
        {
            var site = new SiteWork(3);

            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(site.TryTakeBare(0, out int point));
                Assert.AreEqual(i, point);
            }

            Assert.IsFalse(site.TryTakeBare(0, out int none));
            Assert.AreEqual(-1, none);
        }

        [Test]
        public void Drones_that_start_apart_work_apart_and_each_goes_on_from_there()
        {
            var site = new SiteWork(6);

            Assert.IsTrue(site.TryTakeBare(0, out int one));
            Assert.IsTrue(site.TryTakeBare(4, out int other));
            Assert.AreEqual(0, one);
            Assert.AreEqual(4, other);

            Assert.IsTrue(site.TryTakeBare(4, out other));
            Assert.AreEqual(5, other);
            Assert.IsTrue(site.TryTakeBare(4, out other));
            Assert.AreEqual(1, other);
        }

        [Test]
        public void Only_plates_that_are_on_get_seams_and_never_the_same_one_twice_in_a_row()
        {
            var site = new SiteWork(3);
            Assert.IsFalse(site.TryTakePlaced(-1, out _));

            site.Place(0);
            site.Place(2);
            Assert.IsTrue(site.TryTakePlaced(0, out int point));
            Assert.AreEqual(2, point);
            Assert.IsFalse(site.TryTakePlaced(0, out _));

            site.Leave(2);
            Assert.IsTrue(site.TryTakePlaced(2, out point));
            Assert.AreEqual(0, point);
        }

        [Test]
        public void Coming_back_keeps_the_plates_and_gives_out_the_rest_again()
        {
            var site = new SiteWork(3);
            site.TryTakeBare(0, out int first);
            site.Place(first);
            site.TryTakeBare(0, out _);

            site.Resume();

            Assert.AreEqual(1, site.Placed);
            Assert.IsTrue(site.IsPlaced(0));
            Assert.IsTrue(site.TryTakeBare(0, out int again));
            Assert.AreEqual(1, again);
        }

        [Test]
        public void A_plate_counts_once()
        {
            var site = new SiteWork(2);
            site.Place(1);
            site.Place(1);

            Assert.AreEqual(1, site.Placed);
            Assert.Throws<ArgumentOutOfRangeException>(() => new SiteWork(0));
        }
    }
}
