using System;

namespace Squadra.Visuals
{
    /// <summary>
    /// How many hulls show one side of a battle. Many Darts are drawn as fewer hulls, and not in proportion, so a side
    /// that is wiped out would lose most of its hulls in the last moments. In a battle the hulls of a side go from the
    /// number at its start to the number it ends with in proportion to its losses instead. What the other side loses
    /// makes no difference.
    /// </summary>
    public readonly struct BattleHulls
    {
        readonly int start;
        readonly int left;
        readonly int hulls;
        readonly int hullsLeft;

        /// <param name="darts">How many Darts the side has as the battle begins, or as another fleet joins it.</param>
        /// <param name="left">How many it is going to have left.</param>
        /// <param name="hulls">How many hulls show them, and below, how many are to show those who are left.</param>
        public BattleHulls(int darts, int left, int hulls, int hullsLeft)
        {
            start = darts;
            this.left = left;
            this.hulls = hulls;
            // Nobody appears out of nothing in a battle.
            this.hullsLeft = Math.Min(hulls, hullsLeft);
        }

        /// <summary>How many hulls show so many Darts.</summary>
        public int Of(int darts)
        {
            if (darts <= left) return hullsLeft;
            if (darts >= start) return hulls;
            // Rounded up, so that the last hull goes with the last Dart.
            long lost = start - left;
            return hullsLeft + (int)(((long)(hulls - hullsLeft) * (darts - left) + lost - 1) / lost);
        }

        /// <summary>
        /// How many Darts more a side that has so many has to lose until it shows so many hulls fewer. Zero if it never
        /// does in this battle.
        /// </summary>
        public int LossesUntil(int darts, int hullsFewer)
        {
            int shown = Of(darts) - hullsFewer;
            if (shown < hullsLeft || hulls <= hullsLeft) return 0;
            int with = left + (int)((long)(shown - hullsLeft) * (start - left) / (hulls - hullsLeft));
            return Math.Max(1, darts - with);
        }
    }
}
