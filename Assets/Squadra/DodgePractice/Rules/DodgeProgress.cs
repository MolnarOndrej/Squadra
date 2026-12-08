using System.Collections.Generic;

namespace Squadra.DodgePractice
{
    /// <summary>
    /// What dodge practice has earned in the session, across runs: the dodge experience, the Dodge level it has
    /// reached with the experience earned toward the next, and the Orbs that count toward the practice challenge.
    /// A run adds to it as it earns; leaving the run keeps what was earned. Nothing here is saved.
    /// </summary>
    public sealed class DodgeProgress
    {
        /// <summary>The total dodge experience.</summary>
        public int Xp { get; private set; }

        /// <summary>The Dodge level, from 1.</summary>
        public int Level { get; private set; } = 1;

        /// <summary>Experience earned since <see cref="Level"/> was reached.</summary>
        public int CurrentXp { get; private set; }

        /// <summary>The Orbs earned toward the practice challenge.</summary>
        public int ChallengeCredits { get; private set; }

        /// <summary>The experience <see cref="Level"/> takes to reach the next with <paramref name="tuning"/>; 0 at the last.</summary>
        public int XpNeededToNextLevel(DodgeTuning tuning)
        {
            IReadOnlyList<int> perLevel = tuning.XpPerLevel;
            return perLevel != null && Level <= perLevel.Count ? perLevel[Level - 1] : 0;
        }

        /// <summary>The Dodge level as it stands, with the experience it takes to the next with <paramref name="tuning"/>.</summary>
        public DodgeLevel LevelWith(DodgeTuning tuning)
        {
            return new DodgeLevel(Level, CurrentXp, XpNeededToNextLevel(tuning));
        }

        /// <summary>
        /// Adds <paramref name="xp"/>. Once the current experience reaches what the level needs, the level goes up and
        /// what is left over carries into the new one, as many levels as it reaches.
        /// </summary>
        internal void AddXp(int xp, DodgeTuning tuning)
        {
            Xp += xp;
            CurrentXp += xp;

            int needed = XpNeededToNextLevel(tuning);
            while (needed > 0 && CurrentXp >= needed)
            {
                CurrentXp -= needed;
                Level++;
                needed = XpNeededToNextLevel(tuning);
            }
        }

        internal void AddChallengeCredit()
        {
            ChallengeCredits++;
        }
    }
}
