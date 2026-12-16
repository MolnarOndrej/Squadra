using System;
using System.Collections.Generic;

namespace Squadra.DodgePractice
{
    /// <summary>
    /// What dodge practice has earned in the session, across runs: the Dodge level it has reached with the
    /// experience earned toward the next, and the Orbs that count toward the practice challenge. A run adds to it
    /// as it earns; leaving the run keeps what was earned. Nothing here is saved.
    ///
    /// The levels are fixed when the progress is made: changing how many there are, or what they take, partway
    /// through would move a player's level under them.
    /// </summary>
    public sealed class DodgeProgress
    {
        readonly int[] xpPerLevel;

        /// <param name="xpPerLevel">
        /// The experience each level takes to reach the next, from level 1; the level after the last entry is the
        /// top. Copied, so the progress keeps these levels whatever later happens to the list. Missing means no
        /// levels to reach, which the tuning's own checks already report.
        /// </param>
        public DodgeProgress(IReadOnlyList<int> xpPerLevel)
        {
            if (xpPerLevel == null)
            {
                this.xpPerLevel = Array.Empty<int>();
                return;
            }

            this.xpPerLevel = new int[xpPerLevel.Count];
            for (int i = 0; i < this.xpPerLevel.Length; i++) this.xpPerLevel[i] = xpPerLevel[i];
        }

        /// <summary>The Dodge level, from 1.</summary>
        public int Level { get; private set; } = 1;

        /// <summary>Experience earned since <see cref="Level"/> was reached.</summary>
        public int CurrentXp { get; private set; }

        /// <summary>The Orbs earned toward the practice challenge.</summary>
        public int ChallengeCredits { get; private set; }

        /// <summary>The longest streak of any run in the session.</summary>
        public int BestStreak { get; private set; }

        /// <summary>The experience <see cref="Level"/> takes to reach the next; 0 at the last.</summary>
        public int XpNeededToNextLevel => IsAtLastLevel ? 0 : xpPerLevel[Level - 1];

        /// <summary>The Dodge level as it stands, with the experience it takes to the next.</summary>
        public DodgeLevel CurrentLevel => new DodgeLevel(Level, CurrentXp, XpNeededToNextLevel);

        // The level after the last entry has no next one to reach.
        bool IsAtLastLevel => Level > xpPerLevel.Length;

        /// <summary>
        /// Adds <paramref name="xp"/>. Once the current experience reaches what the level needs, the level goes up and
        /// what is left over carries into the new one, as many levels as it reaches.
        /// </summary>
        internal void AddXp(int xp)
        {
            CurrentXp += xp;

            // A loop, not a single check: one award can be worth more than the level it lands in takes, and then
            // it passes that level and carries on into the next. With today's tuning no award is that big, but
            // nothing in the tuning forbids it. The last level has no next one to reach, so experience earned
            // there only adds up; reaching it partway through an award stops the loop too.
            while (!IsAtLastLevel && CurrentXp >= XpNeededToNextLevel)
            {
                CurrentXp -= XpNeededToNextLevel;
                Level++;
            }
        }

        internal void AddChallengeCredit()
        {
            ChallengeCredits++;
        }

        internal void RecordStreak(int streak)
        {
            if (streak > BestStreak) BestStreak = streak;
        }
    }
}
