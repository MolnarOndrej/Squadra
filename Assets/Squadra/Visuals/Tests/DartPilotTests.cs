using System;
using System.Numerics;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>Exercises how a Dart flies freely: nose first, on its drive and its thrusters, and without a jolt.</summary>
    public class DartPilotTests
    {
        const float Step = 1f / 60f;

        static DartPilot Flying(Vector2 velocity) => new DartPilot { Velocity = velocity, Heading = MathF.Atan2(velocity.Y, velocity.X) };

        static float Off(in DartPilot pilot, Vector2 way) =>
            MathF.Abs(MathF.IEEERemainder(pilot.Heading - MathF.Atan2(way.Y, way.X), 2f * MathF.PI));

        [TestCase(2f, 0f)]
        [TestCase(0f, 1.5f)]
        [TestCase(-2f, 0.1f)]
        [TestCase(-1f, -1f)]
        public void It_comes_to_fly_as_it_is_told_with_its_nose_ahead(float x, float y)
        {
            var wanted = new Vector2(x, y);
            DartPilot pilot = Flying(new Vector2(1.8f, 0f));
            for (int i = 0; i < 120; i++) pilot.Fly(wanted, Vector2.Zero, Vector2.Zero, Step);
            Assert.That(Vector2.Distance(pilot.Velocity, wanted), Is.LessThan(0.03f));
            Assert.That(Off(pilot, wanted), Is.LessThan(0.02f));
            Assert.That(MathF.Abs(pilot.Roll), Is.LessThan(1f), "it flies on level");
            Assert.That(pilot.Thrust.Main, Is.LessThan(0.05f), "the drive rests");
        }

        [Test]
        public void Nothing_it_is_told_makes_it_jump()
        {
            var random = new Random(7);
            DartPilot pilot = default;
            Vector2 wanted = default, face = default, push = default;
            float Any(float most) => (float)(random.NextDouble() * 2.0 - 1.0) * most;
            const float Hardest = 1.5f * (DartPilot.MainPush + DartPilot.SidePush);
            for (int i = 0; i < 4000; i++)
            {
                if (i % 9 == 0) wanted = new Vector2(Any(2.5f), Any(2.5f));
                if (i % 23 == 0) face = random.Next(3) == 0 ? new Vector2(Any(1f), Any(1f)) : default;
                if (i % 31 == 0) push = new Vector2(Any(2f), Any(2f));
                DartPilot before = pilot;
                pilot.Fly(wanted, face, push, Step);
                Assert.That(Vector2.Distance(pilot.Velocity, before.Velocity), Is.LessThan(Hardest * Step));
                Assert.That(Vector2.Distance(pilot.Position, before.Position + before.Velocity * Step), Is.LessThan(Hardest * Step * Step));
                Assert.That(MathF.Abs(pilot.Turn), Is.LessThanOrEqualTo(DartPilot.TopTurn + 1e-4f));
                Assert.That(MathF.Abs(pilot.Turn - before.Turn), Is.LessThan(1.01f * DartPilot.TurnPush * Step));
                Assert.That(MathF.Abs(pilot.Heading - before.Heading), Is.LessThan(1.01f * DartPilot.TopTurn * Step));
                Assert.That(MathF.Abs(pilot.Roll), Is.LessThanOrEqualTo(DartPilot.MostBank));
                Assert.That(MathF.Abs(pilot.Roll - before.Roll), Is.LessThan(18f), "it rolls over at once");
            }
        }

        [Test]
        public void It_burns_to_speed_up_and_uses_its_thrusters_to_slow_down()
        {
            DartPilot pilot = Flying(new Vector2(0.5f, 0f));
            for (int i = 0; i < 8; i++) pilot.Fly(new Vector2(2.4f, 0f), Vector2.Zero, Vector2.Zero, Step);
            Assert.That(pilot.Thrust.Main, Is.GreaterThan(0.6f));
            Assert.That(pilot.Velocity.X, Is.GreaterThan(0.8f));

            pilot = Flying(new Vector2(2.4f, 0f));
            for (int i = 0; i < 8; i++) pilot.Fly(new Vector2(0.5f, 0f), Vector2.Zero, Vector2.Zero, Step);
            Assert.That(pilot.Thrust.Main, Is.Zero);
            Assert.That(pilot.Thrust.Lift, Is.GreaterThan(0.2f));
            Assert.That(pilot.Velocity.X, Is.LessThan(2f));
        }

        [TestCase(1f)]
        [TestCase(-1f)]
        public void It_banks_into_a_turn_and_skids_through_it(float side)
        {
            DartPilot pilot = Flying(new Vector2(2f, 0f));
            float roll = 0f, skid = 0f;
            for (int i = 0; i < 30; i++)
            {
                pilot.Fly(new Vector2(0f, 2f * side), Vector2.Zero, Vector2.Zero, Step);
                roll = MathF.Max(roll, pilot.Roll * side);
                Vector2 nose = pilot.Nose;
                skid = MathF.Max(skid, (pilot.Velocity.X * nose.Y - pilot.Velocity.Y * nose.X) * side);
            }
            Assert.That(roll, Is.GreaterThan(25f));
            Assert.That(skid, Is.InRange(0.2f, 1.6f));
        }

        [Test]
        public void It_can_move_aside_with_its_nose_held_on_something()
        {
            DartPilot pilot = default;
            var foe = new Vector2(1f, 0f);
            for (int i = 0; i < 60; i++) pilot.Fly(new Vector2(0f, 0.5f), foe, Vector2.Zero, Step);
            Assert.That(Off(pilot, foe), Is.LessThan(0.01f));
            Assert.That(pilot.Velocity.Y, Is.EqualTo(0.5f).Within(0.02f));
        }

        [Test]
        public void A_long_turn_goes_on_the_way_it_began()
        {
            // The way back becomes the shorter one as it starts to turn.
            DartPilot pilot = Flying(new Vector2(2f, 0f));
            pilot.Turn = 3f;
            float least = 0f;
            for (int i = 0; i < 40; i++)
            {
                pilot.Fly(new Vector2(-2f, -0.4f), Vector2.Zero, Vector2.Zero, Step);
                least = MathF.Min(least, pilot.Turn);
            }
            Assert.That(least, Is.Zero);
            Assert.That(pilot.Heading, Is.GreaterThan(2.4f));
        }

        [Test]
        public void A_slow_frame_makes_little_difference()
        {
            DartPilot once = Flying(new Vector2(1.5f, 0f)), often = once;
            var wanted = new Vector2(-1f, 1.6f);
            for (int i = 0; i < 10; i++)
            {
                once.Fly(wanted, Vector2.Zero, Vector2.Zero, 0.1f);
                for (int k = 0; k < 12; k++) often.Fly(wanted, Vector2.Zero, Vector2.Zero, 0.1f / 12f);
            }
            Assert.That(Vector2.Distance(once.Position, often.Position), Is.LessThan(0.1f));
            Assert.That(once.Heading, Is.EqualTo(often.Heading).Within(0.05f));
        }
    }
}
