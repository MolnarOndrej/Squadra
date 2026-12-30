using System;
using System.Collections.Generic;
using System.Numerics;

namespace Squadra.Warp
{
    /// <summary>
    /// When each Dart of a squadron jumps. The jump runs through the formation as a wave, from the foremost Dart back and
    /// outward, so that it reads as one thing the whole squadron does. A large fleet's wave runs faster: however many they
    /// are, the last goes soon after the first.
    /// </summary>
    public sealed class WarpWave
    {
        // Darts that fly abreast are never level to a hair. Of those this close to the foremost, the one in the middle leads.
        const float Abreast = 0.05f;

        readonly double[] delays;

        /// <param name="places">Where each Dart flies in the formation: to the right (x) and ahead (y).</param>
        /// <param name="secondsPerUnit">How long the wave takes over one unit of the formation.</param>
        /// <param name="longest">The most seconds from the first jump to the last.</param>
        /// <param name="uneven">
        /// The most seconds by which a Dart that follows is late, each by its own, so that a large fleet does not fire like a
        /// machine.
        /// </param>
        public WarpWave(IReadOnlyList<Vector2> places, double secondsPerUnit, double longest, double uneven = 0.0)
        {
            if (places == null) throw new ArgumentNullException(nameof(places));
            if (places.Count == 0) throw new ArgumentException("A squadron has a Dart at least.", nameof(places));
            if (!(secondsPerUnit >= 0.0) || double.IsInfinity(secondsPerUnit)) throw new ArgumentOutOfRangeException(nameof(secondsPerUnit));
            if (!(longest >= 0.0) || double.IsInfinity(longest)) throw new ArgumentOutOfRangeException(nameof(longest));
            if (!(uneven >= 0.0) || double.IsInfinity(uneven)) throw new ArgumentOutOfRangeException(nameof(uneven));

            Leader = LeaderOf(places);
            delays = new double[places.Count];
            double furthest = 0.0;
            for (int i = 0; i < delays.Length; i++)
            {
                delays[i] = Vector2.Distance(places[i], places[Leader]);
                furthest = Math.Max(furthest, delays[i]);
            }

            uneven = Math.Min(uneven, longest);
            double most = longest - uneven;
            double pace = furthest * secondsPerUnit > most ? most / furthest : secondsPerUnit;
            for (int i = 0; i < delays.Length; i++)
            {
                delays[i] = i == Leader ? 0.0 : delays[i] * pace + uneven * Share(i);
                Seconds = Math.Max(Seconds, delays[i]);
            }
        }

        public int Count => delays.Length;

        /// <summary>The foremost Dart, which jumps first.</summary>
        public int Leader { get; }

        /// <summary>From the first jump to the last.</summary>
        public double Seconds { get; }

        /// <summary>How long after the leader a Dart jumps.</summary>
        public double DelayOf(int dart) => delays[dart];

        static int LeaderOf(IReadOnlyList<Vector2> places)
        {
            float foremost = float.NegativeInfinity;
            float middle = 0f;
            for (int i = 0; i < places.Count; i++)
            {
                foremost = Math.Max(foremost, places[i].Y);
                middle += places[i].X / places.Count;
            }

            int leader = -1;
            for (int i = 0; i < places.Count; i++)
            {
                if (places[i].Y < foremost - Abreast) continue;
                if (leader < 0 || Math.Abs(places[i].X - middle) < Math.Abs(places[leader].X - middle)) leader = i;
            }

            return leader;
        }

        // From 0 to 1 and different for each, the same every time: the golden ratio spreads them evenly.
        static double Share(int dart) => (dart * 0.6180339887) % 1.0;
    }
}
