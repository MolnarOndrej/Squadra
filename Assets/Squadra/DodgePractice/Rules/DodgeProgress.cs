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
        /// <summary>The Dodge level, from 1.</summary>
        public int Level { get; private set; } = 1;

        /// <summary>Experience earned since <see cref="Level"/> was reached.</summary>
        public int CurrentXp { get; private set; }

        /// <summary>The Orbs earned toward the practice challenge.</summary>
        public int ChallengeCredits { get; private set; }

        /// <summary>The experience <see cref="Level"/> takes to reach the next with <paramref name="tuning"/>; 0 at the last.</summary>
        public int XpNeededToNextLevel(DodgeTuning tuning)
        {
            return IsAtLastLevel(tuning) ? 0 : tuning.XpPerLevel[Level - 1];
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
            CurrentXp += xp;

            // A loop, not a single check: one award can be worth more than the level it lands in takes, and then
            // it passes that level and carries on into the next. With today's tuning no award is that big, but
            // nothing in the tuning forbids it. The last level has no next one to reach, so experience earned
            // there only adds up; reaching it partway through an award stops the loop too.
            while (!IsAtLastLevel(tuning) && CurrentXp >= XpNeededToNextLevel(tuning))
            {
                CurrentXp -= XpNeededToNextLevel(tuning);
                Level++;
            }
        }

        // The tuning lists what each level takes to reach the next, so the level after its last entry is the top.
        bool IsAtLastLevel(DodgeTuning tuning)
        {
            IReadOnlyList<int> perLevel = tuning.XpPerLevel;
            return perLevel == null || Level > perLevel.Count;
        }

        internal void AddChallengeCredit()
        {
            ChallengeCredits++;
        }
    }
}
