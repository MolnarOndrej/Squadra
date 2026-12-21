using NUnit.Framework;
using Squadra.Viewpoint;

namespace Squadra.Tests
{
    /// <summary>
    /// Exercises how an area of the map is fitted to the window: the whole area always in view, centred,
    /// at any aspect ratio. The expected views are the ones the game showed before the camera had rules
    /// of its own.
    /// </summary>
    public class ViewFitTests
    {
        const double Tolerance = 1e-4;

        // The main menu's area, 17.8 x 10 around the origin, as it is shown at 16:9, 4:3 and 21:9.
        [TestCase(16.0 / 9.0, -8.9, -5.0063, 17.8, 10.0125)]
        [TestCase(4.0 / 3.0, -8.9, -6.675, 17.8, 13.35)]
        [TestCase(21.0 / 9.0, -11.6667, -5.0, 23.3333, 10.0)]
        [TestCase(1.0, -8.9, -8.9, 17.8, 17.8)]
        public void An_area_is_shown_whole_and_centred_at_any_aspect(double aspect, double x, double y, double width, double height)
        {
            AssertView(ViewFit.Fit(new MapArea(-8.9, -5.0, 17.8, 10.0), aspect), x, y, width, height);
        }

        [Test]
        public void A_view_is_centred_on_its_area_wherever_the_area_lies()
        {
            MapArea view = ViewFit.Fit(new MapArea(-14.2667, 3.0256, 24.4, 11.8088), 16.0 / 9.0);

            Assert.AreEqual(-2.0667, view.Center.X, Tolerance);
            Assert.AreEqual(8.93, view.Center.Y, Tolerance);
            Assert.AreEqual(13.725, view.Height, Tolerance);
        }

        [Test]
        public void A_window_squeezed_to_almost_nothing_still_shows_the_area()
        {
            MapArea view = ViewFit.Fit(new MapArea(0, 0, 10, 10), 0.0);

            Assert.That(view.Width, Is.GreaterThanOrEqualTo(10.0 - Tolerance));
            Assert.That(view.Height, Is.GreaterThanOrEqualTo(10.0));
        }

        // ------------------------------------------------------------ clear of the UI

        // The worlds' area of a map, as a mission, the Sandbox in Edit Mode (HUD bands only) and the Sandbox
        // in Play Mode (HUD bands and the panel) showed it before the covered edges came to the camera.
        static TestCaseData[] Shown() => new TestCaseData[]
        {
            Case("wide 16:9", -15, -6, 30, 12, 16.0 / 9.0, false, -15, -7.8775, 30, 16.875),
            Case("wide 16:9 beside the panel", -15, -6, 30, 12, 16.0 / 9.0, true, -15, -10.3978, 38.961, 21.9156),
            Case("wide 4:3", -15, -6, 30, 12, 4.0 / 3.0, false, -15, -10.69, 30, 22.5),
            Case("wide 4:3 beside the panel", -15, -6, 30, 12, 4.0 / 3.0, true, -15, -14.0504, 38.961, 29.2208),
            Case("wide 21:9", -15, -6, 30, 12, 21.0 / 9.0, false, -18.6667, -7.44, 37.3333, 16),
            Case("wide 21:9 beside the panel", -15, -6, 30, 12, 21.0 / 9.0, true, -15, -7.7888, 38.961, 16.6976),
            Case("tall 16:9", -5, -10, 10, 20, 16.0 / 9.0, false, -23.7037, -12.4, 47.4074, 26.6667),
            Case("tall 16:9 beside the panel", -5, -10, 10, 20, 16.0 / 9.0, true, -21.0453, -12.4, 47.4074, 26.6667),
            Case("tall 4:3", -5, -10, 10, 20, 4.0 / 3.0, false, -17.7778, -12.4, 35.5556, 26.6667),
            Case("tall 4:3 beside the panel", -5, -10, 10, 20, 4.0 / 3.0, true, -15.1193, -12.4, 35.5556, 26.6667),
            Case("tall 21:9", -5, -10, 10, 20, 21.0 / 9.0, false, -31.1111, -12.4, 62.2222, 26.6667),
            Case("tall 21:9 beside the panel", -5, -10, 10, 20, 21.0 / 9.0, true, -28.4527, -12.4, 62.2222, 26.6667),
            Case("small 16:9", -4, -3, 8, 6, 16.0 / 9.0, false, -8.9, -4.7263, 17.8, 10.0125),
            Case("small 16:9 beside the panel", -4, -3, 8, 6, 16.0 / 9.0, true, -8.9, -6.2216, 23.1169, 13.0032),
            Case("small 4:3", -4, -3, 8, 6, 4.0 / 3.0, false, -8.9, -6.395, 17.8, 13.35),
            Case("small 4:3 beside the panel", -4, -3, 8, 6, 4.0 / 3.0, true, -8.9, -8.3888, 23.1169, 17.3377),
            Case("small 21:9", -4, -3, 8, 6, 21.0 / 9.0, false, -11.6667, -4.72, 23.3333, 10),
            Case("small 21:9 beside the panel", -4, -3, 8, 6, 21.0 / 9.0, true, -9.0082, -4.72, 23.3333, 10),
            Case("narrow 16:9", -8.2, -5.5, 16.4, 12.4, 16.0 / 9.0, false, -14.6963, -6.988, 29.3926, 16.5333),
            Case("narrow 16:9 beside the panel", -8.2, -5.5, 16.4, 12.4, 16.0 / 9.0, true, -12.0379, -6.988, 29.3926, 16.5333),
            Case("narrow 4:3", -8.2, -5.5, 16.4, 12.4, 4.0 / 3.0, false, -11.0222, -6.988, 22.0444, 16.5333),
            Case("narrow 4:3 beside the panel", -8.2, -5.5, 16.4, 12.4, 4.0 / 3.0, true, -8.9, -7.3902, 23.1169, 17.3377),
            Case("narrow 21:9", -8.2, -5.5, 16.4, 12.4, 21.0 / 9.0, false, -19.2889, -6.988, 38.5778, 16.5333),
            Case("narrow 21:9 beside the panel", -8.2, -5.5, 16.4, 12.4, 21.0 / 9.0, true, -16.6304, -6.988, 38.5778, 16.5333),
        };

