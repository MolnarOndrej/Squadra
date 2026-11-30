using System;

namespace Squadra.Viewpoint
{
    /// <summary>
    /// How an area of the map is fitted to the window: the view shown is as large as it must be for the
    /// whole area to be in it, clear of the edges a scene's UI covers, at whatever aspect ratio the window
    /// has. Every scene that shows the battlefield or the menu scenery is fitted by this one rule.
    /// </summary>
    public static class ViewFit
    {
        // A window can be squeezed to almost nothing while it is resized; the view stays usable.
        const double SmallestAspect = 0.1;

        /// <summary>
        /// The view that shows all of <paramref name="area"/> in a window <paramref name="aspect"/> times
        /// as wide as it is high: the area's height fills the view, or its width does when the window is
        /// narrower than the area.
        /// </summary>
        public static MapArea Fit(MapArea area, double aspect)
        {
            aspect = Math.Max(SmallestAspect, aspect);
            double height = Math.Max(area.Height, area.Width / aspect);
            return MapArea.Around(area.Center, height * aspect, height);
        }

        /// <summary>
        /// The view that shows all of <paramref name="area"/> in the part of the window that
        /// <paramref name="covered"/> leaves free, and never less than <paramref name="minimumWidth"/> by
        /// <paramref name="minimumHeight"/>: the area the battlefield was designed for, so that a small map
        /// is shown at that scale rather than blown up.
        /// </summary>
        public static MapArea Fit(MapArea area, CoveredEdges covered, double aspect, double minimumWidth, double minimumHeight)
        {
            // Room above and below for the UI there, in proportion to the height it leaves free.
            double height = area.Height / (1 - covered.Top - covered.Bottom);
            double centerY = area.YMin - height * covered.Bottom + height / 2;

            // The minimum counts the screen's whole height, bands included, but only the width beside a
            // side panel: the Sandbox shows a small map at a mission's scale beside its panel.
            double width = Math.Max(area.Width, minimumWidth);
            height = Math.Max(height, minimumHeight);
            double xMin = area.Center.X - width / 2;

            // Room at the sides for the UI there.
            double paddedWidth = width / (1 - covered.Left - covered.Right);
            xMin -= paddedWidth * covered.Left;
            return Fit(new MapArea(xMin, centerY - height / 2, paddedWidth, height), aspect);
        }
    }
}
