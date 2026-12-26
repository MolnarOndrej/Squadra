using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class PlaceMovesTests
    {
        static readonly Vector2 Left = new Vector2(-1f, 0f);
        static readonly Vector2 Right = new Vector2(1f, 0f);
        static readonly Vector2 Up = new Vector2(0f, -1f);
        static readonly Vector2 Down = new Vector2(0f, 1f);

        // Where the feet of the base's titles stand in the wide view, in pixels from the top left.
        static Vector2[] Base() => new[]
        {
            new Vector2(894f, 129f),   // 0 Command
            new Vector2(1250f, 302f),  // 1 Evasion Field
            new Vector2(1179f, 518f),  // 2 Hangar
            new Vector2(272f, 371f),   // 3 Flight Range
            new Vector2(1705f, 458f),  // 4 Gunnery Range
            new Vector2(750f, 680f),   // 5 Shield Lab
            new Vector2(1434f, 465f),  // 6 Fuel Depot
            new Vector2(557f, 480f),   // 7 Repair Dock
        };

        [Test]
        public void A_move_goes_to_the_nearest_place_that_way()
        {
            var row = new[] { new Vector2(0f, 0f), new Vector2(200f, 0f), new Vector2(100f, 0f) };

            Assert.AreEqual(2, PlaceMoves.Next(row, 0, Right));
            Assert.AreEqual(1, PlaceMoves.Next(row, 2, Right));
            Assert.AreEqual(2, PlaceMoves.Next(row, 1, Left));
        }

        [Test]
        public void With_no_place_that_way_the_highlight_stays()
        {
            var row = new[] { new Vector2(0f, 0f), new Vector2(100f, 0f) };

            Assert.AreEqual(1, PlaceMoves.Next(row, 1, Right));
            Assert.AreEqual(0, PlaceMoves.Next(row, 0, Up));
            Assert.AreEqual(0, PlaceMoves.Next(new[] { Vector2.Zero }, 0, Down));
        }

        [Test]
        public void A_place_far_aside_of_the_way_is_not_that_way()
        {
            var points = new[] { new Vector2(0f, 0f), new Vector2(10f, 100f) };

            Assert.AreEqual(0, PlaceMoves.Next(points, 0, Right));
            Assert.AreEqual(1, PlaceMoves.Next(points, 0, Down));
        }

        [Test]
        public void A_place_straight_ahead_beats_a_nearer_one_well_aside()
        {
            var points = new[] { new Vector2(0f, 0f), new Vector2(80f, 90f), new Vector2(200f, 0f) };

            Assert.AreEqual(2, PlaceMoves.Next(points, 0, Right));
        }

        [Test]
        public void From_Command_each_way_leads_to_a_place_of_its_own()
        {
            Assert.AreEqual(3, PlaceMoves.Next(Base(), 0, Left));
            Assert.AreEqual(1, PlaceMoves.Next(Base(), 0, Right));
            Assert.AreEqual(5, PlaceMoves.Next(Base(), 0, Down));
            Assert.AreEqual(0, PlaceMoves.Next(Base(), 0, Up));
        }

        [Test]
        public void Up_from_the_place_before_the_citadel_leads_to_Command()
        {
            Assert.AreEqual(0, PlaceMoves.Next(Base(), 5, Up));
        }

        // The camera sways with the pointer, so the same places stand a little elsewhere with it in each corner of the screen.
        [Test]
        public void The_cameras_sway_does_not_change_where_the_keys_lead_from_Command()
        {
            var corners = new[]
            {
                new[]
                {
                    new Vector2(883f, 130f), new Vector2(1215f, 353f), new Vector2(1188f, 514f), new Vector2(244f, 382f),
                    new Vector2(1678f, 445f), new Vector2(774f, 685f), new Vector2(1420f, 457f), new Vector2(550f, 488f),
                },
                new[]
                {
                    new Vector2(894f, 129f), new Vector2(1247f, 357f), new Vector2(1179f, 518f), new Vector2(272f, 371f),
                    new Vector2(1705f, 458f), new Vector2(750f, 681f), new Vector2(1434f, 465f), new Vector2(557f, 480f),
                },
                new[]
                {
                    new Vector2(884f, 134f), new Vector2(1214f, 368f), new Vector2(1188f, 508f), new Vector2(245f, 388f),
                    new Vector2(1677f, 451f), new Vector2(773f, 674f), new Vector2(1420f, 460f), new Vector2(550f, 488f),
                },
                new[]
                {
                    new Vector2(895f, 133f), new Vector2(1247f, 372f), new Vector2(1179f, 512f), new Vector2(274f, 378f),
                    new Vector2(1704f, 463f), new Vector2(750f, 669f), new Vector2(1433f, 468f), new Vector2(558f, 482f),
                },
            };

            foreach (Vector2[] places in corners)
            {
                Assert.AreEqual(3, PlaceMoves.Next(places, 0, Left));
                Assert.AreEqual(1, PlaceMoves.Next(places, 0, Right));
                Assert.AreEqual(5, PlaceMoves.Next(places, 0, Down));
                Assert.AreEqual(0, PlaceMoves.Next(places, 5, Up));
            }
        }

        [Test]
        public void Every_place_of_the_base_can_be_reached_from_every_other()
        {
            Vector2[] places = Base();
            for (int start = 0; start < places.Length; start++)
                Assert.AreEqual(places.Length, Reached(places, start).Count, "from place " + start);
        }

        [Test]
        public void A_ninth_place_on_a_free_platform_can_be_reached_too()
        {
            var places = new List<Vector2>(Base()) { new Vector2(1785f, 560f), new Vector2(495f, 660f) };

            for (int start = 0; start < places.Count; start++)
                Assert.AreEqual(places.Count, Reached(places, start).Count, "from place " + start);
        }

        [Test]
        public void Twelve_places_can_all_be_reached()
        {
            var places = new List<Vector2>(Base())
            {
                new Vector2(1789f, 605f), new Vector2(484f, 676f), new Vector2(124f, 635f), new Vector2(1498f, 391f),
            };

            for (int start = 0; start < places.Count; start++)
                Assert.AreEqual(places.Count, Reached(places, start).Count, "from place " + start);
        }

        static HashSet<int> Reached(IReadOnlyList<Vector2> places, int start)
        {
            var reached = new HashSet<int> { start };
            var open = new Queue<int>(reached);
            while (open.Count > 0)
            {
                int from = open.Dequeue();
                foreach (Vector2 way in new[] { Left, Right, Up, Down })
                {
                    int next = PlaceMoves.Next(places, from, way);
                    if (reached.Add(next)) open.Enqueue(next);
                }
            }

            return reached;
        }
    }
}
