using NUnit.Framework;
using Squadra.Viewpoint;

namespace Squadra.Tests
{
    /// <summary>
    /// Exercises what a press of the left button on the battlefield turns into: a click for the scene's
    /// orders or a drag that pans the map, on a map that has room to move and on one shown whole, which
    /// has none.
    /// </summary>
    public class MapPressTests
    {
        const double Wide = 16.0 / 9.0;
        const double Threshold = 0.01;
        const double Reach = 0.05;

        static readonly CoveredEdges HudBands = new CoveredEdges(0.16, 0.09, 0, 0);
        static readonly MapArea LargeMap = new MapArea(-30, -20, 60, 40);
        static readonly MapArea SmallMap = new MapArea(-4, -3, 8, 6);
        static readonly MapPoint At = new MapPoint(0.5, 0.5);

        static CameraView Opened(MapArea map)
        {
            var view = new CameraView(new CameraTuning
            {
                StartingWidth = 17.8,
                StartingHeight = 10,
                ClosestHeight = 3.5,
                Border = 1,
                ZoomStep = 1.25,
                ZoomEaseSeconds = 0.15,
                MoveSpeed = 1,
                MoveEaseSeconds = 0.15,
                WholeMapEaseSeconds = 1,
            });
            view.Open(map, HudBands, Wide, new[] { new MapPoint(0, 0) });
            return view;
        }

        // Presses at the middle of the screen, moves by each step in turn, in screen heights, and lets go.
        static bool Clicks(CameraView view, params (double Right, double Up)[] cursor)
        {
            var press = new MapPress();
            press.Begin(At);
            foreach ((double right, double up) in cursor)
                press.MoveTo(view, At + new MapPoint(right / Wide, up), Threshold, Reach);
            return press.Release(view);
        }

        [Test]
        public void A_press_let_go_where_it_began_is_a_click()
        {
            Assert.IsTrue(Clicks(Opened(LargeMap)));
            Assert.IsTrue(Clicks(Opened(SmallMap)));
        }

        [Test]
        public void A_press_that_moves_less_than_the_threshold_is_a_click_and_leaves_the_map()
        {
            CameraView view = Opened(LargeMap);
            MapPoint center = view.Shown.Center;

            Assert.IsTrue(Clicks(view, (0.006, 0.006)));
            AssertPoint(center, view.Shown.Center);
        }

        [TestCase(0.011, 0)]
        [TestCase(0, -0.011)]
        [TestCase(0.3, 0.2)]
        public void A_press_that_pans_the_map_is_no_click(double right, double up)
        {
            CameraView view = Opened(LargeMap);
            MapPoint under = view.ToMap(At);

            Assert.IsFalse(Clicks(view, (right, up)));
            AssertPoint(under, view.ToMap(At + new MapPoint(right / Wide, up)));
        }

        [Test]
        public void Dragging_the_map_back_to_where_it_was_does_not_make_a_click()
        {
            Assert.IsFalse(Clicks(Opened(LargeMap), (0.03, 0), (0, 0)));
        }

        [TestCase(0.012, 0)]
        [TestCase(-0.03, 0.02)]
        [TestCase(0, 0.049)]
        public void Where_the_map_has_no_room_to_move_a_press_that_strays_is_still_a_click(double right, double up)
        {
            CameraView view = Opened(SmallMap);
            MapPoint center = view.Shown.Center;

            Assert.IsTrue(Clicks(view, (right / 2, up / 2), (right, up)));
            AssertPoint(center, view.Shown.Center);
        }

        [Test]
        public void At_the_border_of_the_map_a_press_that_strays_outward_is_still_a_click()
        {
            CameraView view = Opened(LargeMap);
            view.BeginDrag(At);
            view.DragTo(new MapPoint(40, 0.5)); // as far left as the map goes
            view.EndDrag();

            Assert.IsTrue(Clicks(view, (0.03, 0)));
            Assert.IsFalse(Clicks(view, (-0.03, 0)));
        }

        [Test]
        public void A_long_drag_is_no_click_even_where_the_map_cannot_move()
        {
            Assert.IsFalse(Clicks(Opened(SmallMap), (0.06, 0)));
            Assert.IsFalse(Clicks(Opened(SmallMap), (0.4, 0.1), (0, 0)), "and back again");
        }

        [Test]
        public void A_press_taken_away_is_no_click_and_neither_is_a_release_without_a_press()
        {
            CameraView view = Opened(LargeMap);
            var press = new MapPress();

            Assert.IsFalse(press.Release(view));

            press.Begin(At);
            press.Cancel(view);
            Assert.IsFalse(press.Release(view));
        }

        [Test]
        public void After_a_drag_the_next_press_is_a_click_again()
        {
            CameraView view = Opened(LargeMap);
            var press = new MapPress();
            press.Begin(At);
            press.MoveTo(view, new MapPoint(0.8, 0.5), Threshold, Reach);
            Assert.IsFalse(press.Release(view));

            press.Begin(At);
            Assert.IsTrue(press.Release(view));
        }

        static void AssertPoint(MapPoint expected, MapPoint actual)
        {
            Assert.AreEqual(expected.X, actual.X, 1e-6, "x");
            Assert.AreEqual(expected.Y, actual.Y, 1e-6, "y");
        }
    }
}
