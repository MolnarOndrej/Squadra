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

        static void AssertView(MapArea view, double x, double y, double width, double height)
        {
            Assert.AreEqual(x, view.XMin, Tolerance, "left edge");
            Assert.AreEqual(y, view.YMin, Tolerance, "bottom edge");
            Assert.AreEqual(width, view.Width, Tolerance, "width");
            Assert.AreEqual(height, view.Height, Tolerance, "height");
        }
    }
}
