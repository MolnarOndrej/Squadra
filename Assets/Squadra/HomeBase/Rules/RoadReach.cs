using System;
using System.Collections.Generic;
using System.Numerics;

namespace Squadra.HomeBase
{
    /// <summary>
    /// How far the ends of the base's roads are from its heart, for a light that spreads along them: along the roads where
    /// there are any, and across a platform or a ring from one road's end to the next one's.
    /// </summary>
    public sealed class RoadReach
    {
        // Between two ends that no road joins the light goes this much slower, so it keeps to the roads.
        const float Across = 1.4f;

        readonly float[] reach;

        /// <param name="ends">Both ends of every road, one road after the other.</param>
        public RoadReach(Vector2 heart, IReadOnlyList<Vector2> ends)
        {
            if (ends == null) throw new ArgumentNullException(nameof(ends));
            if (ends.Count % 2 != 0) throw new ArgumentException("A road has two ends.", nameof(ends));

            reach = new float[ends.Count];
            var known = new bool[ends.Count];
            for (int i = 0; i < reach.Length; i++) reach[i] = Vector2.Distance(heart, ends[i]) * Across;
            for (int done = 0; done < reach.Length; done++)
            {
                int nearest = -1;
                for (int i = 0; i < reach.Length; i++)
                    if (!known[i] && (nearest < 0 || reach[i] < reach[nearest])) nearest = i;

                known[nearest] = true;
                for (int i = 0; i < reach.Length; i++)
                {
                    if (known[i]) continue;

                    float way = Vector2.Distance(ends[nearest], ends[i]) * ((nearest ^ 1) == i ? 1f : Across);
                    reach[i] = Math.Min(reach[i], reach[nearest] + way);
                }
            }
        }

        /// <param name="road">The road's number, in the order they were given.</param>
        /// <param name="end">0 for its first end, 1 for its second.</param>
        public float Of(int road, int end) => reach[2 * road + end];
    }
}
