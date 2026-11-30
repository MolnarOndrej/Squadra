using System;

namespace Squadra.Viewpoint
{
    /// <summary>
    /// How far the view may move: until the outermost worlds, with their orbits and names, are a border's
    /// distance in from the uncovered part of the screen, and no further. Since the limit is taken on the
    /// uncovered part, a world at the edge of the map can always be brought out from under the HUD or a
    /// side panel.
    ///
    /// Along an axis where the uncovered part is larger than the worlds and their border, the worlds stay
    /// in its middle, or as far toward where the whole-map view shows them as this view is toward the
    /// whole-map view's size. So the whole-map view is never pushed off what the scene fits, and nothing
    /// jumps while zooming between the two.
    /// </summary>
    public static class ViewBorder
    {
        /// <summary>
        /// The centre nearest to <paramref name="center"/> that a view <paramref name="height"/> high may
        /// have in a window <paramref name="aspect"/> times as wide as it is high.
        /// </summary>
        /// <param name="worlds">The area the worlds take, with what is drawn around them.</param>
        /// <param name="wholeMap">The whole-map view in this window.</param>
        public static MapPoint Clamp(MapPoint center, double height, double aspect, CoveredEdges covered,
            MapArea worlds, double border, MapArea wholeMap)
        {
            double x = ClampAxis(center.X, height * aspect, covered.Left, covered.Right,
                worlds.XMin - border, worlds.XMax + border, wholeMap.Center.X, wholeMap.Width);
            double y = ClampAxis(center.Y, height, covered.Bottom, covered.Top,
                worlds.YMin - border, worlds.YMax + border, wholeMap.Center.Y, wholeMap.Height);
            return new MapPoint(x, y);
        }

        // Along one axis: the view's centre and size, the shares its UI covers at the low and the high end,
        // the worlds with their border, and the whole-map view's centre and size. Works on the centre of the
        // uncovered part, then turns it back into the view's centre.
        static double ClampAxis(double center, double size, double coveredLow, double coveredHigh,
            double min, double max, double wholeCenter, double wholeSize)
        {
            double share = 1 - coveredLow - coveredHigh;
            double shift = (coveredLow - coveredHigh) / 2; // from the view's centre to the uncovered part's, per unit of size
            double uncovered = size * share;
            double room = max - min;
            double middle = (min + max) / 2;

            double lowest, highest;
            if (uncovered <= room)
            {
                lowest = min + uncovered / 2;
                highest = max - uncovered / 2;
            }
            else
            {
                double wholeUncovered = wholeSize * share;
                double wholeMiddle = wholeCenter + wholeSize * shift;
                double toward = wholeUncovered > room ? Math.Min(1, (uncovered - room) / (wholeUncovered - room)) : 1;
                double allowed = middle + (wholeMiddle - middle) * toward;
                lowest = Math.Min(middle, allowed);
                highest = Math.Max(middle, allowed);
            }

            double offset = size * shift;
            return Math.Max(lowest - offset, Math.Min(highest - offset, center));
        }
    }
}