        static readonly CoveredEdges HudBands = new CoveredEdges(0.16, 0.09, 0, 0);

        [TestCaseSource(nameof(Shown))]
        public void A_map_is_fitted_clear_of_the_covered_edges_as_the_game_showed_it(double x, double y, double width,
            double height, double aspect, bool besidePanel, double viewX, double viewY, double viewWidth, double viewHeight)
        {
            CoveredEdges covered = besidePanel ? HudBands.WithRight(0.23) : HudBands;

            MapArea view = ViewFit.Fit(new MapArea(x, y, width, height), covered, aspect, 17.8, 10);

            AssertView(view, viewX, viewY, viewWidth, viewHeight);
        }

        [Test]
        public void The_worlds_stay_clear_of_the_covered_edges()
        {
            var worlds = new MapArea(-15, -6, 30, 12);
            CoveredEdges covered = HudBands.WithRight(0.23);
            foreach (double aspect in new[] { 16.0 / 9.0, 4.0 / 3.0, 21.0 / 9.0 })
            {
                MapArea view = ViewFit.Fit(worlds, covered, aspect, 17.8, 10);

                Assert.That(worlds.YMax, Is.LessThanOrEqualTo(view.YMax - view.Height * covered.Top + Tolerance));
                Assert.That(worlds.YMin, Is.GreaterThanOrEqualTo(view.YMin + view.Height * covered.Bottom - Tolerance));
                Assert.That(worlds.XMax, Is.LessThanOrEqualTo(view.XMax - view.Width * covered.Right + Tolerance));
                Assert.That(worlds.XMin, Is.GreaterThanOrEqualTo(view.XMin - Tolerance));
            }
        }

        [Test]
        public void A_point_is_as_far_from_an_area_as_from_its_nearest_edge()
        {
            var area = new MapArea(0, 0, 10, 5);

            Assert.AreEqual(0, area.DistanceTo(new MapPoint(3, 2)), Tolerance);
            Assert.AreEqual(2, area.DistanceTo(new MapPoint(12, 4)), Tolerance);
            Assert.AreEqual(5, area.DistanceTo(new MapPoint(-3, -4)), Tolerance);
        }

        [Test]
        public void An_edge_cannot_cover_the_whole_screen()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new CoveredEdges(0.5, 0.5, 0, 0));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new CoveredEdges(0, 0, -0.1, 0));
        }

        static void AssertView(MapArea view, double x, double y, double width, double height)
        {
            Assert.AreEqual(x, view.XMin, Tolerance, "left edge");
            Assert.AreEqual(y, view.YMin, Tolerance, "bottom edge");
            Assert.AreEqual(width, view.Width, Tolerance, "width");
            Assert.AreEqual(height, view.Height, Tolerance, "height");
        }

        static TestCaseData Case(string name, double x, double y, double width, double height, double aspect,
            bool besidePanel, double viewX, double viewY, double viewWidth, double viewHeight)
        {
            return new TestCaseData(x, y, width, height, aspect, besidePanel, viewX, viewY, viewWidth, viewHeight)
                .SetName("A_map_is_fitted_as_the_game_showed_it(" + name + ")");
        }
    }
}
