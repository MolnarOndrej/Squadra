namespace Squadra.HomeBase
{
    /// <summary>How the campaign stands, as far as the base tells its commander.</summary>
    public readonly struct CampaignStanding
    {
        /// <summary>How many missions are won, and how many the campaign has, those still to be made among them.</summary>
        public readonly int Won;

        public readonly int Total;

        /// <summary>The name of the next mission to play, or null when none is left for now.</summary>
        public readonly string NextMission;

        /// <summary>True when that mission was just unlocked and the mission map hasn't shown it yet.</summary>
        public readonly bool Unlocked;

        /// <summary>True when missions are still to be made, shown on the map as coming soon.</summary>
        public readonly bool MoreToCome;

        public CampaignStanding(int won, int total, string nextMission, bool unlocked = false, bool moreToCome = false)
        {
            Won = won;
            Total = total;
            NextMission = nextMission;
            Unlocked = unlocked;
            MoreToCome = moreToCome;
        }

        public bool Complete => Total > 0 && Won >= Total;
    }
}
