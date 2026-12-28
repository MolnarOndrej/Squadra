namespace Squadra.HomeBase
{
    /// <summary>
    /// What the game has to say about one place at the moment, from whatever the place leads to: how long it stays
    /// closed, what is new there and how the player stands. A place with nothing to say has the default report.
    /// </summary>
    public readonly struct PlaceReport
    {
        /// <summary>How the player stands there, such as "Level 6", or null for nothing to say.</summary>
        public readonly string Standing;

        /// <summary>What waits there that the player hasn't seen, such as "New mission: Crossfire", or null.</summary>
        public readonly string News;

        /// <summary>The whole seconds until the place opens again after a failure, or 0.</summary>
        public readonly int WaitSeconds;

        public PlaceReport(string standing, string news = null, int waitSeconds = 0)
        {
            Standing = standing;
            News = news;
            WaitSeconds = waitSeconds;
        }

        /// <summary>
        /// The report of a place that leads to missions: the one just unlocked, or the next to play. With none left it says
        /// whether more are to come, so the place never falls silent on a commander who has done all there is.
        /// </summary>
        public static PlaceReport ForMissions(CampaignStanding campaign)
        {
            bool named = !string.IsNullOrEmpty(campaign.NextMission);
            if (campaign.Unlocked) return new PlaceReport(null, named ? "New mission: " + campaign.NextMission : "New mission");
            if (named) return new PlaceReport("Next: " + campaign.NextMission);
            if (campaign.Complete) return new PlaceReport("Campaign complete");
            return new PlaceReport(campaign.MoreToCome ? "More missions coming soon" : null);
        }

        /// <summary>The report of a training: the player's level in it and the wait after a failure.</summary>
        public static PlaceReport ForTraining(int level, int waitSeconds)
        {
            return new PlaceReport("Level " + level, null, waitSeconds);
        }
    }
}
