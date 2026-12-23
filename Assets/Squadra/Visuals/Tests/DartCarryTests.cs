using System.Numerics;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>Exercises how a Dart goes over from one motion to another without a jump, a stop or a detour.</summary>
    public class DartCarryTests
    {
        [Test]
        public void It_starts_where_and_as_fast_as_the_Dart_is_and_leaves_nothing_behind()
        {
            var offset = new Vector2(-1.5f, 0.4f);
            var velocity = new Vector2(1.1f, -0.2f);
            var carry = new DartCarry(offset, velocity, 1.6f);
            Assert.That(carry.Offset(0f), Is.EqualTo(offset));
            Assert.That(carry.Velocity(0f), Is.EqualTo(velocity));
            Assert.That(carry.Offset(1.5999f).Length(), Is.LessThan(1e-4f));
            Assert.That(carry.Velocity(1.5999f).Length(), Is.LessThan(1e-3f));
            foreach (float time in new[] { 1.6f, 5f })
            {
                Assert.That(carry.Offset(time), Is.EqualTo(Vector2.Zero));
                Assert.That(carry.Velocity(time), Is.EqualTo(Vector2.Zero));
                Assert.That(carry.Share(time), Is.EqualTo(1f));
            }
        }

        [Test]
        public void Its_speed_is_how_fast_it_moves()
        {
            var carry = new DartCarry(new Vector2(2f, -1f), new Vector2(0.3f, 0.9f), 1.2f);
            const float Moment = 0.002f;
            for (float time = Moment; time < 1.4f; time += 0.03f)
            {
                Vector2 moved = (carry.Offset(time + Moment) - carry.Offset(time - Moment)) / (2f * Moment);
                Assert.That(Vector2.Distance(moved, carry.Velocity(time)), Is.LessThan(0.01f), $"after {time} s");
            }
        }

        [TestCase(0.4f, 1f)]
        [TestCase(3f, 1.2f)]
        public void Given_its_time_it_only_ever_slows_down(float distance, float speed)
        {
            var carry = new DartCarry(new Vector2(-distance, 0f), new Vector2(speed, 0f), DartCarry.SecondsFor(distance, speed));
            float last = speed;
            for (float time = 0f; time < carry.Seconds; time += 0.01f)
            {
                Assert.That(carry.Offset(time).X, Is.LessThanOrEqualTo(0f), "past the end");
                Assert.That(carry.Velocity(time).X, Is.InRange(0f, last + 1e-4f));
                last = carry.Velocity(time).X;
            }
            Assert.That(carry.Velocity(0.5f * carry.Seconds).X, Is.EqualTo(0.75f * speed).Within(1e-3f), "it dawdles");
        }

        [Test]
        public void It_comes_over_steadily()
        {
            var carry = new DartCarry(Vector2.One, Vector2.Zero, 2f);
            Assert.That(carry.Share(-1f), Is.Zero);
            Assert.That(carry.Offset(-1f), Is.EqualTo(Vector2.One));
            Assert.That(carry.Share(1f), Is.EqualTo(0.5f).Within(1e-6f));
            for (float time = 0f; time < 1.9f; time += 0.05f)
                Assert.That(carry.Share(time + 0.05f), Is.GreaterThan(carry.Share(time)));
        }
    }
}
