using System;

namespace Squadra.Visuals
{
    /// <summary>
    /// How many hulls show each side of a battle. Many Darts are drawn as fewer hulls, and not in proportion, so a side
    /// that is wiped out would lose most of its hulls in the last moments. In a battle the hulls of a side go from the
    /// number at its start to the number it ends with in proportion to its losses instead.
    /// </summary>
    public readonly struct BattleHulls
    {
        readonly Side stationed;
        readonly Side arriving;

        readonly struct Side
        {
            public readonly int Darts;
            readonly int left;
            readonly int hulls;
            readonly int hullsLeft;

            public Side(int darts, int left, int hulls, int hullsLeft)
            {
                Darts = darts;
                this.left = left;
                this.hulls = hulls;
                // Nobody appears out of nothing in a battle.
                this.hullsLeft = Math.Min(hulls, hullsLeft);
            }

            public int Of(int darts)
            {
                if (darts <= left) return hullsLeft;
                if (darts >= Darts) return hulls;
                // Rounded up, so that the last hull goes with the last Dart.
                long lost = Darts - left;
                return hullsLeft + (int)(((long)(hulls - hullsLeft) * (darts - left) + lost - 1) / lost);
            }
        }

        /// <param name="stationedDarts">How many Darts a side has as the battle begins, or as another fleet joins it.</param>
        /// <param name="stationedHulls">How many hulls show them then.</param>
        /// <param name="survivors">How many hulls are to show whoever will be left of the larger side.</param>
        public BattleHulls(int stationedDarts, int stationedHulls, int arrivingDarts, int arrivingHulls, int survivors)
        {
            // They fall in pairs until one side has none left.
            int pairs = Math.Min(stationedDarts, arrivingDarts);
            stationed = new Side(stationedDarts, stationedDarts - pairs, stationedHulls, stationedDarts > pairs ? survivors : 0);
            arriving = new Side(arrivingDarts, arrivingDarts - pairs, arrivingHulls, arrivingDarts > pairs ? survivors : 0);
        }

        /// <summary>
        /// Whether the sides have come to these numbers by losing Darts in pairs. Once anybody has joined or left
        /// otherwise, the reckoning has to begin anew.
        /// </summary>
        public bool Holds(int stationedDarts, int arrivingDarts)
        {
            int lost = stationed.Darts - stationedDarts;
            return stationed.Darts > 0 && lost >= 0 && lost == arriving.Darts - arrivingDarts;
        }

        public int Stationed(int darts) => stationed.Of(darts);

        public int Arriving(int darts) => arriving.Of(darts);
    }
}
