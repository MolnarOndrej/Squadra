using System;

namespace Squadra.HomeBase
{
    /// <summary>
    /// How hot a weld still is along its seam: white where the torch has just been, and cold again a while after it went
    /// on. The seam is kept as a few points, evenly apart from its beginning to its end.
    /// </summary>
    public sealed class SeamHeat
    {
        /// <summary>How long a point takes to cool from white to cold.</summary>
        public const float CoolSeconds = 2f;

        readonly float[] heat;

        public SeamHeat(int points)
        {
            if (points < 2) throw new ArgumentOutOfRangeException(nameof(points));

            heat = new float[points];
        }

        /// <summary>From 0, cold, to 1.</summary>
        public float this[int point] => heat[point];

        /// <summary>Whether any of it still glows.</summary>
        public bool Glows { get; private set; }

        /// <summary>A new seam, cold all along.</summary>
        public void Begin()
        {
            Array.Clear(heat, 0, heat.Length);
            Glows = false;
        }

        /// <param name="seconds">Since the last call.</param>
        /// <param name="arc">How brightly the torch burns, from 0 to 1.</param>
        /// <param name="along">Where it is, from 0 at the seam's beginning to 1 at its end.</param>
        public void Advance(float seconds, float arc, float along)
        {
            Glows = false;
            float torch = along * (heat.Length - 1);
            for (int i = 0; i < heat.Length; i++)
            {
                float cooled = Math.Max(heat[i] - Math.Max(seconds, 0f) / CoolSeconds, 0f);
                // Between two points it heats both of them fully, so the glow under it is even all along.
                float heated = arc * Math.Min(Math.Max(1.5f - Math.Abs(torch - i), 0f), 1f);
                heat[i] = Math.Max(cooled, heated);
                Glows |= heat[i] > 0f;
            }
        }
    }
}
