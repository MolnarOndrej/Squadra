using System;
using System.Linq;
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

        // Beside the way, as in a seat, the bends of an orbit seen at a slant are far sharper.
        [TestCase(0f, 1f)]
        [TestCase(0.2f, 7f)]
        [TestCase(-0.2f, 7f)]
        public void A_way_out_of_the_orbit_and_back_never_begins_or_ends_a_bend_at_once(float aside, float most)
        {
            const float Ring = 1.6f, Stays = 1.5f, Bends = 0.55f;
            // As far apart as the points are from which a flight tells how its way turns.
            const float Step = 0.05f;
            var orbit = new WorldOrbit(0.4f, 0.19f);
            int planned = 0;
            for (int n = 0; n < 400; n++)
            {
                float angle = 0.7f * n, leaves = angle - Stays / Ring, joins = 1.9f * n;
                OnOrbit(orbit, Ring, leaves, out Vector2 from, out float heading);
                OnOrbit(orbit, Ring, joins, out Vector2 to, out float arriving);
                if (!FlightCourse.TryPlan(from, heading, to, arriving, Bends, (n & 1) != 0, (n & 2) != 0, out FlightCourse course)) continue;
                if (course.Length < 1f) continue;
                planned++;
                FlightRoute route = FlightRoute.Round(orbit, Ring, -1f, angle).ToOrbit(0f, Stays, course, orbit, Ring, -1f, joins);
                Vector2 Seat(float at)
                {
                    FlightPoint point = route.At(at);
                    return point.Position + aside * point.Side;
                }

                float last = float.NaN;
                for (float at = -0.5f; at < route.Length + 2f; at += Step)
                {
                    Vector2 here = Seat(at), before = here - Seat(at - Step), after = Seat(at + Step) - here;
                    float bend = MathF.Atan2(before.X * after.Y - before.Y * after.X, Vector2.Dot(before, after)) / Step;
                    if (!float.IsNaN(last)) Assert.That(MathF.Abs(bend - last), Is.LessThan(most), $"way {n} at {at}");
                    last = bend;
                }
            }
            Assert.That(planned, Is.GreaterThan(100));
        }

        static void OnOrbit(in WorldOrbit orbit, float ring, float angle, out Vector2 place, out float heading)
        {
            var outward = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            place = orbit.Seen(ring * outward, 1f);
            Vector2 way = orbit.Seen(new Vector2(outward.Y, -outward.X), 1f);
            heading = MathF.Atan2(way.Y, way.X);
        }

        [Test]
        public void A_flight_that_is_given_another_way_bends_over_to_it_from_the_bend_it_is_in()
        {
            int changes = 0;
            for (float from = 0f; from < 6f; from += 0.7f)
            {
                var scene = new FlightScene(FlightScene.Room());
                scene.Battle(24, 18, from);
                scene.Fly(4f);
                foreach (FlownDart dart in scene.Others.ToArray()) scene.Remove(dart);
                scene.Fly(FlightScene.Step);
                DartFlight[] flights = scene.Flights.Defending.ToArray();
                float[] bends = flights.Select(f => f.Bend).ToArray();
                scene.Flights.GoHome(true);
                for (int i = 0; i < 240; i++)
                {
                    FlightTask[] tasks = flights.Select(f => f.Task).ToArray();
                    scene.Flights.Fly(FlightScene.Step);
                    for (int k = 0; k < flights.Length; k++)
                    {
                        if (flights[k].Task != tasks[k] || i == 0) changes++;
                        Assert.That(MathF.Abs(flights[k].Bend - bends[k]), Is.LessThan(1.6f), $"flight {k} from {from}, {i} steps after the battle");
                        bends[k] = flights[k].Bend;
                    }
                }
            }
            Assert.That(changes, Is.GreaterThan(40));
        }
    }
}
