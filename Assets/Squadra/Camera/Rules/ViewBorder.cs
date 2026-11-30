using System;

namespace Squadra.Viewpoint
{
    /// <summary>
    /// How far the view may move: until the outermost worlds, with their orbits and names, are a border's
    /// distance in from the uncovered part of the screen, and no further. Since the limit is taken on the
    /// uncovered part, a world at the edge of the map can always be brought out from under the HUD or a
    /// side panel.
    ///
    /// Along an axis where the uncovered part can hold every world, the view does not move at all: the
    /// worlds are held in place, in the middle of the uncovered part, or as far toward where the whole-map
    /// view shows them as this view is toward the whole-map view's size, so zooming out glides into the
    /// whole-map view. Toward that point the border shrinks with the room left, so panning fades out
    /// instead of stopping at a given zoom, and nothing jumps.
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
                worlds.XMin, worlds.XMax, border, wholeMap.Center.X, wholeMap.Width);
            double y = ClampAxis(center.Y, height, covered.Bottom, covered.Top,
                worlds.YMin, worlds.YMax, border, wholeMap.Center.Y, wholeMap.Height);
            return new MapPoint(x, y);
        }

        // Along one axis: the view's centre and size, the shares its UI covers at the low and the high end,
        // the worlds and their border, and the whole-map view's centre and size. Works on the centre of the
        // uncovered part, then turns it back into the view's centre.
        static double ClampAxis(double center, double size, double coveredLow, double coveredHigh,
            double worldsMin, double worldsMax, double border, double wholeCenter, double wholeSize)
        {
            double share = 1 - coveredLow - coveredHigh;
            double shift = (coveredLow - coveredHigh) / 2; // from the view's centre to the uncovered part's, per unit of size
            double uncovered = size * share;
            double worldsSize = worldsMax - worldsMin;
            double middle = (worldsMin + worldsMax) / 2;

            // The border shrinks to nothing as the uncovered part grows to hold every world.
            double room = Math.Max(0, Math.Min(border, (worldsSize - uncovered) / 2));
            double min = worldsMin - room;
            double max = worldsMax + room;

            double lowest, highest;
            if (uncovered <= max - min)
            {
                lowest = min + uncovered / 2;
                highest = max - uncovered / 2;
            }
            else
            {
                double wholeUncovered = wholeSize * share;
                double wholeMiddle = wholeCenter + wholeSize * shift;
                double toward = wholeUncovered > worldsSize
                    ? Math.Min(1, (uncovered - worldsSize) / (wholeUncovered - worldsSize))
                    : 1;
                lowest = highest = middle + (wholeMiddle - middle) * toward;
            }

            double offset = size * shift;
            return Math.Max(lowest - offset, Math.Min(highest - offset, center));
        }
    }
}
