using System;

namespace Squadra.Visuals
{
    /// <summary>
    /// How many particles an exhaust gives off step by step at a rate that changes as it fires: whole particles
    /// only, the fraction carried over to the next step, so the same rate over the same time gives the same count
    /// whatever the steps are. A step that would give more than can be shown gives the most and forgets the rest,
    /// so a long frame never leaves a burst owed to the next one.
    ///
    /// The particles come due evenly at the step's rate, and each one given is as old at the step's end as the time
    /// since it was due, so an exhaust shows it as far along as it is: a long frame shows the same particles at the
    /// same ages as many short ones, instead of showing all its births a whole frame old.
    /// </summary>
    public sealed class ExhaustTally
    {
        double owed;
        int given;
        double youngest;
        double spacing;

        /// <summary>The part of a particle owed and not given yet, from 0 up to 1.</summary>
        public double Owed => owed;

        /// <summary>
        /// The whole particles to give off over <paramref name="seconds"/> at <paramref name="perSecond"/>, at most
        /// <paramref name="most"/>. No time, no rate or a negative one gives none and owes nothing more.
        /// </summary>
        public int Take(double perSecond, double seconds, int most)
        {
            if (most < 0) throw new ArgumentOutOfRangeException(nameof(most), most, "The most particles to give off is zero or more.");
            given = 0;
            if (!(perSecond > 0) || !(seconds > 0)) return 0;

            // The last particle due is as old as the fraction owed after it; each earlier one a particle's time more.
            double total = owed + perSecond * seconds;
            if (double.IsInfinity(total))
            {
                owed = 0;
                given = most;
                youngest = 0;
                spacing = 0;
                return most;
            }

            double whole = Math.Floor(total);
            double left = total - whole;
            youngest = left / perSecond;
            spacing = 1.0 / perSecond;
            if (total >= most + 1.0)
            {
                owed = 0;
                given = most;
                return most;
            }

            given = (int)whole;
            owed = left;
            return given;
        }

        /// <summary>
        /// How long before the end of the last step the particle at <paramref name="index"/> of those it gave was due,
        /// in seconds: 0 is the youngest, and the oldest at most the step's length.
        /// </summary>
        public double AgeOf(int index)
        {
            if (index < 0 || index >= given)
                throw new ArgumentOutOfRangeException(nameof(index), index, "The last step gave " + given + " particles.");
            return youngest + index * spacing;
        }

        /// <summary>Forgets what is owed, as an exhaust that stops firing does.</summary>
        public void Clear()
        {
            owed = 0;
            given = 0;
        }
    }
}
