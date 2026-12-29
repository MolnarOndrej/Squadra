using System.Numerics;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>Exercises how something in flight goes over from one motion to another without a jolt.</summary>
    public class DartBlendTests
    {
        static readonly Vector2 Offset = new Vector2(-1.5f, 0.4f);
        static readonly Vector2 Velocity = new Vector2(1.1f, -0.2f);
        static readonly Vector2 Acceleration = new Vector2(-0.6f, 2.3f);

        [Test]
        public void It_starts_with_all_of_the_old_motion()
        {
            var blend = new DartBlend(Offset, Velocity, Acceleration, 1.6f);
            foreach (float time in new[] { 0f, -1f })
            {
                Assert.That(blend.Offset(time), Is.EqualTo(Offset));
                Assert.That(blend.Velocity(time), Is.EqualTo(Velocity));
                Assert.That(blend.Acceleration(time), Is.EqualTo(Acceleration));
            }
        }

        [Test]
        public void It_leaves_nothing_behind_not_even_a_push()
        {
            var blend = new DartBlend(Offset, Velocity, Acceleration, 1.6f);
            Assert.That(blend.Offset(1.5999f).Length(), Is.LessThan(1e-4f));
            Assert.That(blend.Velocity(1.5999f).Length(), Is.LessThan(1e-3f));
            Assert.That(blend.Acceleration(1.5999f).Length(), Is.LessThan(0.02f));
            foreach (float time in new[] { 1.6f, 5f })
            {
                Assert.That(blend.Offset(time), Is.EqualTo(Vector2.Zero));
                Assert.That(blend.Velocity(time), Is.EqualTo(Vector2.Zero));
                Assert.That(blend.Acceleration(time), Is.EqualTo(Vector2.Zero));
            }
        }

        [Test]
        public void Its_speed_and_its_push_are_those_it_moves_with()
        {
            var blend = new DartBlend(Offset, Velocity, Acceleration, 1.2f);
            const float Moment = 0.002f;
            for (float time = Moment; time < 1.4f; time += 0.03f)
            {
                Vector2 moved = (blend.Offset(time + Moment) - blend.Offset(time - Moment)) / (2f * Moment);
                Assert.That(Vector2.Distance(moved, blend.Velocity(time)), Is.LessThan(0.01f), $"after {time} s");
                Vector2 pushed = (blend.Velocity(time + Moment) - blend.Velocity(time - Moment)) / (2f * Moment);
                Assert.That(Vector2.Distance(pushed, blend.Acceleration(time)), Is.LessThan(0.05f), $"after {time} s");
            }
        }

        [Test]
        public void An_offset_alone_only_ever_shrinks()
        {
            var blend = new DartBlend(Vector2.UnitX, Vector2.Zero, Vector2.Zero, 2f);
            Assert.That(blend.Offset(1f).X, Is.EqualTo(0.5f).Within(1e-6f));
            for (float time = 0f; time < 1.9f; time += 0.05f)
                Assert.That(blend.Offset(time + 0.05f).X, Is.InRange(0f, blend.Offset(time).X));
        }
    }
}
