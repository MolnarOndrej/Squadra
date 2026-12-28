using System;
using System.Collections.Generic;

namespace Squadra.HomeBase
{
    /// <summary>
    /// When which squadron passes the base: a planned list of passes, each with its own time until the next one, that starts
    /// over after the last. So they come unevenly, as if they had somewhere to be, and never two at once.
    /// </summary>
    public sealed class PatrolTimes
    {
        readonly PatrolPass[] passes;
        readonly double[] starts;
        readonly double length;

        /// <param name="passes">In the order in which they come; the same one may come more than once.</param>
        /// <param name="gaps">The seconds from the start of each to the start of the next one.</param>
        public PatrolTimes(IReadOnlyList<PatrolPass> passes, IReadOnlyList<float> gaps)
        {
            if (passes == null) throw new ArgumentNullException(nameof(passes));
            if (gaps == null) throw new ArgumentNullException(nameof(gaps));
            if (gaps.Count != passes.Count) throw new ArgumentException("Every pass needs its time until the next one.", nameof(gaps));

            this.passes = new PatrolPass[passes.Count];
            starts = new double[passes.Count];
            for (int i = 0; i < passes.Count; i++)
            {
                this.passes[i] = passes[i] ?? throw new ArgumentException("A pass is missing.", nameof(passes));
                if (!(gaps[i] >= passes[i].Seconds)) throw new ArgumentException("The next squadron comes before this one is gone.", nameof(gaps));

                starts[i] = length;
                length += gaps[i];
            }
        }

        /// <summary>After this many seconds the list starts over.</summary>
        public double Length => length;

        /// <summary>The squadron passing at a time, or null, and how long ago it came.</summary>
        public PatrolPass At(double time, out double seconds)
        {
            seconds = 0.0;
            if (passes.Length == 0) return null;

            double at = time % length;
            if (at < 0.0) at += length;
            int i = passes.Length - 1;
            while (starts[i] > at) i--;
            seconds = at - starts[i];
            return seconds < passes[i].Seconds ? passes[i] : null;
        }
    }
}
