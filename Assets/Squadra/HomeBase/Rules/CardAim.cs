using System;
using System.Numerics;

namespace Squadra.HomeBase
{
    /// <summary>
    /// Tells whether the pointer is on its way to the card about the highlighted place. The way there from most places
    /// leads over others, and if each of them took the highlight, the card would be about another place by the time the
    /// pointer has reached its button. So nothing takes the highlight while the pointer heads for the card. As soon as it
    /// slows down or turns aside, it means what it is on.
    /// </summary>
    public sealed class CardAim
    {
        // Units of the panel a second. Slower than this the player is looking round, not going somewhere.
        const float Slowest = 220f;

        // A pointer that hasn't moved for this many seconds has stopped.
        const double Rests = 0.1;

        // Its way is measured over at least this many seconds: from one frame to the next it is mostly the hand's tremble.
        const double Measured = 0.04;

        // The hand aims at the card, not at its edge.
        const float Aside = 40f;

        Vector2 at;
        Vector2 older;
        Vector2 newer;
        double movedAt = double.NegativeInfinity;
        double olderAt;
        double newerAt;

        /// <summary>Call for every move of the pointer.</summary>
        /// <param name="seconds">The time, on any clock that only runs forward.</param>
        public void Moved(Vector2 point, double seconds)
        {
            if (seconds - movedAt > Rests)
            {
                older = newer = point;
                olderAt = newerAt = seconds;
            }
            else if (seconds - newerAt >= Measured)
            {
                older = newer;
                olderAt = newerAt;
                newer = point;
                newerAt = seconds;
            }

            at = point;
            movedAt = seconds;
        }

        /// <summary>True while the pointer moves toward the card; once it is on the card it has arrived.</summary>
        public bool HeadsFor(TitleBox card, double seconds)
        {
            double time = movedAt - olderAt;
            if (seconds - movedAt > Rests || time < Measured) return false;
            if (at.X >= card.Left && at.X <= card.Right && at.Y >= card.Top && at.Y <= card.Bottom) return false;

            Vector2 way = at - older;
            if (way.Length() < Slowest * time) return false;

            // Where its way runs through the card grown on every side: between the last of the edges it comes in over and the
            // first it goes out over.
            float into = 0f;
            float outOf = float.MaxValue;
            return Crosses(at.X, way.X, card.Left - Aside, card.Right + Aside, ref into, ref outOf)
                && Crosses(at.Y, way.Y, card.Top - Aside, card.Bottom + Aside, ref into, ref outOf);
        }

        static bool Crosses(float from, float way, float low, float high, ref float into, ref float outOf)
        {
            if (MathF.Abs(way) < 1e-4f) return from >= low && from <= high;

            float a = (low - from) / way;
            float b = (high - from) / way;
            into = MathF.Max(into, MathF.Min(a, b));
            outOf = MathF.Min(outOf, MathF.Max(a, b));
            return into <= outOf;
        }
    }
}
