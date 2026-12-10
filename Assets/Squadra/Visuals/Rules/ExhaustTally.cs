using System;

namespace Squadra.Visuals
{
    /// <summary>
    /// How many particles an exhaust gives off step by step at a rate that changes as it fires: whole particles
    /// only, the fraction carried over to the next step, so the same rate over the same time gives the same count
    /// whatever the steps are. A step that would give more than can be shown gives the most and forgets the rest,
    /// so a long frame never leaves a burst owed to the next one.
    /// </summary>
    public sealed class ExhaustTally
    {
        double owed;

        /// <summary>The part of a particle owed and not given yet, from 0 up to 1.</summary>
        public double Owed => owed;

        /// <summary>
        /// The whole particles to give off over <paramref name="seconds"/> at <paramref name="perSecond"/>, at most
        /// <paramref name="most"/>. No time, no rate or a negative one gives none and owes nothing more.
        /// </summary>
        public int Take(double perSecond, double seconds, int most)
        {
            if (most < 0) throw new ArgumentOutOfRangeException(nameof(most), most, "The most particles to give off is zero or more.");
            if (!(perSecond > 0) || !(seconds > 0)) return 0;

            owed += perSecond * seconds;
            if (double.IsInfinity(owed) || owed >= most + 1.0)
            {
                owed = 0;
                return most;
            }

            int whole = (int)Math.Floor(owed);
            owed -= whole;
            return whole;
        }

        /// <summary>Forgets what is owed, as an exhaust that stops firing does.</summary>
        public void Clear()
        {
            owed = 0;
        }
    }
}
