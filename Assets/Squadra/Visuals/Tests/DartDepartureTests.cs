using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>
    /// Exercises the way out of an orbit: it begins exactly as the Dart orbited, bends round without ever slowing down,
    /// jumping or sliding, and ends as the new way begins.
    /// </summary>
    public class DartDepartureTests
    {
        const float Step = 1f / 120f;
        const float Clear = 1.3f;
        const float Waits = 0.3f;

        static readonly WorldOrbit Orbit = new WorldOrbit(0.4f, 0.19f);

        static Vector2 Polar(float angle, float radius) => new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;

        static float Apart(float a, float b) => MathF.Abs(MathF.IEEERemainder(a - b, 2f * MathF.PI));

        static float Heading(Vector2 way) => MathF.Atan2(way.Y, way.X);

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

        static DartDeparture Leaving(in OrbitingDart from, float course, float speed = 1.6f)
        {
            var way = new DartDeparture(Orbit, from, Waits, 1f, Clear);
            way.Aim(Polar(course, speed), default, DartDeparture.Turning(way.Begins, course, -1f));
            return way;
        }

        static Vector2 Place(DartDeparture way, float time)
        {
            way.At(time, out Vector2 position, out _);
            return position + way.Sway(time);
        }

        static IEnumerable<TestCaseData> Ways()
        {
            for (int a = 0; a < 8; a++)
                for (int c = 0; c < 5; c++) yield return new TestCaseData(a * 0.785f, c * 1.257f);
        }

        [TestCaseSource(nameof(Ways))]
        public void It_carries_on_from_its_orbit(float angle, float course)
        {
            OrbitingDart from = Parked(angle);
            DartDeparture way = Leaving(from, course);
            Assert.That((Place(way, 0f) - Orbit.Seen(Polar(angle, 1.5f), 1f) - from.Sway).Length(), Is.LessThan(1e-4f));
            Assert.That(Apart(way.Course(0f) + way.Nose(0f), from.Heading), Is.LessThan(1e-3f));
            Assert.That(way.Roll(0f), Is.EqualTo(8f).Within(1e-4f));
            Assert.That(way.Gone(0f), Is.Zero);
            // Until it leaves it flies on round its world.
            way.At(Waits, out Vector2 position, out _);
            Assert.That((position - Orbit.Seen(Polar(angle - 0.42f * Waits, 1.5f), 1f)).Length(), Is.LessThan(1e-4f));
        }

        [TestCaseSource(nameof(Ways))]
        public void It_ends_as_its_new_way_begins(float angle, float course)
        {
            DartDeparture way = Leaving(Parked(angle), course);
            Assert.That((way.EndVelocity - Polar(course, 1.6f)).Length(), Is.LessThan(1e-3f));
            Assert.That(Apart(way.Course(way.Ends), course), Is.LessThan(1e-3f));
            Assert.That(way.Gone(way.Ends), Is.EqualTo(1f));
            Assert.That(way.Roll(way.Ends), Is.Zero.Within(1e-3f));
            way.At(way.Ends, out Vector2 position, out _);
            Assert.That((position - way.End).Length(), Is.LessThan(1e-4f));
        }

        [TestCaseSource(nameof(Ways))]
        public void It_never_slows_down_jumps_or_turns_on_the_spot(float angle, float course)
        {
            DartDeparture way = Leaving(Parked(angle), course);
            Vector2 last = Place(way, 0f);
            way.At(0f, out _, out Vector2 speed);
            float slowest = way.Pace, heading = way.Course(0f) + way.Nose(0f);
            for (float time = Step; time < way.Ends; time += Step)
            {
                way.At(time, out Vector2 position, out Vector2 velocity);
                Assert.That((position + way.Sway(time) - last).Length() / Step, Is.LessThan(1.9f), "jumped at " + time);
                Assert.That(velocity.Length(), Is.GreaterThan(0.8f * slowest), "stopped at " + time);
                Assert.That((velocity - speed).Length() / Step, Is.LessThan(9f), "jerked at " + time);
                speed = velocity;
                // Its nose stays on its way, but for what it was off it in its orbit.
                Assert.That(Apart(way.Course(time), Heading(velocity)), Is.LessThan(0.01f), "slid at " + time);
                float turned = way.Course(time) + way.Nose(time);
                // Ten times that is 25 degrees in a tenth of a second.
                Assert.That(Apart(turned, heading) / Step, Is.LessThan(4.5f), "spun round at " + time);
                heading = turned;
                last = position + way.Sway(time);
            }
        }

        [TestCaseSource(nameof(Ways))]
        public void It_moves_as_fast_as_it_says(float angle, float course)
        {
            DartDeparture way = Leaving(Parked(angle), course);
            for (float time = 0.05f; time < way.Ends - 0.05f; time += 0.07f)
            {
                way.At(time - 0.01f, out Vector2 before, out _);
                way.At(time + 0.01f, out Vector2 after, out _);
                way.At(time, out _, out Vector2 velocity);
                if (MathF.Abs(time - Waits) < 0.02f) continue;
                Assert.That(((after - before) / 0.02f - velocity).Length(), Is.LessThan(0.02f), "at " + time);
            }
        }

        [TestCaseSource(nameof(Ways))]
        public void It_changes_sides_only_past_the_edge(float angle, float course)
        {
            DartDeparture way = Leaving(Parked(angle), course);
            bool behind = way.Behind(0f, Place(way, 0f));
            for (float time = Step; time < 3f; time += Step)
            {
                way.At(MathF.Min(time, way.Ends), out Vector2 at, out Vector2 velocity);
                at += velocity * MathF.Max(0f, time - way.Ends);
                bool now = way.Behind(time, at);
                if (now != behind) Assert.That(at.Length(), Is.GreaterThan(Clear - 0.06f), "at " + time);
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
            var way = new DartDeparture(Orbit, from, Waits, 1f, Clear);
            way.Aim(Polar(2f, 1.6f), default, DartDeparture.Turning(way.Begins, 2f, 1f));
            way.At(0f, out Vector2 position, out Vector2 velocity);
            Assert.That(position, Is.EqualTo(from.Position));
            Assert.That((velocity - from.Velocity).Length(), Is.LessThan(1e-4f));
            Vector2 last = velocity;
            for (float time = 0f; time < way.Ends; time += Step)
            {
                way.At(time, out position, out velocity);
                Assert.That(velocity.Length(), Is.GreaterThan(1.5f), "at " + time);
                Assert.That((velocity - last).Length() / Step, Is.LessThan(9f), "jerked at " + time);
                last = velocity;
                if (position.Length() < Clear) Assert.That(way.Behind(time, position), Is.EqualTo(beyond), "changed sides at " + time);
                else Assert.That(way.Behind(time, position), Is.False);
            }
        }

        [Test]
        public void One_that_stands_still_faces_where_it_is_off_to()
        {
            var from = new OrbitingDart { Angle = 0.5f, Radius = 1.5f, Heading = 0.5f };
            DartDeparture way = Leaving(from, 0.5f);
            for (float time = 0f; time < way.Ends; time += Step)
            {
                way.At(time, out Vector2 position, out Vector2 velocity);
                Assert.That(float.IsFinite(position.X + position.Y + velocity.X + velocity.Y));
                Assert.That(Apart(way.Course(time) + way.Nose(time), 0.5f), Is.LessThan(1e-3f), "at " + time);
            }
        }

        [Test]
        public void The_less_a_Dart_has_to_turn_the_sooner_it_is_on_its_way()
        {
            Assert.That(DartDeparture.BendSeconds(0f), Is.LessThan(DartDeparture.BendSeconds(-1.6f)));
            Assert.That(DartDeparture.BendSeconds(1.6f), Is.LessThan(DartDeparture.BendSeconds(3f)));
        }

        [TestCase(1f)]
        [TestCase(-1f)]
        public void It_turns_round_away_from_its_world(float round)
        {
            Assert.That(DartDeparture.Turning(0f, round * 1f, round), Is.EqualTo(round * 1f).Within(1e-4f));
            Assert.That(DartDeparture.Turning(0f, -round * 3f, round), Is.EqualTo(-round * 3f).Within(1e-4f));
            // Turning on the way it circles, it would come right across its world.
            Assert.That(DartDeparture.Turning(0f, round * 3f, round), Is.EqualTo(round * (3f - 2f * MathF.PI)).Within(1e-4f));
        }

        [TestCase(1f)]
        [TestCase(-1f)]
        public void It_banks_into_its_turn(float side)
        {
            OrbitingDart from = Parked(1f);
            from.Roll = 0f;
            DartDeparture way = Leaving(from, from.Heading + side * 1.6f);
            float middle = way.Leaves + 0.5f * way.Seconds;
            Assert.That(side * way.Roll(middle), Is.GreaterThan(20f));
            Assert.That(MathF.Abs(way.Roll(middle)), Is.LessThanOrEqualTo(DartPilot.MostBank));
            Assert.That(side * way.Thrust(way.Leaves, 0.7).Roll, Is.GreaterThan(0.1));
            Assert.That(way.Thrust(middle, 0.7).Main, Is.EqualTo(0.7));
        }

        [Test]
        public void It_swings_beside_its_place_no_more_once_it_is_away()
        {
            OrbitingDart from = Parked(1f);
            from.Sway = new Vector2(0.2f, -0.1f);
            DartDeparture way = Leaving(from, 0f);
            Vector2 last = way.Sway(0f);
            Assert.That(last, Is.EqualTo(from.Sway));
            for (float time = Step; time < 1f; time += Step)
            {
                Assert.That((way.Sway(time) - last).Length() / Step, Is.LessThan(0.45f), "at " + time);
                last = way.Sway(time);
            }
            Assert.That(last.Length(), Is.Zero);
        }
    }
}
