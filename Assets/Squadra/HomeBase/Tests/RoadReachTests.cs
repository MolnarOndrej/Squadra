using System;
using System.Numerics;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class RoadReachTests
    {
        [Test]
        public void A_road_counts_from_the_end_nearer_the_heart()
        {
            var reach = new RoadReach(Vector2.Zero, new[] { new Vector2(8f, 0f), new Vector2(3f, 0f) });

            Assert.AreEqual(3f * 1.4f, reach.Of(0, 1), 1e-4f);
            Assert.AreEqual(3f * 1.4f + 5f, reach.Of(0, 0), 1e-4f);
        }

        [Test]
        public void The_light_goes_on_across_a_platform_to_the_roads_behind_it()
        {
            // Out to a platform one unit wide, and on from its far side.
            var reach = new RoadReach(Vector2.Zero, new[]
            {
                new Vector2(1f, 0f), new Vector2(5f, 0f),
                new Vector2(6f, 0f), new Vector2(9f, 0f),
            });

            float platform = reach.Of(0, 1);
            Assert.AreEqual(1.4f + 4f, platform, 1e-4f);
            Assert.AreEqual(platform + 1.4f, reach.Of(1, 0), 1e-4f);
            Assert.AreEqual(platform + 1.4f + 3f, reach.Of(1, 1), 1e-4f);
        }

        [Test]
        public void No_two_ends_of_a_road_are_further_apart_than_the_road_is_long()
        {
            var ends = new[]
            {
                new Vector2(3f, 0f), new Vector2(7f, 1f), new Vector2(0f, 3f), new Vector2(1f, 7f),
                new Vector2(7f, 2f), new Vector2(2f, 7f),
            };
            var reach = new RoadReach(Vector2.Zero, ends);

            for (int road = 0; road < 3; road++)
                Assert.LessOrEqual(Math.Abs(reach.Of(road, 0) - reach.Of(road, 1)), Vector2.Distance(ends[2 * road], ends[2 * road + 1]) + 1e-4f);
        }

        [Test]
        public void Every_road_needs_both_its_ends()
        {
            Assert.Throws<ArgumentException>(() => new RoadReach(Vector2.Zero, new[] { Vector2.One }));
            Assert.Throws<ArgumentNullException>(() => new RoadReach(Vector2.Zero, null));
            Assert.DoesNotThrow(() => new RoadReach(Vector2.Zero, Array.Empty<Vector2>()));
        }
    }
}
