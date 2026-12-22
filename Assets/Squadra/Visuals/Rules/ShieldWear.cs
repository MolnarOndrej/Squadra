using System;

namespace Squadra.Visuals
{
    /// <summary>
    /// How an energy shield shows that it is running out, from its energy, 1 for a whole one and 0 for none. A shield
    /// with energy to spare is unseen until something strikes it; one that is nearly spent can no longer hold steady,
    /// and flares up by itself every so often, more often the less is left.
    /// </summary>
    public static class ShieldWear
    {
        /// <summary>The energy from which on a shield no longer holds steady.</summary>
        public const float Unsteady = 0.35f;

        // Seconds from one flare to the next as the shield turns unsteady, and with next to nothing left.
        const double Rare = 2.2;
        const double Often = 0.8;

        // Seconds one flare lasts, and how often it stutters in a second.
        const double Flare = 0.42;
        const double Stutter = 26;

        /// <summary>
        /// True for the hit that turned the shield unsteady: with <paramref name="before"/> it held steady, and with
        /// what is left after it, <paramref name="after"/>, it no longer does. Not for a hit that broke it.
        /// </summary>
        public static bool TurnedUnsteady(float before, float after)
        {
            return before >= Unsteady && after < Unsteady && after > 0f;
        }

        /// <summary>
        /// How brightly a shield left with <paramref name="energy"/> flares by itself at the moment
        /// <paramref name="now"/>, from 0 for unseen to 1. The same moment always gives the same, so a paused shield
        /// stands still.
        /// </summary>
        public static float Sputter(float energy, double now)
        {
            if (!(energy > 0f) || energy >= Unsteady) return 0f;

            double spent = 1.0 - energy / Unsteady;
            double every = Rare + (Often - Rare) * spent;
            double into = now - Math.Floor(now / every) * every;
            if (into >= Flare) return 0f;

            // It flares up at once and dies away, breaking off and catching again on the way.
            double left = 1.0 - into / Flare;
            double caught = Math.Sin(Math.Floor(now * Stutter) * 12.9898) * 43758.5453;
            caught -= Math.Floor(caught);
            return (float)(left * (0.35 + 0.65 * caught) * (0.55 + 0.45 * spent));
        }
    }
}
