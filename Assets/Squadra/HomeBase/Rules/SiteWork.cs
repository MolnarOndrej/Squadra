using System;

namespace Squadra.HomeBase
{
    /// <summary>
    /// How far a building site has got: which of its points have their plate welded on, and which one a drone is busy with.
    /// From where a drone starts, the plates go on in the order of the points, so the building grows on in patches.
    /// </summary>
    public sealed class SiteWork
    {
        readonly bool[] placed;
        readonly bool[] taken;

        public SiteWork(int points)
        {
            if (points < 1) throw new ArgumentOutOfRangeException(nameof(points));

            placed = new bool[points];
            taken = new bool[points];
        }

        public int Points => placed.Length;

        /// <summary>How many plates are on.</summary>
        public int Placed { get; private set; }

        public bool IsPlaced(int point) => placed[point];

        /// <summary>Sends every drone away from its point: the plates that are on stay, those on their way start over.</summary>
        public void Resume()
        {
            Array.Clear(taken, 0, taken.Length);
        }

        /// <summary>Gives a drone the next point without a plate.</summary>
        /// <param name="from">The first point to look at; after the last one it goes on from the start.</param>
        /// <param name="crew">The site's crew, if the drone, its <paramref name="number"/>, has to keep out of the others' way.</param>
        /// <returns>False when every point has its plate, a drone that brings it, or no room beside the others.</returns>
        public bool TryTakeBare(int from, out int point, SiteCrew crew = null, int number = 0)
        {
            for (int i = 0; i < placed.Length; i++)
            {
                point = (from + i) % placed.Length;
                if (placed[point] || taken[point]) continue;
                if (crew != null && !crew.HasRoom(number, point, 0)) continue;

                taken[point] = true;
                return true;
            }

            point = -1;
            return false;
        }

        /// <summary>Gives a drone the next plate after <paramref name="after"/> whose seams it can weld.</summary>
        /// <param name="crew">The site's crew, if the drone, its <paramref name="number"/>, has to keep out of the others' way.</param>
        /// <param name="seam">Which edge it welds.</param>
        /// <returns>False while there is none, a drone at each, or no room beside the others.</returns>
        public bool TryTakePlaced(int after, out int point, SiteCrew crew = null, int number = 0, int seam = 0)
        {
            for (int i = 1; i <= placed.Length; i++)
            {
                point = (Math.Max(after, -1) + i) % placed.Length;
                if (!placed[point] || taken[point] || point == after) continue;
                if (crew != null && !crew.HasRoom(number, point, seam)) continue;

                taken[point] = true;
                return true;
            }

            point = -1;
            return false;
        }

        /// <summary>The plate is on; the drone stays at the point until it leaves.</summary>
        public void Place(int point)
        {
            if (placed[point]) return;

            placed[point] = true;
            Placed++;
        }

        /// <summary>The drone is done at the point.</summary>
        public void Leave(int point)
        {
            taken[point] = false;
        }
    }
}
