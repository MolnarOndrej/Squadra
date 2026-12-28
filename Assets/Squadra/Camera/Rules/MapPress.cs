using System;

namespace Squadra.Viewpoint
{
    /// <summary>
    /// A press of the left mouse button on the battlefield, which the camera shares with the scene's orders:
    /// one that pans the map is a drag and gives no order; any other is a click when the button is let go.
    /// Where the map has no room to move, as when it is shown whole, a press that strays past the drag
    /// threshold pans nothing. It is still a click then, up to the click reach, since the player aiming at a
    /// world would otherwise see the click ignored for no reason.
    ///
    /// Points are on the screen, from (0, 0) at the bottom left to (1, 1) at the top right; distances are in
    /// screen heights, so that a press feels the same at every resolution.
    /// </summary>
    public sealed class MapPress
    {
        bool pressing;
        bool dragging;
        bool click;
        MapPoint pressedAt;
        MapPoint moved; // how far the press has moved the view, in map units

        /// <summary>The button went down on the battlefield at <paramref name="screen"/>.</summary>
        public void Begin(MapPoint screen)
        {
            pressing = true;
            dragging = false;
            click = true;
            pressedAt = screen;
            moved = default;
        }

        /// <summary>
        /// The cursor is at <paramref name="screen"/> with the button held, or let go this frame. Once it is
        /// <paramref name="dragThreshold"/> away from where it was pressed, <paramref name="view"/> follows it.
        /// Further away than <paramref name="clickReach"/> the press is no click, whether the view moved or not.
        /// </summary>
        public void MoveTo(CameraView view, MapPoint screen, double dragThreshold, double clickReach)
        {
            if (!pressing) return;

            MapPoint strayed = screen - pressedAt;
            double distance = Length(strayed.X * view.Shown.Width / view.Shown.Height, strayed.Y);
            if (distance > clickReach) click = false;

            if (!dragging && distance >= dragThreshold)
            {
                dragging = true;
                view.BeginDrag(pressedAt); // the map catches up with the cursor from where it was pressed
            }

            if (!dragging) return;

            MapPoint before = view.Shown.Center;
            view.DragTo(screen);
            moved += view.Shown.Center - before;

            // Half the threshold: a map that follows the cursor has moved by all of it, give or take rounding,
            // and one with next to no room left by so little that nobody sees it.
            if (Length(moved.X, moved.Y) >= dragThreshold / 2 * view.Shown.Height) click = false;
        }

        /// <summary>The button is up. Returns whether the press was a click for the scene's orders.</summary>
        public bool Release(CameraView view)
        {
            bool clicked = pressing && click;
            Cancel(view);
            return clicked;
        }

        /// <summary>Ends the press without a click, as when the pause menu takes the mouse.</summary>
        public void Cancel(CameraView view)
        {
            pressing = false;
            dragging = false;
            view.EndDrag();
        }

        static double Length(double x, double y) => Math.Sqrt(x * x + y * y);
    }
}
