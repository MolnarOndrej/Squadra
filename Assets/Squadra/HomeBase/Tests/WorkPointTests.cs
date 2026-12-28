using System.Numerics;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class WorkPointTests
    {
        [Test]
        public void A_drone_stands_before_its_plate_and_looks_at_it()
        {
            var point = new WorkPoint(new Vector3(1f, 2f, 3f), Vector3.UnitZ, Vector3.UnitY);

            Assert.AreEqual(-Vector3.UnitZ, point.Front);
            Assert.AreEqual(point.Middle, point.Stand + point.Front * WorkPoint.HoldsAhead - Vector3.UnitY * WorkPoint.HoldsBelow);
        }

        [Test]
        public void On_its_way_along_a_seam_it_stays_near_the_corners_of_its_room()
        {
            var point = new WorkPoint(Vector3.Zero, Vector3.UnitZ, Vector3.UnitY);
            for (int seam = 0; seam < PlateSeam.Edges; seam++)
            {
                WorkRoom room = point.Room(seam);
                for (int i = 0; i <= 10; i++)
                {
                    Vector3 at = point.Stand + point.Follow(seam, i / 10f);
                    // Half a seam at most, so whoever keeps a berth of 0.4 from the corners keeps 0.38 from it.
                    Assert.IsFalse(room.Keeps(0.125f, at));
                }
            }
        }

        [Test]
        public void Every_seam_runs_along_another_edge_and_the_drone_stays_below_its_torch()
        {
            for (int seam = 0; seam < PlateSeam.Edges; seam++)
            {
                Assert.AreNotEqual(PlateSeam.Torch(seam, 0.5f), PlateSeam.Torch(seam + 1, 0.5f));
                Assert.Less(PlateSeam.Follow(seam, 0.5f).Y, PlateSeam.Torch(seam, 0.5f).Y);
                Assert.AreEqual(PlateSeam.Torch(seam, 0.3f), PlateSeam.Torch(seam + PlateSeam.Edges, 0.3f));
            }
        }
    }
}
