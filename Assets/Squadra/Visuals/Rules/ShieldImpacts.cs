using System;

namespace Squadra.Visuals
{
    /// <summary>
    /// The shots an energy shield still shows, each on its own: a new one never restarts or moves one already
    /// fading, so hits from several sides at once stay apart. It holds a fixed number, oldest first; when there is
    /// one more than that, the weakest makes room, and of equally strong ones the oldest, which has faded the most,
    /// so a shower of dust never hides where a shot struck.
    ///
    /// Everything runs on the clock of whoever owns the shield, which may stand still or slow down.
    /// </summary>
    public sealed class ShieldImpacts
    {
        readonly ShieldImpact[] impacts;
        readonly double seconds;
        int count;

        /// <summary>
        /// Room for <paramref name="most"/> impacts, a bolt's showing for <paramref name="seconds"/>, a stronger one's
        /// for longer and a weaker one's more briefly.
        /// </summary>
        public ShieldImpacts(int most, double seconds)
        {
            if (most < 1) throw new ArgumentOutOfRangeException(nameof(most), most, "A shield shows at least one impact.");
            if (!(seconds > 0)) throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "An impact shows for some time.");
            impacts = new ShieldImpact[most];
            this.seconds = seconds;
        }

        /// <summary>How many impacts show.</summary>
        public int Count => count;

        /// <summary>The impact at <paramref name="index"/> of those that show, the oldest first.</summary>
        public ShieldImpact this[int index]
        {
            get
            {
                if (index < 0 || index >= count)
                    throw new ArgumentOutOfRangeException(nameof(index), index, "The shield shows " + count + " impacts.");
                return impacts[index];
            }
        }

        /// <summary>A shot strikes the shield. With no room left, one weaker than all that show is not shown.</summary>
        public void Add(ShieldImpact impact)
        {
            if (count == impacts.Length)
            {
                int weakest = 0;
                for (int i = 1; i < count; i++)
                    if (impacts[i].Strength < impacts[weakest].Strength)
                        weakest = i;
                if (impact.Strength < impacts[weakest].Strength) return;
                Forget(weakest);
            }

            impacts[count++] = impact;
        }

        /// <summary>Forgets the impacts that have faded by <paramref name="now"/>.</summary>
        public void Fade(double now)
        {
            // Struck in any order, so an older one behind a younger one is still found.
            int kept = 0;
            for (int i = 0; i < count; i++)
                if (impacts[i].AgeAt(now) < seconds)
                    impacts[kept++] = impacts[i];
            count = kept;
        }

        void Forget(int index)
        {
            for (int i = index + 1; i < count; i++) impacts[i - 1] = impacts[i];
            count--;
        }
    }
}
