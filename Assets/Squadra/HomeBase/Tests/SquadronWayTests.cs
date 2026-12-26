using System;
using System.Numerics;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class SquadronWayTests
    {
        static readonly Vector3 From = new Vector3(-2f, 1f, 20f);
        static readonly Vector3 Corner = new Vector3(9f, 3f, 18f);
        static readonly Vector3 To = new Vector3(20f, 7f, 1f);

        static SquadronWay Way(float bend = 16f) => new SquadronWay(From, Corner, To, bend, 2.5f, 0.8f);

        [TestCase(16f)]
        [TestCase(500f)]
        public void It_leads_from_the_first_point_to_the_last(float bend)
        {
            SquadronWay way = Way(bend);

            way.At(0.0, out Vector3 start, out Vector3 sets);
            way.At(way.Length, out Vector3 end, out Vector3 arrives);

            Assert.Less(Vector3.Distance(From, start), 1e-3f);
            Assert.Less(Vector3.Distance(To, end), 1e-3f);
            Assert.Less(Vector3.Distance(Vector3.Normalize(Corner - From), sets), 1e-4f);
            Assert.Less(Vector3.Distance(Vector3.Normalize(To - Corner), arrives), 1e-4f);
        }

        [Test]
        public void Neither_its_place_nor_its_direction_ever_jumps()
        {
            SquadronWay way = Way();
            const float step = 0.05f;
            way.At(-1.0, out Vector3 before, out Vector3 facing);
            for (double at = -1.0 + step; at < way.Length + 1f; at += step)
            {
                way.At(at, out Vector3 point, out Vector3 ahead);

                Assert.AreEqual(1f, ahead.Length(), 1e-4f, "at " + at);
                Assert.AreEqual(step, Vector3.Distance(before, point), 1e-4f, "at " + at);
                Assert.Less(Vector3.Distance(ahead, (point - before) / step), 0.005f, "at " + at);
                Assert.Less(Vector3.Distance(facing, ahead), 0.006f, "at " + at);
                before = point;
                facing = ahead;
            }
        }

        [Test]
        public void It_bends_once_gently_in_and_out()
        {
            SquadronWay way = Way();

            Assert.AreEqual(1, way.Side);
            Assert.Greater(way.BendStart, 0f);
            Assert.Less(way.BendEnd, way.Length);
            Assert.AreEqual(0.0, way.BendAt(way.BendStart - 0.1f));
            Assert.AreEqual(1.0, way.BendAt(0.5f * (way.BendStart + way.BendEnd)), 1e-6);
            Assert.AreEqual(0.0, way.BendAt(way.BendEnd + 0.1f));
            Assert.AreEqual(1.0, way.LeaningAt(way.BendStart + 0.4f), 1e-3);
            Assert.AreEqual(-1.0, way.LeaningAt(way.BendEnd - 2.1f), 1e-3);
            Assert.AreEqual(0.0, way.LeaningAt(0.5f * (way.BendStart + way.BendEnd)));
        }

        [Test]
        public void The_other_way_round_it_bends_to_the_left()
        {
            Assert.AreEqual(-1, new SquadronWay(To, Corner, From, 16f, 2.5f, 0.8f).Side);
        }

        [Test]
        public void Three_points_in_a_line_are_a_straight_way()
        {
            var way = new SquadronWay(Vector3.Zero, Vector3.UnitZ * 10f, Vector3.UnitZ * 30f, 8f, 2f, 0.5f);

            way.At(20.0, out Vector3 point, out Vector3 ahead);

            Assert.AreEqual(30f, way.Length, 1e-3f);
            Assert.Less(Vector3.Distance(Vector3.UnitZ * 20f, point), 1e-3f);
            Assert.Less(Vector3.Distance(Vector3.UnitZ, ahead), 1e-4f);
            Assert.AreEqual(0, way.Side);
        }

        [Test]
        public void It_has_a_length_a_bend_and_no_way_back()
        {
            Assert.Throws<ArgumentException>(() => new SquadronWay(From, From, To, 5f, 1f, 0.4f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SquadronWay(From, Corner, To, 0f, 1f, 0.4f));
            Assert.Throws<ArgumentException>(() => new SquadronWay(From, Corner, From, 5f, 1f, 0.4f));
        }
    }
}
