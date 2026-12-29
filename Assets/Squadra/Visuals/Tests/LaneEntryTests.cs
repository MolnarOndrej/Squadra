using System;
using System.Numerics;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>
    /// Exercises how a Dart makes its way into its lane: from where it is and as fast as it flies, bearing off slightly
    /// and with its nose along its way, wherever round its world that happens.
    /// </summary>
    public class LaneEntryTests
    {
        const float Frame = 1f / 60f;
        const float Lane = 1.6f;
        const float OrbitSpeed = 0.42f;

        static readonly WorldOrbit Orbit = new WorldOrbit(0.4f, 0.19f);

        // One that comes from a flight round its world, a little faster than the orbit and its nose a little off its way.
        static LaneEntry From(float angle, float radius, float way, float outwards = 0f, float speed = 0.7f)
        {
            Vector2 outward = Polar(angle), round = new Vector2(-outward.Y, outward.X);
            Vector2 velocity = Orbit.Seen(way * speed * radius * round + outwards * outward, 1f);
            return new LaneEntry(Orbit, Orbit.Seen(radius * outward, 1f), velocity,
                MathF.Atan2(velocity.Y, velocity.X) + 0.15f, way * 0.5f, 20f, way);
        }

        // Has it circle as the Darts of an orbit do, its place a little behind it.
        static void Fly(ref LaneEntry dart, ref OrbitPace pace, float way, float seconds, float aside = 0f)
        {
            dart.Calm(Orbit, ref pace, way * OrbitSpeed, seconds);
            pace.Step(OrbitSpeed, seconds);
            float speed = way * (OrbitSpeed + pace.Speed);
            dart.Fly(Orbit, dart.Angle + speed * seconds, speed, way * OrbitSpeed, Lane, aside, seconds);
        }

        static OrbitPace Pace(in LaneEntry dart, float way, float ahead = -0.4f) =>
            new OrbitPace { Joining = true, Ahead = ahead, Speed = way * dart.AngleSpeed - OrbitSpeed };

        static Vector2 Polar(float angle) => new Vector2(MathF.Cos(angle), MathF.Sin(angle));
        static float Apart(float from, float to) => MathF.IEEERemainder(to - from, 2f * MathF.PI);

        [Test]
        public void It_goes_on_from_where_it_is_and_as_fast_as_it_flies(
            [Values(0.1f, 1.7f, 3.3f, 4.9f)] float angle, [Values(-1f, 1f)] float way, [Values(-0.6f, 0f, 0.6f)] float outwards)
        {
            LaneEntry dart = From(angle, 1.3f, way, outwards);
            Vector2 position = dart.Position, velocity = dart.Velocity;
            float heading = dart.Heading, turn = dart.Turn;
            OrbitPace pace = Pace(dart, way);

            Fly(ref dart, ref pace, way, 0.001f);

            Assert.That(Vector2.Distance(dart.Position, position + 0.001f * velocity), Is.LessThan(0.0001f));
            Assert.That(Vector2.Distance(dart.Velocity, velocity), Is.LessThan(0.02f));
            Assert.That(Apart(heading, dart.Heading), Is.EqualTo(0f).Within(0.002f));
            Assert.That(dart.Turn, Is.EqualTo(turn).Within(0.02f));
        }

        [Test]
        public void It_comes_into_its_lane_and_flies_along_it(
            [Values(0f, 1f, 2f, 3f, 4f, 5f)] float angle, [Values(1.2f, 1.6f, 2.1f)] float radius, [Values(-1f, 1f)] float way)
        {
            LaneEntry dart = From(angle, radius, way);
            OrbitPace pace = Pace(dart, way);
            float time = 0f;
            while (!dart.Done && time < 12f)
            {
                Fly(ref dart, ref pace, way, Frame);
                time += Frame;
            }

            Assert.That(dart.Done, Is.True);
            Assert.That(dart.Radius, Is.EqualTo(Lane).Within(0.03f));
            float along = Orbit.Heading(dart.Angle + way * 0.5f * MathF.PI, 1f);
            Assert.That(Apart(along, dart.Heading), Is.EqualTo(0f).Within(0.06f));
        }

        [Test]
        public void It_never_shoots_past_its_lane([Values(0f, 1f, 2f, 3f)] float angle, [Values(1.2f, 2.1f)] float radius)
        {
            LaneEntry dart = From(angle, radius, 1f);
            OrbitPace pace = Pace(dart, 1f);
            for (float time = 0f; time < 12f; time += Frame)
            {
                Fly(ref dart, ref pace, 1f, Frame);
                float past = radius < Lane ? dart.Radius - Lane : Lane - dart.Radius;
                Assert.That(past, Is.LessThan(0.03f), "an eighth of a hull");
            }
        }

        [Test]
        public void Its_nose_never_whips_round_and_points_the_way_it_flies(
            [Values(0f, 0.8f, 1.6f, 2.4f, 3.2f, 4f, 4.8f, 5.6f)] float angle, [Values(-0.5f, 0f, 0.5f)] float outwards,
            [Values(0.05f, 0.7f, 1.4f)] float speed)
        {
            LaneEntry dart = From(angle, 1.3f, -1f, outwards, speed);
            OrbitPace pace = Pace(dart, -1f, -1.5f);
            float turn = dart.Turn, heading = dart.Heading;
            for (float time = 0f; time < 8f; time += Frame)
            {
                Fly(ref dart, ref pace, -1f, Frame);
                Assert.That(MathF.Abs(dart.Turn - turn) / Frame, Is.LessThan(8.1f), "how suddenly it turns");
                Assert.That(Apart(heading, dart.Heading) / Frame, Is.EqualTo(dart.Turn).Within(0.01f));
                turn = dart.Turn;
                heading = dart.Heading;
                if (time < 1.5f || dart.Velocity.Length() < 0.15f) continue;
                float slip = Apart(MathF.Atan2(dart.Velocity.Y, dart.Velocity.X), dart.Heading);
                Assert.That(MathF.Abs(slip), Is.LessThan(0.2f), "sliding sideways");
            }
        }

        [Test]
        public void One_that_comes_along_its_orbit_never_turns_suddenly(
            [Values(0f, 0.8f, 1.6f, 2.4f, 3.2f, 4f, 4.8f, 5.6f)] float angle, [Values(-0.1f, 0f, 0.1f)] float outwards,
            [Values(0.7f, 1f, 1.3f)] float speed)
        {
            LaneEntry dart = From(angle, 1.3f, -1f, outwards, speed);
            OrbitPace pace = Pace(dart, -1f, -1.5f);
            float turn = dart.Turn;
            for (float time = 0f; time < 8f; time += Frame)
            {
                Fly(ref dart, ref pace, -1f, Frame);
                Assert.That(MathF.Abs(dart.Turn - turn) / Frame, Is.LessThan(1.85f));
                turn = dart.Turn;
            }
        }

        [Test]
        public void It_brings_its_way_to_its_nose_and_not_its_nose_to_its_way([Values(0f, 1.6f, 3.2f, 4.8f)] float angle, [Values(-0.4f, 0.4f)] float off)
        {
            Vector2 outward = Polar(angle), velocity = Orbit.Seen(-OrbitSpeed * Lane * new Vector2(-outward.Y, outward.X), 1f);
            float along = MathF.Atan2(velocity.Y, velocity.X);
            var dart = new LaneEntry(Orbit, Orbit.Seen(Lane * outward, 1f), velocity, along + off, 0f, 0f, -1f);
            float heading = dart.Heading;
            for (int i = 0; i < 12; i++) dart.Fly(Orbit, dart.Angle - OrbitSpeed * Frame, -OrbitSpeed, -OrbitSpeed, Lane, 0f, Frame);

            float slip = Apart(MathF.Atan2(dart.Velocity.Y, dart.Velocity.X), dart.Heading);
            Assert.That(MathF.Abs(slip), Is.LessThan(0.45f * MathF.Abs(off)), "still sliding sideways");
            Assert.That(MathF.Abs(Apart(heading, dart.Heading)), Is.LessThan(0.12f), "swung round");
        }

        [Test]
        public void It_never_pivots_where_it_barely_moves_over_the_map(
            [Values(-0.6f, -0.3f, 0f, 0.3f, 0.6f)] float beforeTheEnd, [Values(0f, 3.14159f)] float end, [Values(1.3f, 1.6f, 2f)] float radius,
            [Values(0.2f, 0.42f, 0.8f)] float speed)
        {
            LaneEntry dart = From(0.19f + end + beforeTheEnd, radius, -1f, 0f, speed);
            OrbitPace pace = Pace(dart, -1f, -2f);
            for (float time = 0f; time < 8f; time += Frame)
            {
                Fly(ref dart, ref pace, -1f, Frame);
                if (dart.Velocity.Length() < 0.35f) Assert.That(MathF.Abs(dart.Turn), Is.LessThan(0.5f * MathF.PI));
            }
        }

        [Test]
        public void One_that_flies_straight_across_the_orbit_comes_round_calmly([Values(0f, 0.8f, 2.4f, 3.2f)] float angle, [Values(-0.5f, 0.5f)] float outwards)
        {
            LaneEntry dart = From(angle, 1.3f, -1f, outwards, 0.05f);
            OrbitPace pace = Pace(dart, -1f, -1.5f);
            for (float time = 0f; time < 4.5f; time += Frame)
            {
                Fly(ref dart, ref pace, -1f, Frame);
                Assert.That(MathF.Abs(dart.Turn), Is.LessThan(1.8f));
            }
            Assert.That(Apart(MathF.Atan2(dart.Velocity.Y, dart.Velocity.X), dart.Heading), Is.EqualTo(0f).Within(0.15f));
        }

        [Test]
        public void It_may_hurry_beside_its_world_but_not_round_the_ends_of_the_orbit()
        {
            var pace = new OrbitPace { Joining = true, Ahead = -2f, Speed = 0.65f };
            From(0.19f + 0.5f * MathF.PI, Lane, 1f).Calm(Orbit, ref pace, OrbitSpeed, 1f);
            Assert.That(pace.Speed, Is.InRange(0.3f, 0.65f));
            Assert.That(Lane * (OrbitSpeed + pace.Speed), Is.LessThan(1.25f), "nobody races round its world");
            From(0.19f, Lane, 1f).Calm(Orbit, ref pace, OrbitSpeed, 1f);
            Assert.That(pace.Speed, Is.LessThan(0.05f));
        }

        [Test]
        public void One_that_drifts_a_little_against_its_lane_goes_its_way_all_the_same(
            [Values(0f, 0.8f, 1.6f, 2.4f, 3.2f, 4f, 4.8f, 5.6f)] float angle, [Values(-1f, 1f)] float way, [Values(1.3f, 2.1f)] float radius,
            [Values(-0.4f, 0f, 0.4f)] float off)
        {
            Vector2 outward = Polar(angle), round = way * new Vector2(-outward.Y, outward.X);
            Vector2 along = Orbit.Seen(round, 1f), velocity = Orbit.Seen(-0.1f * radius * round, 1f);
            var dart = new LaneEntry(Orbit, Orbit.Seen(radius * outward, 1f), velocity, MathF.Atan2(along.Y, along.X) + off, 0f, 0f, way);
            OrbitPace pace = Pace(dart, way);
            float backwards = 0f;
            for (float time = 0f; time < 15f && !dart.Done; time += Frame)
            {
                Fly(ref dart, ref pace, way, Frame);
                Assert.That(dart.Radius, Is.LessThan(MathF.Max(radius, Lane) + 0.01f), "how far out it gets");
                if (Vector2.Dot(dart.Velocity, Polar(dart.Heading)) < 0f) backwards += Frame;
            }
            Assert.That(backwards, Is.LessThan(0.2f), "for how long it flies tail first");
            Assert.That(dart.Done, Is.True);
        }

        [Test]
        public void One_that_arrives_in_a_quick_turn_does_not_swing_past_its_way(
            [Values(0f, 0.6f, 1.2f, 1.8f, 2.4f, 3f, 3.6f, 4.8f)] float angle, [Values(-1f, 1f)] float way, [Values(1.6f, 2.7f)] float radius,
            [Values(-2f, 2f)] float turn, [Values(-0.4f, 0f, 0.4f)] float off, [Values(0.2f, 0.5f)] float speed)
        {
            Vector2 outward = Polar(angle);
            Vector2 along = Vector2.Normalize(Orbit.Seen(way * new Vector2(-outward.Y, outward.X), 1f));
            var dart = new LaneEntry(Orbit, Orbit.Seen(radius * outward, 1f), speed * along, MathF.Atan2(along.Y, along.X) + off, turn, 0f, way);
            OrbitPace pace = Pace(dart, way);
            float beside = 0f;
            for (float time = 0f; time < 4f; time += Frame)
            {
                Fly(ref dart, ref pace, way, Frame);
                if (dart.Velocity.Length() < 0.15f) continue;
                float slip = MathF.Abs(Apart(dart.Heading, MathF.Atan2(dart.Velocity.Y, dart.Velocity.X)));
                if (slip > 0.6f) beside += Frame;
            }
            Assert.That(beside, Is.LessThan(0.25f), "for how long it flies sideways");
        }

        [Test]
        public void Nothing_it_arrives_with_throws_it_off(
            [Values(0f, 1.3f, 2.6f, 3.9f, 5.2f)] float angle, [Values(1.15f, 2.4f)] float radius, [Values(0f, 1.6f, 3.2f, 4.8f)] float to,
            [Values(0f, 0.3f, 2.6f)] float speed, [Values(-1.5f, 0f, 3f)] float off, [Values(-1f, 1f)] float way)
        {
            var dart = new LaneEntry(Orbit, Orbit.Seen(radius * Polar(angle), 1f), speed * Polar(to), to + off, 3f, 0f, way);
            OrbitPace pace = Pace(dart, way);
            for (float time = 0f; time < 25f && !dart.Done; time += Frame)
            {
                Fly(ref dart, ref pace, way, Frame);
                Assert.That(dart.Radius, Is.InRange(0.7f * MathF.Min(radius, Lane), 1.25f * MathF.Max(radius, Lane)));
            }
            Assert.That(dart.Done, Is.True);
        }

        [Test]
        public void It_bears_off_slightly_however_far_its_lane_is([Values(0f, 0.8f, 1.6f, 2.4f, 3.2f)] float angle)
        {
            LaneEntry dart = From(angle, 1f, 1f);
            OrbitPace pace = Pace(dart, 1f);
            for (float time = 0f; time < 6f; time += Frame)
            {
                Fly(ref dart, ref pace, 1f, Frame);
                Vector2 outward = Orbit.Seen(Polar(dart.Angle), 1f);
                float along = (dart.Velocity - dart.RadiusSpeed * outward).Length();
                if (along > 0.1f) Assert.That(dart.RadiusSpeed * outward.Length() / along, Is.LessThan(0.45f));
            }
        }

        [Test]
        public void It_leans_into_its_way_over_as_a_pilot_does([Values(-1f, 1f)] float way, [Values(1.2f, 2f)] float radius)
        {
            // Along the near side of its orbit, which bends the least there.
            Vector2 outward = Polar(0.19f - 0.5f * MathF.PI), round = way * new Vector2(-outward.Y, outward.X);
            Vector2 velocity = Orbit.Seen(OrbitSpeed * radius * round, 1f);
            var dart = new LaneEntry(Orbit, Orbit.Seen(radius * outward, 1f), velocity, MathF.Atan2(velocity.Y, velocity.X), 0f, 0f, way);
            for (int i = 0; i < 12; i++) dart.Fly(Orbit, dart.Angle + way * OrbitSpeed * Frame, way * OrbitSpeed, way * OrbitSpeed, Lane, 0f, Frame);

            // To the left it banks above zero. Going round anticlockwise the world is on the left.
            float left = way * (radius > Lane ? 1f : -1f);
            Assert.That(dart.Bank * left, Is.GreaterThan(1f));
        }

        [Test]
        public void One_who_gives_way_stays_further_out()
        {
            LaneEntry freely = From(1f, Lane, 1f), yields = freely;
            OrbitPace pace = Pace(freely, 1f), other = pace;
            for (float time = 0f; time < 1f; time += Frame)
            {
                Fly(ref freely, ref pace, 1f, Frame);
                Fly(ref yields, ref other, 1f, Frame, 0.2f);
            }
            Assert.That(yields.Radius, Is.GreaterThan(freely.Radius + 0.02f));
        }

        [Test]
        public void It_flies_the_same_at_any_frame_rate([Values(0f, 1.6f, 3.2f)] float angle)
        {
            LaneEntry slow = From(angle, 1.3f, 1f, 0.3f), fast = slow;
            float speed = slow.AngleSpeed;
            for (int frame = 0; frame < 60; frame++)
            {
                slow.Fly(Orbit, slow.Angle + speed / 30f, speed, speed, Lane, 0f, 1f / 30f);
                for (int i = 0; i < 4; i++) fast.Fly(Orbit, fast.Angle + speed / 120f, speed, speed, Lane, 0f, 1f / 120f);
                Assert.That(Vector2.Distance(slow.Position, fast.Position), Is.LessThan(0.02f));
                Assert.That(Apart(slow.Heading, fast.Heading), Is.EqualTo(0f).Within(0.04f));
            }
        }

        [Test]
        public void Nothing_moves_while_no_time_passes()
        {
            LaneEntry dart = From(1f, 1.3f, 1f), before = dart;
            dart.Fly(Orbit, dart.Angle + 1f, 0.4f, 0.4f, Lane, 0f, 0f);
            Assert.That(dart, Is.EqualTo(before));
        }
    }
}
