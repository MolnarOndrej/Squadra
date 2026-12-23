using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>
    /// Exercises the way out of an orbit: it begins exactly as the Dart orbited, never stops or jumps, turns the
    /// nose to the course, and ends in the Dart's place in the formation.
    /// </summary>
    public class DartDepartureTests
    {
        const float Step = 1f / 120f;
        const float Body = 1.14f;

        static readonly WorldOrbit Orbit = new WorldOrbit(0.4f, 0.19f);
        static readonly Vector2 Slot = new Vector2(-0.3f, 0.4f);

        static Vector2 Polar(float angle, float radius) => new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;

        static float Apart(float a, float b) => MathF.Abs(MathF.IEEERemainder(a - b, 2f * MathF.PI));

        static OrbitingDart Parked(float angle) => new OrbitingDart
        {
            Angle = angle,
            Radius = 1.5f,
            Speed = -0.42f,
            Laid = 1f,
            Heading = Orbit.Heading(angle - 0.5f * MathF.PI, 1f),
            Roll = 8f,
            Sway = new Vector2(0.01f, 0.03f)
        };

        static DartDeparture Leaving(float angle, float course, float run) =>
            new DartDeparture(Orbit, Parked(angle), Slot, Polar(course, 1f), run, 1f, Body);

        static IEnumerable<TestCaseData> Ways()
        {
            for (int a = 0; a < 8; a++)
                foreach (float run in new[] { 2.4f, 8f, 18f }) yield return new TestCaseData(a * 0.785f, a * 3 % 5 * 1.257f, run);
        }

        // A trip as DartTrip plans it: at rest until the Dart has turned, then faster and faster, and a steady flight.
        static float Flown(in DartDeparture way, float time, float run)
        {
            const float Burn = 0.8f;
            const float Fast = 2f;
            float t = time - way.LeavesAfter;
            if (t <= 0f) return 0f;
            return MathF.Min(run, t < Burn ? 0.5f * Fast / Burn * t * t : Fast * (t - 0.5f * Burn));
        }

        [TestCaseSource(nameof(Ways))]
        public void It_carries_on_from_its_orbit(float angle, float course, float run)
        {
            OrbitingDart from = Parked(angle);
            DartDeparture way = Leaving(angle, course, run);
            Vector2 start = way.Position(0f, 0f);
            Assert.That((start - Orbit.Seen(Polar(angle, 1.5f), 1f) - from.Sway).Length(), Is.LessThan(1e-4f));
            Assert.That(Apart(way.Heading(0f, 0f), from.Heading), Is.LessThan(1e-4f));
            Assert.That(way.Roll(0f), Is.EqualTo(8f).Within(1e-4f));
            Assert.That(way.Turned(0f), Is.Zero);

            Vector2 orbiting = (Orbit.Seen(Polar(angle - 0.42f * Step, 1.5f), 1f) - Orbit.Seen(Polar(angle, 1.5f), 1f)) / Step;
            Assert.That(((way.Position(Step, 0f) - start) / Step - orbiting).Length(), Is.LessThan(0.02f));
        }

        [TestCaseSource(nameof(Ways))]
        public void It_never_jumps_on_its_way_and_ends_in_its_place(float angle, float course, float run)
        {
            DartDeparture way = Leaving(angle, course, run);
            Vector2 last = way.Position(0f, 0f);
            Vector2 speed = (way.Position(Step, 0f) - last) / Step;
            float heading = way.Heading(0f, 0f);
            for (float time = Step; time < 12f; time += Step)
            {
                float flown = Flown(way, time, run);
                Vector2 at = way.Position(time, flown);
                Vector2 now = (at - last) / Step;
                if (flown < run) Assert.That((now - speed).Length() / Step, Is.LessThan(9f), "jerked at " + time);
                float turned = Apart(way.Heading(time, flown), heading) / Step;
                Assert.That(turned, Is.LessThan(6f), "span round at " + time);
                heading = way.Heading(time, flown);
                last = at;
                speed = now;
            }
            Assert.That((last - Slot - Polar(course, run)).Length(), Is.LessThan(1e-3f));
            Assert.That(Apart(heading, course), Is.LessThan(1e-3f));
            Assert.That(way.Roll(12f), Is.Zero);
        }

        [TestCaseSource(nameof(Ways))]
        public void It_flies_the_way_it_faces_once_it_is_under_way(float angle, float course, float run)
        {
            DartDeparture way = Leaving(angle, course, run);
            // The glide is over by then.
            for (float time = 1.5f; time < 12f; time += 0.1f)
            {
                float flown = Flown(way, time, run);
                if (flown < 0.3f || flown > 0.95f * run) continue;
                Vector2 ahead = way.Position(time + Step, Flown(way, time + Step, run)) - way.Position(time, flown);
                Vector2 nose = Polar(way.Heading(time, flown), 1f);
                Assert.That(Vector2.Dot(ahead, nose), Is.GreaterThan(0.99f * ahead.Length()), "at " + time);
                Assert.That(Vector2.Dot(ahead, Polar(course, 1f)), Is.GreaterThan(0f), "turned back at " + time);
            }
        }

        [TestCaseSource(nameof(Ways))]
        public void It_comes_out_from_behind_its_world_only_past_the_edge(float angle, float course, float run)
        {
            DartDeparture way = Leaving(angle, course, run);
            Vector2 last = way.Position(0f, 0f);
            bool behind = way.Behind(0f, last);
            for (float time = Step; time < 12f; time += Step)
            {
                Vector2 at = way.Position(time, Flown(way, time, run));
                bool now = way.Behind(time, at);
                if (now != behind) Assert.That(at.Length(), Is.GreaterThan(Body - 0.05f), "at " + time);
                behind = now;
            }
            Assert.That(behind, Is.False);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void One_that_flies_freely_carries_on_from_there(bool beyond)
        {
            // It crosses its world, as defenders do on their way to the front.
            var from = new OrbitingDart
            {
                Free = true,
                Position = new Vector2(-0.7f, 0.4f),
                Velocity = new Vector2(1.9f, -0.3f),
                Beyond = beyond,
                Heading = -0.2f,
                Laid = 0.3f,
                Roll = -20f
            };
            var way = new DartDeparture(Orbit, from, Slot, Polar(2f, 1f), 8f, 1f, Body);
            Vector2 last = way.Position(0f, 0f), speed = from.Velocity;
            Assert.That(Vector2.Distance(last, from.Position), Is.LessThan(1e-4f));
            Assert.That(way.Heading(0f, 0f), Is.EqualTo(from.Heading).Within(1e-4f));
            for (float time = Step; time < 9f; time += Step)
            {
                Vector2 at = way.Position(time, Flown(way, time, 8f));
                if (Flown(way, time, 8f) < 8f) Assert.That(((at - last) / Step - speed).Length() / Step, Is.LessThan(9f), "jerked at " + time);
                speed = (at - last) / Step;
                last = at;
                if (at.Length() < Body) Assert.That(way.Behind(time, at), Is.EqualTo(beyond), "changed sides at " + time);
                else Assert.That(way.Behind(time, at), Is.False);
            }
            Assert.That((last - Slot - Polar(2f, 8f)).Length(), Is.LessThan(1e-3f));
        }

        [Test]
        public void The_less_a_Dart_has_to_turn_the_sooner_it_leaves()
        {
            float heading = Parked(1f).Heading;
            float aligned = Leaving(1f, heading, 8f).LeavesAfter;
            float across = Leaving(1f, heading + 1.6f, 8f).LeavesAfter;
            float back = Leaving(1f, heading + 3f, 8f).LeavesAfter;
            Assert.That(aligned, Is.LessThan(across));
            Assert.That(across, Is.LessThan(back));
            Assert.That(back, Is.LessThanOrEqualTo(1f));
        }

        [Test]
        public void It_banks_into_its_turn()
        {
            float heading = Parked(1f).Heading;
            foreach (float side in new[] { -1f, 1f })
            {
                DartDeparture way = Leaving(1f, heading + side * 1.6f, 12f);
                float middle = 0.5f * way.LeavesAfter;
                Assert.That(MathF.Sign(way.Roll(middle) - 4f), Is.EqualTo((int)side));
                Assert.That(way.Thrust(middle).Lift, Is.GreaterThan(0.3));
                Assert.That(way.Thrust(way.LeavesAfter).Lift, Is.Zero);
            }
        }
    }
}
