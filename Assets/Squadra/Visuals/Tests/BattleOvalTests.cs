using System;
using System.Numerics;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>Exercises the oval on which the two sides of a battle charge at each other.</summary>
    public class BattleOvalTests
    {
        static readonly BattleOval Oval = new BattleOval(new Vector2(2f, 1f), Vector2.UnitX, 0.5f, 0.66f, 1.95f, true);

        [Test]
        public void Both_sides_charge_at_each_other_and_pass_beside_each_other()
        {
            Oval.At(0f, true, out Vector2 ours, out Vector2 way);
            Oval.At(0f, false, out Vector2 theirs, out Vector2 against);
            Assert.That(way, Is.EqualTo(Vector2.UnitX));
            Assert.That(against, Is.EqualTo(-Vector2.UnitX));
            Assert.That(Vector2.Distance(ours, theirs), Is.EqualTo(BattleOval.Near).Within(1e-4f));
        }

        [Test]
        public void They_wheel_to_the_same_side_and_meet_again_head_on()
        {
            Oval.At(0.5f * Oval.Lap, true, out Vector2 ours, out Vector2 way);
            Oval.At(0.5f * Oval.Lap, false, out Vector2 theirs, out Vector2 against);
            Assert.That(Vector2.Dot(way, against), Is.EqualTo(-1f).Within(1e-3f));
            Assert.That(Vector2.Distance(ours, theirs), Is.EqualTo(BattleOval.Near).Within(1e-3f));
            Assert.That(ours.Y, Is.GreaterThan(1.8f));
        }

        [Test]
        public void They_keep_further_apart_in_the_bends()
        {
            float bend = Oval.Half + 0.5f * MathF.PI * Oval.Radius;
            Oval.At(bend, true, out Vector2 ours, out _);
            Oval.At(Oval.Lap - bend, false, out Vector2 theirs, out _);
            Assert.That(Vector2.Distance(ours, theirs), Is.EqualTo(BattleOval.Apart).Within(1e-3f));
        }

        [TestCase(0.5f, 0.62f, 1.95f)]
        [TestCase(0.35f, 0.52f, 1.95f)]
        [TestCase(0.28f, 0.48f, 2.15f)]
        public void Those_who_follow_each_other_wheel_through_the_gaps_of_the_other_side(float half, float radius, float speed)
        {
            var oval = new BattleOval(default, Vector2.UnitX, half, radius, speed, true);
            float least = 9f;
            for (float t = oval.After(half); t < oval.After(half + 0.5f * MathF.PI * radius); t += 0.01f)
            {
                oval.At(oval.Along(t), true, out Vector2 ours, out _);
                for (int k = 1; k <= 4; k++)
                {
                    oval.At(oval.Along(t - k * oval.Follows), false, out Vector2 theirs, out _);
                    if (theirs.X > half) least = MathF.Min(least, Vector2.Distance(ours, theirs));
                }
            }
            Assert.That(least, Is.GreaterThan(0.17f));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void It_closes_and_has_no_corners(bool defends)
        {
            Oval.At(-0.4f, defends, out Vector2 last, out Vector2 before);
            for (float s = -0.38f; s < 2f * Oval.Lap; s += 0.02f)
            {
                Oval.At(s, defends, out Vector2 at, out Vector2 ahead);
                Assert.That(Vector2.Distance(at, last), Is.LessThan(0.0215f));
                Assert.That(Vector2.Dot(before, ahead), Is.GreaterThan(MathF.Cos(1.35f * 0.02f / Oval.Radius)));
                last = at;
                before = ahead;
            }
            Oval.At(0.2f, defends, out Vector2 once, out _);
            Oval.At(0.2f + Oval.Lap, defends, out Vector2 again, out _);
            Assert.That(Vector2.Distance(once, again), Is.LessThan(1e-3f));
        }

        [Test]
        public void It_begins_with_a_straight_run_in()
        {
            Oval.At(-6f, true, out Vector2 at, out Vector2 way);
            Assert.That(at.X, Is.EqualTo(-4f).Within(1e-3f));
            Assert.That(way, Is.EqualTo(Vector2.UnitX));
        }

        [Test]
        public void Time_and_distance_agree()
        {
            for (float s = -3f; s < 9f; s += 0.17f) Assert.That(Oval.Along(Oval.After(s)), Is.EqualTo(s).Within(1e-3f));
            Assert.That(Oval.SpeedAfter(0f), Is.GreaterThan(Oval.SpeedAfter(0.25f * Oval.LapSeconds)), "they charge faster than they wheel");
        }
    }
}
