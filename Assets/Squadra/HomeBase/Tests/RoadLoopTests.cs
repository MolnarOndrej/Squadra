using System;
using System.Numerics;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class RoadLoopTests
    {
        const float Lane = 0.13f;
        static readonly RoadLoop Loop = new RoadLoop(new Vector2(1f, 2f), new Vector2(1f, 5f), Lane);

        [Test]
        public void It_goes_out_on_the_right_and_back_on_the_other_lane()
        {
            Loop.At(1f, out Vector2 outward, out Vector2 ahead, out float share);
            Loop.At(Loop.Length / 2f + 1f, out Vector2 homeward, out Vector2 back, out float left);

            Assert.AreEqual(1f + Lane, outward.X, 1e-4f);
            Assert.AreEqual(3f, outward.Y, 1e-4f);
            Assert.AreEqual(1f, ahead.Y, 1e-4f);
            Assert.AreEqual(1f / 3f, share, 1e-4f);
            Assert.AreEqual(1f - Lane, homeward.X, 1e-4f);
            Assert.AreEqual(4f, homeward.Y, 1e-4f);
            Assert.AreEqual(-1f, back.Y, 1e-4f);
            Assert.AreEqual(2f / 3f, left, 1e-4f);
        }

        [Test]
        public void It_moves_on_evenly_the_way_it_faces()
        {
            const float Step = 0.01f;
            Loop.At(0f, out Vector2 before, out _, out _);
            for (float d = Step; d < Loop.Length * 2f; d += Step)
            {
                Loop.At(d - Step / 2f, out _, out Vector2 way, out _);
                Loop.At(d, out Vector2 now, out _, out _);

                Assert.AreEqual(Step, Vector2.Distance(before, now), 2e-4f, "at " + d);
                Assert.AreEqual(1f, Vector2.Dot(Vector2.Normalize(now - before), way), 5e-3f, "at " + d);
                before = now;
            }
        }

        [Test]
        public void It_goes_past_the_ends_only_as_far_as_it_turns()
        {
            for (float d = 0f; d < Loop.Length; d += 0.02f)
            {
                Loop.At(d, out Vector2 point, out _, out float share);

                Assert.That(point.Y, Is.InRange(2f - Lane - 1e-4f, 5f + Lane + 1e-4f));
                Assert.That(point.X, Is.InRange(1f - Lane - 1e-4f, 1f + Lane + 1e-4f));
                Assert.That(share, Is.InRange(0f, 1f));
            }
        }

        [Test]
        public void A_road_needs_a_length_and_lanes()
        {
            Assert.Throws<ArgumentException>(() => new RoadLoop(Vector2.One, Vector2.One, Lane));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RoadLoop(Vector2.Zero, Vector2.One, 0f));
        }
    }
}
