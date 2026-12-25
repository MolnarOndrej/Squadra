using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class SiteCrewTests
    {
        const float DroneWidth = 0.3f;
        const float Frame = 1f / 60f;
        const float PaceAtRest = 0.4f;

        public sealed class BuildingSite
        {
            public string Name;
            public Vector2 Dock;
            public Vector3 Lamp;
            public Vector3 Stock;
            public WorkPoint[] Points;

            public override string ToString() => Name;
        }

        // The marks in the models of the building sites (Stock and Work, Art/HomeBase/places.py), the places' lights
        // (Places.asset) and where their docks stand on the wheel.
        static IEnumerable<BuildingSite> Sites()
        {
            Vector3 up = Vector3.UnitY;
            Vector3 ahead = Vector3.UnitZ;
            yield return Site("evasion-field", new Vector2(5.2f, 11.1f), new Vector3(-1.1f, 1.3f, -0.9f), new Vector3(-2.4f, 0.164f, -0.17f), Roof(-3.2f, 0.738f, -0.37f));
            yield return Site("hangar", new Vector2(3.1f, -4.4f), new Vector3(0.1f, 1.6f, -1.9f), new Vector3(1.02f, 0.164f, -2.32f), new[]
            {
                Point(-2.055f, 1.449f, 0.32f, new Vector3(-0.6f, 0.8f, 0f), new Vector3(0.8f, 0.6f, 0f)),
                Point(-1.869f, 1.587f, 0.32f, new Vector3(-0.6f, 0.8f, 0f), new Vector3(0.8f, 0.6f, 0f)),
                Point(-1.682f, 1.725f, 0.32f, new Vector3(-0.6f, 0.8f, 0f), new Vector3(0.8f, 0.6f, 0f)),
                Point(-1.169f, 1.988f, 0.32f, new Vector3(-0.28f, 0.96f, 0f), new Vector3(0.96f, 0.28f, 0f)),
                Point(-0.946f, 2.052f, 0.32f, new Vector3(-0.28f, 0.96f, 0f), new Vector3(0.96f, 0.28f, 0f)),
                Point(-0.723f, 2.116f, 0.32f, new Vector3(-0.28f, 0.96f, 0f), new Vector3(0.96f, 0.28f, 0f)),
                Point(-0.313f, 2.191f, 0.32f, up, Vector3.UnitX),
            });
            yield return Site("flight-range", new Vector2(-11.8f, 4f), new Vector3(0f, 1.8f, -0.8f), new Vector3(-0.25f, 0.164f, -0.92f), new[]
            {
                Point(-0.882f, 0.2f, -0.557f, new Vector3(0.25f, 0.02f, -0.97f), up),
                Point(-0.883f, 0.43f, -0.552f, new Vector3(0.25f, 0.02f, -0.97f), up),
                Point(-0.713f, 0.2f, -0.272f, new Vector3(0.97f, 0.02f, 0.25f), up),
                Point(-0.718f, 0.43f, -0.273f, new Vector3(0.97f, 0.02f, 0.25f), up),
                Point(-1.167f, 0.2f, -0.388f, new Vector3(-0.97f, 0.02f, -0.25f), up),
                Point(-1.162f, 0.43f, -0.387f, new Vector3(-0.97f, 0.02f, -0.25f), up),
            });
            yield return Site("gunnery-range", new Vector2(12.3f, 3.6f), new Vector3(0f, 1.4f, -0.6f), new Vector3(0.62f, 0.164f, -0.62f), new[]
            {
                Point(-0.405f, 0.199f, 0.23f, new Vector3(0.2f, 0.03f, -0.98f), up),
                Point(-0.406f, 0.314f, 0.233f, new Vector3(0.2f, 0.03f, -0.98f), up),
                Point(-0.154f, 0.254f, 0.51f, new Vector3(0.98f, 0.04f, 0.2f), up),
                Point(-0.746f, 0.254f, 0.39f, new Vector3(-0.98f, 0.04f, -0.2f), up),
                Point(-0.43f, 0.431f, 0.352f, up, new Vector3(-0.2f, 0f, 0.98f)),
                Point(-0.47f, 0.431f, 0.548f, up, new Vector3(-0.2f, 0f, 0.98f)),
            });
            yield return Site("shield-lab", new Vector2(-2.6f, -5.6f), new Vector3(0f, 1.5f, -0.6f), new Vector3(0.42f, 0.164f, 0.98f), new[]
            {
                Point(0.645f, 0.361f, -0.883f, new Vector3(-0.7f, 0.1f, -0.7f), up),
                Point(0.67f, 0.717f, -0.858f, new Vector3(-0.7f, 0.1f, -0.7f), up),
                Point(0.883f, 0.361f, -0.883f, new Vector3(0.7f, 0.1f, -0.7f), up),
                Point(0.858f, 0.717f, -0.858f, new Vector3(0.7f, 0.1f, -0.7f), up),
                Point(-0.847f, 0.792f, -0.847f, new Vector3(-0.69f, 0.19f, -0.69f), up),
                Point(-0.681f, 0.792f, -0.847f, new Vector3(0.69f, 0.19f, -0.69f), up),
                Point(0.645f, 0.361f, 0.645f, new Vector3(-0.7f, 0.1f, -0.7f), up),
                Point(0.67f, 0.717f, 0.67f, new Vector3(-0.7f, 0.1f, -0.7f), up),
                Point(0.883f, 0.361f, 0.645f, new Vector3(0.7f, 0.1f, -0.7f), up),
                Point(0.858f, 0.717f, 0.67f, new Vector3(0.7f, 0.1f, -0.7f), up),
            });
            yield return Site("fuel-depot", new Vector2(6.45f, 1.7f), new Vector3(0.2f, 1.9f, -0.7f), new Vector3(-0.78f, 0.19f, -0.92f), new[]
            {
                Point(-0.148f, 0.717f, -1.329f, new Vector3(-0.6f, -0.13f, -0.79f), up),
                Point(0.201f, 0.716f, -1.446f, new Vector3(0.13f, -0.13f, -0.98f), up),
                Point(0.548f, 0.717f, -1.329f, new Vector3(0.6f, -0.13f, -0.79f), up),
                Point(-0.142f, 0.956f, -1.321f, new Vector3(-0.6f, 0.13f, -0.79f), up),
                Point(0.201f, 0.958f, -1.436f, new Vector3(0.12f, 0.38f, -0.92f), up),
                Point(0.542f, 0.958f, -1.321f, new Vector3(0.56f, 0.38f, -0.73f), up),
                Point(-0.077f, 1.169f, -1.232f, new Vector3(-0.48f, 0.61f, -0.63f), up),
                Point(0.477f, 1.169f, -1.232f, new Vector3(0.48f, 0.61f, -0.63f), up),
                Point(0.201f, 1.326f, -1.155f, new Vector3(0.08f, 0.79f, -0.61f), up),
            });
            yield return Site("repair-dock", new Vector2(-6.2f, 0.1f), new Vector3(0f, 1.5f, -1.4f), new Vector3(-0.55f, 0.19f, 1.4f), Roof(-0.36f, 1.438f, -0.2f));

            BuildingSite Site(string name, Vector2 dock, Vector3 lamp, Vector3 stock, WorkPoint[] points) =>
                new BuildingSite { Name = name, Dock = dock, Lamp = lamp, Stock = stock, Points = points };

            // Five by two plates lying on a roof, as places.py sets them.
            WorkPoint[] Roof(float x, float y, float z)
            {
                var points = new WorkPoint[10];
                for (int i = 0; i < points.Length; i++) points[i] = new WorkPoint(new Vector3(x + i % 5 * 0.352f, y, z + i / 5 * 0.232f), up, ahead);
                return points;
            }

            WorkPoint Point(float x, float y, float z, Vector3 outward, Vector3 along)
            {
                outward = Vector3.Normalize(outward);
                along = Vector3.Normalize(along - outward * Vector3.Dot(along, outward));
                return new WorkPoint(new Vector3(x, y, z), outward, along);
            }
        }

        // As PlaceSite sends them.
        static SiteCrew Crew(SiteWork work, BuildingSite site)
        {
            var crew = new SiteCrew(work, site.Points, site.Lamp);
            float share = Fraction(site.Dock.X * 0.98f + site.Dock.Y * 0.72f);
            int drones = SiteCrew.Fitting(site.Points, 3);
            for (int i = 0; i < drones; i++)
            {
                float side = (i - (drones - 1) * 0.5f) * 65f * MathF.PI / 180f;
                float down = 48f * MathF.PI / 180f;
                var front = new Vector3(MathF.Sin(side) * MathF.Cos(down), -MathF.Sin(down), MathF.Cos(side) * MathF.Cos(down));
                float own = Fraction(share + i * 0.41f);
                crew.Add(site.Stock - front * 0.24f, front, i * site.Points.Length / drones, own, 0.85f + 0.3f * Fraction(own * 7f));
            }

            return crew;
        }

        static float Fraction(float value) => value - MathF.Floor(value);

        // The pace a site has as the player comes and goes: at rest, highlighted, and with its drones answering a click.
        static float PaceAt(float seconds)
        {
            float round = seconds % 47f;
            if (round > 30f && round < 31.3f) return 0f;

            return PaceAtRest + (1f - PaceAtRest) * Math.Min(Math.Max(MathF.Sin(seconds * 0.31f) * 3f, 0f), 1f);
        }

        static float Nearest(SiteCrew crew)
        {
            float nearest = float.MaxValue;
            for (int i = 0; i < crew.Drones.Count; i++)
                for (int j = 0; j < i; j++) nearest = Math.Min(nearest, Vector3.Distance(crew.Drones[i].Position, crew.Drones[j].Position));
            return nearest;
        }

        [TestCaseSource(nameof(Sites))]
        public void No_two_drones_come_closer_than_one_is_wide_in_ten_minutes(BuildingSite site)
        {
            SiteCrew crew = Crew(new SiteWork(site.Points.Length), site);
            float nearest = Nearest(crew);
            float when = 0f;
            for (int frame = 0; frame < 36000; frame++)
            {
                float seconds = frame * Frame;
                foreach (CrewDrone drone in crew.Drones) drone.Advance(Frame * PaceAt(seconds), Frame);
                float now = Nearest(crew);
                if (now >= nearest) continue;

                nearest = now;
                when = seconds;
            }

            TestContext.WriteLine($"nearest {nearest:F3} at {when:F1} s");
            Assert.GreaterOrEqual(nearest, DroneWidth, $"at {when:F1} s");
        }

        [Test]
        public void A_roof_too_narrow_for_three_takes_two_who_never_lock_each_other_in()
        {
            var row = new WorkPoint[5];
            for (int i = 0; i < row.Length; i++) row[i] = new WorkPoint(new Vector3(i * 0.352f, 0f, 0f), Vector3.UnitY, Vector3.UnitZ);
            Assert.AreEqual(2, SiteCrew.Fitting(row, 3));

            var wide = new WorkPoint[5];
            for (int i = 0; i < wide.Length; i++) wide[i] = new WorkPoint(new Vector3(i * 1f, 0f, 0f), Vector3.UnitY, Vector3.UnitZ);
            Assert.AreEqual(3, SiteCrew.Fitting(wide, 3));
            Assert.AreEqual(1, SiteCrew.Fitting(new[] { row[0], row[1] }, 3));
        }

        [Test]
        public void Coming_back_finds_the_plates_as_they_were()
        {
            foreach (BuildingSite site in Sites())
            {
                int points = site.Points.Length;
                var work = new SiteWork(points);
                work.Place(1);
                work.Place(points - 1);
                work.Resume();
                Crew(work, site);

                Assert.AreEqual(2, work.Placed);
                Assert.IsTrue(work.IsPlaced(1) && work.IsPlaced(points - 1));
            }
        }

        [TestCaseSource(nameof(Sites))]
        public void They_go_on_building_and_nobody_waits_for_long(BuildingSite site)
        {
            var work = new SiteWork(site.Points.Length);
            SiteCrew crew = Crew(work, site);
            float full = 0f;
            var idle = new float[crew.Drones.Count];
            float longest = 0f;
            float waited = 0f;
            for (int frame = 0; frame < 36000; frame++)
            {
                for (int i = 0; i < crew.Drones.Count; i++)
                {
                    CrewDrone drone = crew.Drones[i];
                    drone.Advance(Frame * PaceAtRest, Frame);
                    bool waits = drone.Task == BuilderTask.Wait || drone.Share <= 0f;
                    idle[i] = waits ? idle[i] + Frame : 0f;
                    longest = Math.Max(longest, idle[i]);
                    if (waits) waited += Frame;
                }

                if (full == 0f && work.Placed == site.Points.Length) full = frame * Frame;
            }

            TestContext.WriteLine($"all {site.Points.Length} plates on after {full:F0} s, waited {waited / 18f:F1} % of the time, at most {longest:F1} s at once, welds {crew.Drones[0].Welds} and {crew.Drones[1].Welds} of {crew.Drones.Count} drones");
            Assert.Greater(full, 0f, "Not all plates are on.");
            Assert.Less(longest, 20f);
            foreach (CrewDrone drone in crew.Drones) Assert.Greater(drone.Welds, 15);
        }

        [TestCaseSource(nameof(Sites))]
        public void They_fly_without_a_jump_also_as_they_swing_aside(BuildingSite site)
        {
            SiteCrew crew = Crew(new SiteWork(site.Points.Length), site);
            var before = new Vector3[crew.Drones.Count];
            for (int i = 0; i < before.Length; i++) before[i] = crew.Drones[i].Position;
            float farthest = 0f;
            for (int frame = 0; frame < 36000; frame++)
            {
                for (int i = 0; i < before.Length; i++)
                {
                    CrewDrone drone = crew.Drones[i];
                    drone.Advance(Frame, Frame);
                    farthest = Math.Max(farthest, Vector3.Distance(drone.Position, before[i]));
                    before[i] = drone.Position;
                }
            }

            TestContext.WriteLine($"fastest {farthest / Frame:F2} units a second");
            Assert.Less(farthest / Frame, 2.5f);
        }
    }
}
