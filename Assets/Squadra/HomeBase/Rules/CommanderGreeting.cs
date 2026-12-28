namespace Squadra.HomeBase
{
    /// <summary>
    /// The line under the base's name: it says who the player is here and how their campaign stands. Never "welcome back",
    /// since a launch starts a fresh campaign and the base can't tell a returning player from a new one.
    /// </summary>
    public static class CommanderGreeting
    {
        /// <param name="saluted">True as they come home from the first win of a mission and the squadron salutes them, which
        /// the line then explains.</param>
        public static string For(CampaignStanding campaign, bool saluted = false)
        {
            if (saluted)
                return campaign.Unlocked || !string.IsNullOrEmpty(campaign.NextMission)
                    ? "Mission won, Commander. The next one is ready."
                    : "Mission won, Commander.";
            if (campaign.Unlocked) return "Commander, a new mission is ready.";
            if (campaign.Won > 0)
                return "Commander, " + campaign.Won + " of " + campaign.Total + (campaign.Total == 1 ? " mission" : " missions")
                    + " completed.";
            return string.IsNullOrEmpty(campaign.NextMission)
                ? "Welcome, Commander."
                : "Welcome, Commander. Your first mission is ready.";
        }
    }
}
