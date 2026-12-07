using System.Collections.Generic;

namespace Squadra.DodgePractice
{
    /// <summary>
    /// The Dodge level some experience reaches, and how far it is toward the next: level 1 below the first
    /// threshold, one more for each threshold reached. A later per-Dart battle can turn the level into a small,
    /// capped chance to evade a shot; nothing here decides that.
    /// </summary>
    public readonly struct DodgeLevel
    {
        DodgeLevel(int number, int xpIntoLevel, int xpForLevel)
        {
            Number = number;
            XpIntoLevel = xpIntoLevel;
            XpForLevel = xpForLevel;
        }

        /// <summary>The level, from 1.</summary>
        public int Number { get; }

        /// <summary>Experience earned since this level was reached.</summary>
        public int XpIntoLevel { get; }

        /// <summary>Experience between this level and the next; 0 at the last level.</summary>
        public int XpForLevel { get; }

        /// <summary>True at the last level there is.</summary>
        public bool IsLast => XpForLevel == 0;

        /// <summary>How far toward the next level, from 0 to 1; 1 at the last level.</summary>
        public double Progress => IsLast ? 1d : (double)XpIntoLevel / XpForLevel;

        /// <summary>The level <paramref name="xp"/> reaches with ascending <paramref name="thresholds"/>.</summary>
        public static DodgeLevel Of(int xp, IReadOnlyList<int> thresholds)
        {
            int reached = 0;
            int floor = 0;
            int count = thresholds != null ? thresholds.Count : 0;
            while (reached < count && xp >= thresholds[reached])
            {
                floor = thresholds[reached];
                reached++;
            }

            int span = reached < count ? thresholds[reached] - floor : 0;
            return new DodgeLevel(reached + 1, xp - floor, span);
        }
    }
}
