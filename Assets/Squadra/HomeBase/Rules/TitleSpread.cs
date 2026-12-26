using System;
using System.Collections.Generic;

namespace Squadra.HomeBase
{
    /// <summary>
    /// Keeps the titles over the places off one another, however many places the base has: a title that would cover another
    /// one, or the card, stands on a longer stem, just over what is in its way.
    /// </summary>
    public static class TitleSpread
    {
        /// <summary>Finds how much longer the stem of each title has to be; 0 for one that is in nobody's way.</summary>
        /// <param name="titles">Where each title lies on the shortest stem. An earlier one keeps its place before a later one, so
        /// the nearest to the camera come first: a longer stem is hidden behind them, not in front.</param>
        /// <param name="card">Kept free by all of them.</param>
        /// <param name="gap">Left between two that lie one over the other. Beside each other they may touch.</param>
        /// <param name="lifts">Receives the lengths, in the titles' order.</param>
        public static void Lift(IReadOnlyList<TitleBox> titles, TitleBox card, float gap, float[] lifts)
        {
            for (int i = 0; i < titles.Count; i++)
            {
                float lift = 0f;
                float before;
                // Over one it may come to lie on the next. It only ever rises, so each is passed once at most.
                do
                {
                    before = lift;
                    lift = Over(titles[i], lift, card, 0f, gap);
                    for (int j = 0; j < i; j++) lift = Over(titles[i], lift, titles[j], lifts[j], gap);
                }
                while (lift > before);

                lifts[i] = lift;
            }
        }

        // The lift with which a title is clear of one other thing: the one it has, or up over it.
        static float Over(TitleBox title, float lift, TitleBox other, float otherLift, float gap)
        {
            float top = other.Top - otherLift;
            float bottom = other.Bottom - otherLift;
            bool clear = title.Right <= other.Left || title.Left >= other.Right
                || title.Bottom - lift + gap <= top || title.Top - lift - gap >= bottom;
            return clear ? lift : MathF.Max(lift, title.Bottom + gap - top);
        }
    }
}
