using System;
using System.Numerics;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>Exercises the plain way of a flight: a bend, a straight line and another bend.</summary>
    public class FlightCourseTests
    {
        [Test]
        public void It_ends_where_and_as_it_is_to_and_never_bends_harder()
        {
            var random = new Random(3);
            float Any(float most) => (float)(random.NextDouble() * 2.0 - 1.0) * most;
            int planned = 0;
            for (int n = 0; n < 400; n++)
            {
                var from = new Vector2(Any(3f), Any(3f));
                var to = new Vector2(Any(3f), Any(3f));
                float heading = Any(MathF.PI), arriving = Any(MathF.PI);
                if (!FlightCourse.TryPlan(from, heading, to, arriving, 0.6f, (n & 1) != 0, (n & 2) != 0, out FlightCourse course)) continue;
                planned++;
                course.At(0f, out Vector2 first, out float before);
                course.At(course.Length, out Vector2 last, out float after);
                Assert.That(Vector2.Distance(first, from), Is.LessThan(1e-3f));
                Assert.That(Vector2.Distance(last, to), Is.LessThan(5e-3f));
                Assert.That(MathF.IEEERemainder(after - arriving, 2f * MathF.PI), Is.Zero.Within(5e-3f));
                float turned = 0f;
                for (float s = 0.02f; s < course.Length; s += 0.02f)
                {
                    course.At(s, out Vector2 at, out float direction);
                    Assert.That(Vector2.Distance(at, first), Is.LessThan(0.0201f));
                    Assert.That(MathF.Abs(direction - before), Is.LessThan(0.02f / 0.6f + 1e-3f));
                    turned += MathF.Abs(direction - before);
                    first = at;
                    before = direction;
                }
                Assert.That(turned, Is.EqualTo(course.Turning).Within(0.08f));
            }
            Assert.That(planned, Is.GreaterThan(250));
        }

        [Test]
        public void It_goes_straight_on_before_and_after()
        {
            Assert.That(FlightCourse.TryPlan(default, 0f, new Vector2(3f, 2f), 0.5f * MathF.PI, 0.5f, false, true, out FlightCourse course));
            course.At(-1f, out Vector2 at, out float direction);
            Assert.That(Vector2.Distance(at, new Vector2(-1f, 0f)), Is.LessThan(1e-4f));
            Assert.That(direction, Is.Zero);
            course.At(course.Length + 1f, out at, out direction);
            Assert.That(Vector2.Distance(at, new Vector2(3f, 3f)), Is.LessThan(5e-3f));
        }
    }
}
