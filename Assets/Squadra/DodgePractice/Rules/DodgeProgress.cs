namespace Squadra.DodgePractice
{
    /// <summary>
    /// What dodge practice has earned in the session, across runs: the dodge experience that sets the Dodge level,
    /// and the Orbs that count toward the practice challenge. A run adds to it as it earns; leaving the run keeps
    /// what was earned. Nothing here is saved.
    /// </summary>
    public sealed class DodgeProgress
    {
        /// <summary>The total dodge experience.</summary>
        public int Xp { get; private set; }

        /// <summary>The Orbs earned toward the practice challenge.</summary>
        public int ChallengeCredits { get; private set; }

        /// <summary>The Dodge level that <see cref="Xp"/> reaches with <paramref name="tuning"/>'s thresholds.</summary>
        public DodgeLevel LevelWith(DodgeTuning tuning)
        {
            return DodgeLevel.Of(Xp, tuning.LevelThresholds);
        }

        internal void AddXp(int xp)
        {
            Xp += xp;
        }

        internal void AddChallengeCredit()
        {
            ChallengeCredits++;
        }
    }
}
