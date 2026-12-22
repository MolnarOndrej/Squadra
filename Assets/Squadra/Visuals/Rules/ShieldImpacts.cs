using System;

namespace Squadra.Visuals
{
    /// <summary>
    /// The shots an energy shield still shows, each on its own: a new one never restarts or moves one already
    /// fading, so hits from several sides at once stay apart. It holds a fixed number, oldest first; one more than
    /// that takes the place of the oldest, which has faded the most.
    ///
    /// Everything runs on the clock of whoever owns the shield, which may stand still or slow down.
    /// </summary>
    public sealed class ShieldImpacts
    {
        readonly ShieldImpact[] impacts;
        readonly double seconds;
        int count;

        /// <summary>Room for <paramref name="most"/> impacts, each showing for <paramref name="seconds"/>.</summary>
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

        /// <summary>A shot strikes the shield.</summary>
        public void Add(ShieldImpact impact)
        {
            if (count == impacts.Length) Forget(1);
            impacts[count++] = impact;
        }

        /// <summary>Forgets the impacts that have faded by <paramref name="now"/>.</summary>
        public void Fade(double now)
        {
            // Struck in any order, so an older one behind a younger one is still found.
            int kept = 0;
            for (int i = 0; i < count; i++)
                if (now - impacts[i].At < seconds)
                    impacts[kept++] = impacts[i];
            count = kept;
        }

        void Forget(int oldest)
        {
            for (int i = oldest; i < count; i++) impacts[i - oldest] = impacts[i];
            count -= oldest;
        }
    }
}
