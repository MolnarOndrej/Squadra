using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class BuilderShiftTests
    {
        [Test]
        public void It_brings_a_plate_and_welds_seams_before_the_next()
        {
            var site = new SiteWork(6);
            for (int i = 0; i < 3; i++) site.Place(i);
            var shift = new BuilderShift(site, 0);

            shift.Next();
            Assert.AreEqual(BuilderTask.Fetch, shift.Task);
            Assert.AreEqual(3, shift.Point);
            shift.Next();
            Assert.AreEqual(BuilderTask.Place, shift.Task);
            Assert.AreEqual(3, shift.Point);
            Assert.IsFalse(site.IsPlaced(3));

            for (int i = 0; i < BuilderShift.SeamsAfterPlate; i++)
            {
                shift.Next();
                Assert.AreEqual(BuilderTask.Weld, shift.Task);
                Assert.IsTrue(site.IsPlaced(3));
            }

            shift.Next();
            Assert.AreEqual(BuilderTask.Fetch, shift.Task);
            Assert.AreEqual(4, shift.Point);
        }

        [Test]
        public void The_first_plates_have_no_seams_to_wait_for()
        {
            var shift = new BuilderShift(new SiteWork(2), 0);

            shift.Next();
            shift.Next();
            shift.Next();

            Assert.AreEqual(BuilderTask.Fetch, shift.Task);
            Assert.AreEqual(1, shift.Point);
        }

        [Test]
        public void A_crew_never_shares_a_point_and_carries_nothing_once_all_plates_are_on()
        {
            var site = new SiteWork(7);
            var crew = new[] { new BuilderShift(site, 0), new BuilderShift(site, 0), new BuilderShift(site, 0) };
            for (int turn = 0; turn < 60; turn++)
            {
                foreach (BuilderShift shift in crew) shift.Next();

                Assert.AreNotEqual(crew[0].Point, crew[1].Point);
                Assert.AreNotEqual(crew[1].Point, crew[2].Point);
                Assert.AreNotEqual(crew[2].Point, crew[0].Point);
            }

            Assert.AreEqual(7, site.Placed);
            foreach (BuilderShift shift in crew) Assert.AreEqual(BuilderTask.Weld, shift.Task);
        }

        [Test]
        public void A_drone_without_anything_to_do_waits_and_goes_on_later()
        {
            var site = new SiteWork(1);
            var first = new BuilderShift(site, 0);
            var second = new BuilderShift(site, 0);
            first.Next();
            second.Next();
            Assert.AreEqual(BuilderTask.Wait, second.Task);

            first.Next();
            first.Next();
            second.Next();
            Assert.AreEqual(BuilderTask.Weld, second.Task);
            Assert.AreEqual(BuilderTask.Wait, first.Task);
        }
    }
}
