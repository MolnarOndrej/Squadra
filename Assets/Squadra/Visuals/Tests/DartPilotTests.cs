using System;
using System.Numerics;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>Exercises how a Dart flies along a way it is given: nose first, banked, and without a jolt.</summary>
    public class DartPilotTests
    {
        const float Step = 1f / 60f;

        static DartPilot Flying(Vector2 velocity) => new DartPilot { Velocity = velocity, Heading = MathF.Atan2(velocity.Y, velocity.X) };

        static float Off(in DartPilot pilot, Vector2 way) =>
            MathF.Abs(MathF.IEEERemainder(pilot.Heading - MathF.Atan2(way.Y, way.X), 2f * MathF.PI));

        // Flies round a circle about the origin, from its rightmost point on.
        static void Round(ref DartPilot pilot, float radius, float speed, float left, float time)
        {
            float angle = left * speed / radius * time;
            var place = new Vector2(radius * MathF.Cos(angle), radius * MathF.Sin(angle));
            Vector2 velocity = left * speed * new Vector2(-MathF.Sin(angle), MathF.Cos(angle));
            pilot.Follow(place, velocity, left * speed / radius, left * speed / radius, Vector2.Zero, Step);
        }

        [TestCase(1f)]
        [TestCase(-1f)]
        public void It_flies_a_bend_on_its_line_with_its_nose_ahead_and_leans_into_it(float left)
        {
            const float Radius = 0.65f, Speed = 1.8f;
            var pilot = new DartPilot { Position = new Vector2(Radius, 0f), Velocity = new Vector2(0f, left * Speed), Heading = left * 0.5f * MathF.PI };
            for (int i = 1; i < 240; i++)
            {
                Round(ref pilot, Radius, Speed, left, i * Step);
                if (i < 40) continue;
                Assert.That(pilot.Position.Length(), Is.EqualTo(Radius).Within(0.03f));
                Assert.That(Off(pilot, pilot.Velocity), Is.LessThan(0.12f));
                Assert.That(pilot.Roll * left, Is.InRange(35f, DartPilot.MostBank));
            }
        }

        [Test]
        public void It_leans_before_a_bend_begins()
        {
            DartPilot pilot = Flying(new Vector2(2f, 0f));
            for (int i = 1; i <= 8; i++) pilot.Follow(new Vector2(2f * i * Step, 0f), new Vector2(2f, 0f), 0f, 2.5f, Vector2.Zero, Step);
            Assert.That(pilot.Roll, Is.GreaterThan(12f));
            Assert.That(MathF.Abs(pilot.Heading), Is.LessThan(0.02f));
        }

        [Test]
        public void It_closes_up_to_its_place_from_the_side()
        {
            DartPilot pilot = Flying(new Vector2(1.5f, 0f));
            pilot.Position = new Vector2(0f, 0.6f);
            Vector2 place = default;
            for (int i = 0; i < 150; i++)
            {
                place += new Vector2(1.5f * Step, 0f);
                pilot.Follow(place, new Vector2(1.5f, 0f), 0f, 0f, Vector2.Zero, Step);
                Assert.That(pilot.Velocity.X, Is.GreaterThan(0.4f), "it never turns back for it");
            }
            Assert.That(Vector2.Distance(pilot.Position, place), Is.LessThan(0.02f));
            Assert.That(MathF.Abs(pilot.Roll), Is.LessThan(1f));
        }

        [Test]
        public void Nothing_it_is_told_makes_it_jump()
        {
            var random = new Random(7);
            DartPilot pilot = default;
            Vector2 place = default, velocity = default, push = default;
            float turn = 0f;
            float Any(float most) => (float)(random.NextDouble() * 2.0 - 1.0) * most;
            const float Hardest = 1.5f * (DartPilot.MainPush + DartPilot.SidePush);
            for (int i = 0; i < 4000; i++)
            {
                if (i % 9 == 0) velocity = new Vector2(Any(2.5f), Any(2.5f));
                if (i % 40 == 0) place = pilot.Position + new Vector2(Any(2f), Any(2f));
                if (i % 23 == 0) turn = Any(6f);
                if (i % 31 == 0) push = new Vector2(Any(2f), Any(2f));
                DartPilot before = pilot;
                pilot.Follow(place, velocity, turn, turn, push, Step);
                Assert.That(Vector2.Distance(pilot.Velocity, before.Velocity), Is.LessThan(Hardest * Step));
                Assert.That(Vector2.Distance(pilot.Position, before.Position + before.Velocity * Step), Is.LessThan(Hardest * Step * Step));
                Assert.That(MathF.Abs(pilot.Turn), Is.LessThanOrEqualTo(DartPilot.TopTurn + 1e-4f));
                Assert.That(MathF.Abs(pilot.Turn - before.Turn), Is.LessThan(1.01f * DartPilot.TurnPush * Step));
                Assert.That(MathF.Abs(pilot.Roll), Is.LessThanOrEqualTo(DartPilot.MostBank));
                Assert.That(MathF.Abs(pilot.Roll - before.Roll), Is.LessThan(18f), "it rolls over at once");
            }
        }

        [Test]
        public void It_burns_to_speed_up_and_uses_its_thrusters_to_slow_down()
        {
            DartPilot pilot = Flying(new Vector2(0.5f, 0f));
            for (int i = 1; i <= 8; i++) pilot.Follow(new Vector2(2.4f * i * Step, 0f), new Vector2(2.4f, 0f), 0f, 0f, Vector2.Zero, Step);
            Assert.That(pilot.Thrust.Main, Is.GreaterThan(0.6f));
            Assert.That(pilot.Velocity.X, Is.GreaterThan(0.8f));

            pilot = Flying(new Vector2(2.4f, 0f));
            for (int i = 1; i <= 8; i++) pilot.Follow(new Vector2(0.5f * i * Step, 0f), new Vector2(0.5f, 0f), 0f, 0f, Vector2.Zero, Step);
            Assert.That(pilot.Thrust.Main, Is.Zero);
            Assert.That(pilot.Thrust.Lift, Is.GreaterThan(0.2f));
            Assert.That(pilot.Velocity.X, Is.LessThan(2.1f));
        }

        [Test]
        public void No_time_changes_nothing()
        {
            DartPilot pilot = Flying(new Vector2(1f, 0f)), before = pilot;
            pilot.Follow(new Vector2(3f, 3f), new Vector2(0f, 2f), 1f, 1f, new Vector2(1f, 1f), 0f);
            Assert.That(pilot, Is.EqualTo(before));
        }
    }
}
