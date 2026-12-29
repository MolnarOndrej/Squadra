using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>
    /// Exercises how a lane of an orbit is shared out: evenly, in the order the Darts already fly in, with as
    /// little moving over as an even spacing allows.
    /// </summary>
    public class OrbitRingTests
    {
        const float Circle = 2f * MathF.PI;

        static float Apart(float a, float b) => MathF.Abs(MathF.IEEERemainder(a - b, Circle));

        static OrbitRing Even(int count, float first)
        {
            var ring = new OrbitRing(64);
            for (int i = 0; i < count; i++) ring.Keep(i, first + i * Circle / count);
            return ring;
        }

        [Test]
        public void An_even_lane_stays_as_it_is([Values(1, 2, 7, 11)] int count, [Values(-9f, 0f, 2.5f, 40f)] float first)
        {
            OrbitRing ring = Even(count, first);
            ring.Space();
            for (int p = 0; p < ring.Count; p++) Assert.That(Apart(ring.Home(p), ring.Angle(p)), Is.LessThan(1e-3f));
        }

        [Test]
        public void One_more_Dart_moves_nobody_by_more_than_half_a_place([Values(1, 2, 3, 8, 11, 20)] int count, [Values(0f, 1.1f, 5f)] float first)
        {
            OrbitRing ring = Even(count, first);
            ring.Open(2f);
            ring.Space();
            float step = Circle / (count + 1);
            Assert.That(ring.Count, Is.EqualTo(count + 1));
            for (int p = 0; p < ring.Count; p++)
                Assert.That(Apart(ring.Home(p), ring.Angle(p)), Is.LessThan(0.5f * step + 1e-3f));
        }

        [Test]
        public void Places_come_out_even_and_in_the_order_the_Darts_fly_in()
        {
            var ring = new OrbitRing(64);
            float[] angles = { 5.9f, 0.2f, 0.3f, 3.1f, -0.5f, 8f };
            for (int i = 0; i < angles.Length; i++) ring.Keep(i, angles[i]);
            ring.Space();
            for (int p = 0; p < ring.Count; p++)
            {
                int next = (p + 1) % ring.Count;
                Assert.That(Apart(ring.Home(p) + Circle / ring.Count, ring.Home(next)), Is.LessThan(1e-3f));
                Assert.That(Apart(ring.Angle(p), angles[ring.Dart(p)]), Is.LessThan(1e-4f));
                if (next > 0) Assert.That(ring.Angle(next), Is.GreaterThanOrEqualTo(ring.Angle(p)));
            }
        }

        [Test]
        public void Nobody_falls_far_back_in_a_lane_that_all_come_into_at_one_end([Values(3, 8, 14)] int count, [Values(1f, -1f)] float way, [Values(0f, 2.6f)] float end)
        {
            var ring = new OrbitRing(64);
            for (int i = 0; i < count; i++) ring.Keep(i, end + 0.9f * i / count);
            ring.Space(way);
            float most = MathF.Max(0.3f, 0.75f * Circle / count);
            for (int p = 0; p < ring.Count; p++)
            {
                Assert.That(way * (ring.Angle(p) - ring.Home(p)), Is.LessThan(most + 1e-3f), "it all but stands still until its place comes");
                Assert.That(Apart(ring.Home(p) + Circle / ring.Count, ring.Home((p + 1) % ring.Count)), Is.LessThan(1e-3f), "still evenly");
            }
        }

        [Test]
        public void A_place_opens_in_the_widest_gap_and_rather_out_of_sight()
        {
            var ring = new OrbitRing(64);
            ring.Keep(0, 0f);
            ring.Keep(1, 1f);
            ring.Keep(2, 2f);
            ring.Open(0.5f);
            Assert.That(Opened(ring).Single(), Is.EqualTo(0.5f * (2f + Circle)).Within(1e-4f), "far wider than the gap asked for");

            foreach (float rather in new[] { 0.3f, 2f, 4.4f })
            {
                ring = Even(8, 0f);
                ring.Open(rather);
                Assert.That(Apart(Opened(ring).Single(), rather), Is.LessThan(1.1f), "all gaps alike");
            }
        }

        [Test]
        public void An_empty_lane_fills_up_evenly_and_nobody_shares_a_place()
        {
            var ring = new OrbitRing(64);
            ring.Space();
            Assert.That(ring.Count, Is.Zero);
            for (int i = 0; i < 9; i++) ring.Open(1f);
            ring.Space();
            for (int p = 0; p < ring.Count; p++)
            {
                Assert.That(ring.Dart(p), Is.EqualTo(OrbitRing.Nobody));
                for (int q = 0; q < p; q++) Assert.That(Apart(ring.Home(p), ring.Home(q)), Is.GreaterThan(0.9f * Circle / 9f));
            }
            ring.Give(3, 5);
            Assert.That(ring.Dart(3), Is.EqualTo(5));
            ring.Clear();
            Assert.That(ring.Count, Is.Zero);
        }

        static List<float> Opened(OrbitRing ring)
        {
            var opened = new List<float>();
            for (int p = 0; p < ring.Count; p++)
                if (ring.Dart(p) == OrbitRing.Nobody) opened.Add(ring.Angle(p));
            return opened;
        }
    }
}
