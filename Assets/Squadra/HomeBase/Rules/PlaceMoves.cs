using System;
using System.Collections.Generic;
using System.Numerics;

namespace Squadra.HomeBase
{
    /// <summary>
    /// Where an arrow key moves the highlight: to the nearest place that way, as the places stand on the screen. UI
    /// Toolkit's own choice only sees what lies straight across from a control, which leaves places scattered over a
    /// picture out of reach.
    /// </summary>
    public static class PlaceMoves
    {
        // How far aside of the way a place may lie, for each unit along it. Past that the key would seem to go astray.
        const float WidestAside = 2f;

        /// <summary>
        /// The place a move goes to, or <paramref name="from"/> when none lies that way.
        /// </summary>
        /// <param name="points">Where each place stands, in any units.</param>
        /// <param name="way">The way of the move, one unit long, in the points' own axes.</param>
        public static int Next(IReadOnlyList<Vector2> points, int from, Vector2 way)
        {
            int best = from;
            float least = float.MaxValue;
            for (int i = 0; i < points.Count; i++)
            {
                if (i == from) continue;

                Vector2 there = points[i] - points[from];
                float along = Vector2.Dot(there, way);
                float distance = there.Length();
                if (along <= 0f || distance * distance > along * along * (1f + WidestAside * WidestAside)) continue;

                // The nearer the better, and the straighter still more. How much more is tuned to the wide view: Command, far
                // up over the Shield Lab, is above it to the eye, not the nearer Repair Dock halfway to the side, and the
                // camera's sway with the pointer doesn't change where Command's own keys lead.
                float aside = distance / along;
                float cost = distance * aside * aside * MathF.Sqrt(aside);
                if (cost >= least) continue;

                least = cost;
                best = i;
            }

            return best;
        }
    }
}
