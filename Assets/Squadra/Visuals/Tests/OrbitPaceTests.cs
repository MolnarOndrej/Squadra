using System;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>
    /// Exercises how a Dart in orbit closes on its place: gently, all the way, and never by flying backwards,
    /// whatever the frame rate.
    /// </summary>
    public class OrbitPaceTests
    {
        const float Orbit = 0.42f;

        [TestCase(-0.6f, 60)]
        [TestCase(0.6f, 60)]
        [TestCase(-0.6f, 144)]
        [TestCase(0.6f, 20)]
        [TestCase(0.05f, 60)]
        public void It_reaches_its_place_without_ever_flying_backwards(float ahead, int framesPerSecond)
        {
            var pace = new OrbitPace { Ahead = ahead };
            float side = MathF.Sign(ahead);
            float last = 0f;
            for (int i = 0; i < 9 * framesPerSecond; i++)
            {
                pace.Step(Orbit, 1f / framesPerSecond);
                Assert.That(Orbit + pace.Speed, Is.InRange(0.35f * Orbit, 1.5f * Orbit));
                Assert.That(MathF.Abs(pace.Speed - last) * framesPerSecond, Is.LessThan(0.51f), "a jerk");
                Assert.That(pace.Ahead * side, Is.GreaterThan(-0.01f), "past its place");
                last = pace.Speed;
            }
            Assert.That(pace.Ahead, Is.EqualTo(0f).Within(0.01f));
            Assert.That(pace.Speed, Is.EqualTo(0f).Within(0.01f));
        }

        [Test]
        public void One_that_comes_in_hurries_most_of_the_way_round_and_then_keeps_the_orbits_pace()
        {
            // At rest, seen from places that move on without it.
            var pace = new OrbitPace { Joining = true, Ahead = -5f, Speed = -Orbit };
            float seconds = 0f;
            for (; pace.Joining && seconds < 20f; seconds += 1f / 60f)
            {
                pace.Step(Orbit, 1f / 60f);
                Assert.That(Orbit + pace.Speed, Is.GreaterThanOrEqualTo(0f));
            }
            Assert.That(seconds, Is.InRange(4f, 10f));
            Assert.That(MathF.Abs(pace.Speed), Is.LessThan(0.15f));
        }

        [Test]
        public void One_that_falls_back_to_its_place_still_flies([Values(0.2f, 0.6f, 2.5f)] float ahead)
        {
            var pace = new OrbitPace { Ahead = ahead };
            for (int i = 0; i < 1600; i++)
            {
                pace.Step(Orbit, 1f / 60f);
                Assert.That(Orbit + pace.Speed, Is.GreaterThan(0.65f * Orbit), "it all but stands still");
            }
            Assert.That(pace.Ahead, Is.EqualTo(0f).Within(0.01f));
        }

        [Test]
        public void It_pushes_the_way_it_changes_speed()
        {
            var pace = new OrbitPace { Ahead = -0.5f };
            pace.Step(Orbit, 1f / 60f);
            Assert.That(pace.Push, Is.EqualTo(1f));
            pace = new OrbitPace { Ahead = 0.5f };
            pace.Step(Orbit, 1f / 60f);
            Assert.That(pace.Push, Is.EqualTo(-1f));
            pace = default;
            pace.Step(Orbit, 1f / 60f);
            Assert.That(pace.Push, Is.Zero);
        }

        [Test]
        public void Places_that_stand_still_are_reached_from_either_side()
        {
            foreach (float ahead in new[] { -0.4f, 0.4f })
            {
                var pace = new OrbitPace { Ahead = ahead };
                for (int i = 0; i < 600; i++) pace.Step(0f, 1f / 60f);
                Assert.That(pace.Ahead, Is.EqualTo(0f).Within(0.01f));
            }
        }

        [Test]
        public void Nothing_moves_while_no_time_passes()
        {
            var pace = new OrbitPace { Ahead = 0.3f, Speed = 0.1f };
            pace.Step(Orbit, 0f);
            Assert.That(pace.Ahead, Is.EqualTo(0.3f));
            Assert.That(pace.Speed, Is.EqualTo(0.1f));
        }
    }
}
