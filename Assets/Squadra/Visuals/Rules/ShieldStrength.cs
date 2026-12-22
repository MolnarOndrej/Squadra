using System;

namespace Squadra.Visuals
{
    /// <summary>
    /// How hard something strikes an energy shield, on one scale for everything that may strike one, and how its
    /// impact grows with it: a weak one flicks a small spot for a moment and is all but silent, a strong one flashes
    /// wide, runs over the whole shield and leaves it humming. An ordinary laser bolt is 1. What lies between the named ones, such as a larger rock, takes a
    /// number between theirs.
    /// </summary>
    public static class ShieldStrength
    {
        /// <summary>A grain of dust.</summary>
        public const float Dust = 0.04f;

        /// <summary>A small rock.</summary>
        public const float Rock = 0.25f;

        /// <summary>An ordinary laser bolt.</summary>
        public const float Bolt = 1f;

        /// <summary>A wide ray.</summary>
        public const float Ray = 2.5f;

        // Weaker than this an impact would be too small to see, and from the strongest its energy already covers the
        // whole shield, so nothing would tell where it struck if it grew on.
        const float Weakest = 0.02f;
        const float Strongest = 3f;

        /// <summary>
        /// How large an impact this strong is beside a bolt's: its flash, its dent and how far its energy spreads.
        /// The area it covers grows with its strength, not its width.
        /// </summary>
        public static float Size(float strength)
        {
            return MathF.Sqrt(Shown(strength));
        }

        /// <summary>
        /// How long an impact this strong shows beside a bolt's. It grows far less than the size, so the weakest is
        /// still seen and the strongest is gone before the next.
        /// </summary>
        public static float Lasting(float strength)
        {
            return MathF.Pow(Shown(strength), 0.2f);
        }

        /// <summary>How bright an impact this strong is beside a bolt's.</summary>
        public static float Brightness(float strength)
        {
            return MathF.Pow(Shown(strength), 0.25f);
        }

        /// <summary>
        /// How loud an impact this strong is beside a bolt's. It falls off faster than the size, so small things,
        /// which may strike often, stay quiet.
        /// </summary>
        public static float Loudness(float strength)
        {
            return MathF.Pow(Shown(strength), 0.7f);
        }

        /// <summary>
        /// How long the shield hums after an impact this strong beside a bolt's. It grows far more than the time the
        /// impact shows: something small leaves next to none.
        /// </summary>
        public static float Humming(float strength)
        {
            return MathF.Sqrt(Shown(strength));
        }

        static float Shown(float strength)
        {
            return Math.Clamp(strength, Weakest, Strongest);
        }
    }
}
