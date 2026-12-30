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
        readonly double[] delays;

        /// <param name="places">Where each Dart flies in the formation: to the right (x) and ahead (y).</param>
        /// <param name="secondsPerUnit">How long the wave takes over one unit of the formation.</param>
        /// <param name="longest">The most seconds from the first jump to the last.</param>
        public WarpWave(IReadOnlyList<Vector2> places, double secondsPerUnit, double longest)
        {
            if (places == null) throw new ArgumentNullException(nameof(places));
            if (places.Count == 0) throw new ArgumentException("A squadron has a Dart at least.", nameof(places));
            if (!(secondsPerUnit >= 0.0) || double.IsInfinity(secondsPerUnit)) throw new ArgumentOutOfRangeException(nameof(secondsPerUnit));
            if (!(longest >= 0.0) || double.IsInfinity(longest)) throw new ArgumentOutOfRangeException(nameof(longest));

            Leader = 0;
            for (int i = 1; i < places.Count; i++)
                if (places[i].Y > places[Leader].Y) Leader = i;

            delays = new double[places.Count];
            double furthest = 0.0;
            for (int i = 0; i < delays.Length; i++)
            {
                delays[i] = Vector2.Distance(places[i], places[Leader]);
                furthest = Math.Max(furthest, delays[i]);
            }

            double pace = furthest * secondsPerUnit > longest ? longest / furthest : secondsPerUnit;
            for (int i = 0; i < delays.Length; i++) delays[i] *= pace;
            Seconds = furthest * pace;
        }

        public int Count => delays.Length;

        /// <summary>The foremost Dart, which jumps first.</summary>
        public int Leader { get; }

        /// <summary>From the first jump to the last.</summary>
        public double Seconds { get; }

        /// <summary>How long after the leader a Dart jumps.</summary>
        public double DelayOf(int dart) => delays[dart];
    }
}
