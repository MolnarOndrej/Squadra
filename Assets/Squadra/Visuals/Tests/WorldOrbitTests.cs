using System;
using System.Numerics;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>
    /// Exercises the plane Darts orbit in: a flat one changes nothing, a tilted one follows a planet's rings, its
    /// near side is the lower one, hulls point along the path and lean half as far, and unfolding it onto the map
    /// brings a Dart round the world instead of through it.
    /// </summary>
    public class WorldOrbitTests
    {
        const float Near = 1e-4f;
        const float Turn = 2f * MathF.PI;

        // The rings' _RingOpening and _RingRoll, and the leaning orbit of a planet without rings.
        static readonly WorldOrbit Aureole = new WorldOrbit(0.4f, 0.19f);
        static readonly WorldOrbit Rime = new WorldOrbit(0.61f, -0.88f);
        static readonly WorldOrbit Vesper = new WorldOrbit(0.4f, -0.6f);
        static readonly WorldOrbit[] Tilted = { Aureole, Rime, Vesper };

        static Vector2 Polar(float angle, float radius) => new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;

        static float Angle(Vector2 v) => MathF.Atan2(v.Y, v.X);

        static float Apart(float a, float b) => MathF.Abs(MathF.IEEERemainder(a - b, Turn));

        [Test]
        public void A_fully_open_orbit_is_the_round_one()
        {
            var round = new WorldOrbit(1f, 0f);
            for (float a = -4f; a < 4f; a += 0.1f)
            {
                Vector2 place = Polar(a, 1.7f);
                Assert.That(round.Seen(place, 1f), Is.EqualTo(place));
                Assert.That(round.PlaceAt(place, 1f), Is.EqualTo(place));
                Assert.That(round.Heading(a, 1f), Is.EqualTo(a));
                Assert.That(round.Behind(place, 1f), Is.False);
                Assert.That(round.Pose(a, 1f), Is.EqualTo(Quaternion.CreateFromAxisAngle(Vector3.UnitZ, a)));
            }
            Assert.That(round.LowestReach(1.7f, 1f), Is.EqualTo(1.7f));
        }

        [Test]
        public void Any_orbit_is_flat_on_the_map_until_a_Dart_is_laid_into_it()
        {
            foreach (WorldOrbit orbit in Tilted)
            {
                Vector2 place = Polar(orbit.Lean + 1f, 1.4f);
                Assert.That(orbit.Seen(place, 0f), Is.EqualTo(place));
                Assert.That(orbit.Behind(place, 0f), Is.False);
                Assert.That(orbit.Heading(2f, 0f), Is.EqualTo(2f));
            }
        }

        // MappedPlanet.shader's RingPoint with its minor axis, RotateZ((0, 1), roll).
        [TestCase(0.4f, 0.19f)]
        [TestCase(0.61f, -0.88f)]
        public void Darts_at_a_ringed_planet_keep_to_a_circle_of_its_rings(float opening, float roll)
        {
            var orbit = new WorldOrbit(opening, roll);
            var minor = new Vector2(-MathF.Sin(roll), MathF.Cos(roll));
            for (float a = 0f; a < Turn; a += 0.1f)
            {
                Vector2 seen = orbit.Seen(Polar(a, 1.6f), 1f);
                var inRings = new Vector2(Vector2.Dot(seen, new Vector2(minor.Y, -minor.X)), Vector2.Dot(seen, minor) / opening);
                Assert.That(inRings.Length(), Is.EqualTo(1.6f).Within(Near));
            }
        }

        [Test]
        public void The_near_side_is_the_lower_one_and_clockwise_Darts_cross_it_from_right_to_left()
        {
            foreach (WorldOrbit orbit in Tilted)
            {
                float front = orbit.Lean - MathF.PI / 2f;
                Assert.That(orbit.Seen(Polar(front, 1.4f), 1f).Y, Is.LessThan(0f));
                Assert.That(orbit.Behind(Polar(front, 1.4f), 1f), Is.False);
                Assert.That(orbit.Behind(Polar(front + MathF.PI, 1.4f), 1f), Is.True);

                Vector2 travel = orbit.Seen(Polar(front - 0.01f, 1.4f), 1f) - orbit.Seen(Polar(front, 1.4f), 1f);
                Assert.That(travel.X, Is.LessThan(0f));
            }
        }

        [Test]
        public void The_heading_of_travel_matches_the_places_around_it()
        {
            foreach (WorldOrbit orbit in Tilted)
            {
                foreach (float laid in new[] { 0.3f, 1f })
                {
                    for (float a = 0f; a < Turn; a += 0.07f)
                    {
                        Vector2 ahead = orbit.Seen(Polar(a - 0.001f, 1.4f), laid) - orbit.Seen(Polar(a + 0.001f, 1.4f), laid);
                        Assert.That(Apart(orbit.Heading(a - MathF.PI / 2f, laid), Angle(ahead)), Is.LessThan(2e-3f));
                    }
                }
            }
        }

        [Test]
        public void A_heading_follows_a_steady_turn_without_a_jump()
        {
            foreach (WorldOrbit orbit in Tilted)
            {
                float before = orbit.Heading(-9f, 1f);
                for (float a = -8.99f; a < 9f; a += 0.01f)
                {
                    float heading = orbit.Heading(a, 1f);
                    Assert.That(heading - before, Is.InRange(0f, 0.03f));
                    Assert.That(MathF.Abs(heading - a), Is.LessThan(MathF.PI / 2f));
                    before = heading;
                }
            }
        }

        [Test]
        public void A_direction_is_found_from_the_heading_it_is_seen_as()
        {
            var orbit = new WorldOrbit(0.4f, 0.3f);
            foreach (float laid in new[] { 0f, 0.4f, 1f })
                for (float a = -9f; a < 9f; a += 0.13f)
                    Assert.That(orbit.Direction(orbit.Heading(a, laid), laid), Is.EqualTo(a).Within(1e-4f));
        }

        [Test]
        public void A_place_is_found_from_where_it_is_seen_on_either_side()
        {
            foreach (WorldOrbit orbit in Tilted)
            {
                foreach (float laid in new[] { 0f, 0.4f, 1f })
                {
                    for (float a = 0f; a < Turn; a += 0.1f)
                    {
                        Vector2 place = Polar(a, 1.9f);
                        Assert.That(Vector2.Distance(orbit.PlaceAt(orbit.Seen(place, laid), laid), place), Is.LessThan(Near));
                    }
                }
            }
        }

        [Test]
        public void A_hull_points_along_its_heading_and_leans_half_as_far_as_the_orbit()
        {
            foreach (WorldOrbit orbit in Tilted)
            {
                float whole = MathF.Acos(orbit.Seen(Polar(orbit.Lean + MathF.PI / 2f, 1f), 1f).Length());
                var longAxis = new Vector3(Polar(orbit.Lean, 1f), 0f);
                Quaternion before = orbit.Pose(-0.01f, 1f);
                for (float heading = 0f; heading < Turn; heading += 0.01f)
                {
                    Quaternion pose = orbit.Pose(heading, 1f);
                    Vector3 nose = Vector3.Transform(Vector3.UnitX, pose);
                    Vector3 top = Vector3.Transform(-Vector3.UnitZ, pose);

                    Assert.That(Apart(Angle(new Vector2(nose.X, nose.Y)), heading), Is.LessThan(Near));
                    Assert.That(MathF.Acos(-top.Z), Is.EqualTo(whole / 2f).Within(1e-3f));
                    Assert.That(Vector3.Dot(top, longAxis), Is.EqualTo(0f).Within(Near));
                    Assert.That(MathF.Abs(Quaternion.Dot(before, pose)), Is.GreaterThan(0.9999f), "turned without a jump");
                    before = pose;
                }

                // The edge of the plane toward the viewer is the one seen below.
                Vector3 toFront = Vector3.Transform(Vector3.UnitX, orbit.Pose(orbit.Lean - MathF.PI / 2f, 1f));
                Assert.That(toFront.Z, Is.LessThan(0f));
            }
        }

        [Test]
        public void The_lowest_reach_is_where_a_leaning_orbit_dips_furthest()
        {
            foreach (WorldOrbit orbit in Tilted)
            {
                foreach (float laid in new[] { 0f, 0.5f, 1f })
                {
                    float lowest = 0f;
                    for (float a = 0f; a < Turn; a += 0.001f)
                        lowest = MathF.Min(lowest, orbit.Seen(Polar(a, 1.8f), laid).Y);
                    Assert.That(orbit.LowestReach(1.8f, laid), Is.EqualTo(-lowest).Within(Near));
                }
            }
        }

        [Test]
        public void Changing_sides_happens_only_clear_of_the_world()
        {
            var random = new Random(5);
            foreach (WorldOrbit orbit in Tilted)
            {
                for (int i = 0; i < 300; i++)
                {
                    float from = random.NextSingle() * Turn;
                    float turn = (random.NextSingle() - 0.5f) * Turn;
                    float radius = 1.24f + random.NextSingle() * 0.8f;
                    bool behind = orbit.Behind(Polar(from, radius), 1f);
                    for (float t = 0f; t <= 1f; t += 0.002f)
                    {
                        Vector2 place = Polar(from + turn * t, radius);
                        bool now = orbit.Behind(place, 1f - t);
                        if (now != behind) Assert.That(orbit.Seen(place, 1f - t).Length(), Is.GreaterThan(1.2f));
                        behind = now;
                    }
                }
            }
        }

        [TestCase(0f, 0f)]
        [TestCase(-0.4f, 0f)]
        [TestCase(1.1f, 0f)]
        [TestCase(float.NaN, 0f)]
        [TestCase(0.4f, float.NaN)]
        [TestCase(0.4f, float.PositiveInfinity)]
        public void An_orbit_needs_an_opening_up_to_round_and_a_lean(float opening, float lean)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new WorldOrbit(opening, lean));
        }

        // A hull's top is its -Z side, as the view looks along +Z.
        [Test]
        public void A_push_through_the_top_moves_a_Dart_up_the_map()
        {
            foreach (WorldOrbit orbit in Tilted)
            {
                Vector2 rise = orbit.Rise(1f);
                Vector3 top = Vector3.Transform(-Vector3.UnitZ, orbit.Pose(orbit.Lean, 1f));
                Assert.That(Vector2.Dot(Vector2.Normalize(rise), Vector2.Normalize(new Vector2(top.X, top.Y))), Is.EqualTo(1f).Within(Near));
                Assert.That(orbit.Rise(0f).Length(), Is.Zero);
            }
            Assert.That(Aureole.Rise(1f).Length(), Is.EqualTo(MathF.Sqrt(1f - 0.4f * 0.4f)).Within(Near));
        }
    }
}
