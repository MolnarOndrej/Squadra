using System;

namespace Squadra.Viewpoint
{
    /// <summary>
    /// How an area of the map is fitted to the window: the view shown is as large as it must be for the
    /// whole area to be in it, at whatever aspect ratio the window has, and centred on the area. Every
    /// scene that shows the battlefield or the menu scenery is fitted by this one rule.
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
    }
}
