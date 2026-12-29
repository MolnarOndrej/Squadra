using System;
using System.Numerics;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>Exercises the two crossing loops on which the two sides of a battle charge at each other.</summary>
    public class BattleLoopsTests
    {
        static readonly BattleLoops Loops = new BattleLoops(new Vector2(2f, 1f), Vector2.UnitX, 0.95f, 1.95f, true);

        // How sharply a flight turns there, to the left, per unit it flies.
        static float Bend(float at, bool defends)
        {
            Loops.At(at - 0.01f, defends, out _, out Vector2 before);
            Loops.At(at + 0.01f, defends, out _, out Vector2 after);
            return MathF.Asin(before.X * after.Y - before.Y * after.X) / 0.02f;
        }

        [Test]
        public void Both_sides_charge_at_each_other_and_pass_beside_each_other([Values(0, 1, 2)] int charge)
        {
            float at = 0.5f * charge * Loops.Lap;
            Loops.At(at, true, out Vector2 ours, out Vector2 way);
            Loops.At(at, false, out Vector2 theirs, out Vector2 against);
            Assert.That(Vector2.Dot(way, against), Is.LessThan(-0.995f));
            Assert.That(way.X, Is.GreaterThan(0.6f), "the defenders fly outwards");
            Assert.That(Vector2.Distance(ours, theirs), Is.EqualTo(BattleLoops.Near).Within(1e-3f));
            Assert.That(Vector2.Distance(0.5f * (ours + theirs), Loops.Middle), Is.LessThan(0.01f), "always in the same place");
        }

        [Test]
        public void They_charge_by_turns_on_the_one_branch_and_the_other()
        {
            Loops.At(0f, true, out _, out Vector2 once);
            Loops.At(0.5f * Loops.Lap, true, out _, out Vector2 next);
            Loops.At(Loops.Lap, true, out _, out Vector2 again);
            Assert.That(MathF.Acos(Vector2.Dot(once, next)), Is.GreaterThan(0.6f));
            Assert.That(MathF.Acos(Vector2.Dot(once, again)), Is.LessThan(0.6f), "but for how far the loops have turned meanwhile");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void They_break_to_the_one_side_after_one_charge_and_to_the_other_after_the_next(bool defends)
        {
            float quarter = 0.25f * Loops.Lap;
            for (int charge = 0; charge < 4; charge++)
                Assert.That(Bend((2 * charge + 1) * quarter, defends) * Bend((2 * charge + 3) * quarter, defends), Is.LessThan(-0.8f));
        }

        [Test]
        public void They_keep_further_apart_in_the_bends()
        {
            // Half way round the same loop: what the one has come from its charge the other one still has to go to it.
            float off = Loops.Half + 0.8f * Loops.Radius;
            BattleLoops still = Loops.For(0f, false);
            float least = 9f;
            still.At(off, true, out Vector2 ours, out _);
            for (float s = -0.4f; s < 0.4f; s += 0.005f)
            {
                still.At(0.5f * Loops.Lap - off + s, false, out Vector2 theirs, out _);
                least = MathF.Min(least, Vector2.Distance(ours, theirs));
            }
            Assert.That(least, Is.GreaterThan(BattleLoops.Near));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void They_go_on_for_as_long_as_it_takes_and_have_no_corners(bool defends)
        {
            Loops.At(-0.4f, defends, out Vector2 last, out Vector2 before);
            for (float s = -0.38f; s < 3f * Loops.Lap; s += 0.02f)
            {
                Loops.At(s, defends, out Vector2 at, out Vector2 ahead);
                Assert.That(Vector2.Distance(at, last), Is.LessThan(0.0255f));
                Assert.That(Vector2.Dot(before, ahead), Is.GreaterThan(MathF.Cos(1.35f * 0.02f / Loops.Radius)));
                last = at;
                before = ahead;
            }
        }

        [Test]
        public void Nobody_flies_its_own_old_line_again()
        {
            // At the far end of a loop, where the lines of two laps would lie side by side.
            for (int half = 0; half < 2; half++)
            {
                float at = (0.25f + 0.5f * half) * Loops.Lap;
                Loops.At(at, true, out Vector2 once, out _);
                float nearest = 9f;
                for (float s = -0.6f; s < 0.6f; s += 0.02f)
                {
                    Loops.At(at + Loops.Lap + s, true, out Vector2 again, out _);
                    nearest = MathF.Min(nearest, Vector2.Distance(once, again));
                }
                Assert.That(Vector2.Distance(once, Loops.Middle), Is.InRange(1.5f * Loops.Radius, 3.2f * Loops.Radius));
                Loops.At(at + Loops.Lap, true, out Vector2 later, out _);
                Assert.That(Vector2.Distance(once, later), Is.GreaterThan(0.3f));
            }
        }

        [Test]
        public void A_flight_keeps_to_its_own_line_all_the_way()
        {
            BattleLoops beside = Loops.For(0f, false, 0.15f), plain = Loops.For(0f, false);
            for (float s = -1f; s < Loops.Lap; s += 0.1f)
            {
                plain.At(s, true, out Vector2 at, out Vector2 ahead);
                beside.At(s, true, out Vector2 other, out _);
                Assert.That(Vector2.Dot(other - at, new Vector2(-ahead.Y, ahead.X)), Is.EqualTo(0.15f).Within(0.01f));
            }
        }

        [Test]
        public void They_begin_with_a_straight_run_in()
        {
            Loops.At(-6f, true, out Vector2 far, out Vector2 way);
            Loops.At(-3f, true, out Vector2 near, out Vector2 then);
            Assert.That(Vector2.Dot(way, then), Is.GreaterThan(0.93f), "but for how the loops turn meanwhile");
            Assert.That(Vector2.Distance(far, near), Is.EqualTo(3f).Within(0.25f));
        }

        [Test]
        public void Time_and_distance_agree()
        {
            for (float s = -3f; s < 9f; s += 0.17f) Assert.That(Loops.Along(Loops.After(s)), Is.EqualTo(s).Within(1e-3f));
            Assert.That(Loops.SpeedAfter(0f), Is.GreaterThan(Loops.SpeedAfter(0.25f * Loops.LapSeconds)), "they charge faster than they wheel");
        }
    }
}
