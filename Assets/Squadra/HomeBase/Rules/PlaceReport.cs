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

        /// <summary>What waits there that the player hasn't seen, such as "New mission", or null.</summary>
        public readonly string News;

        /// <summary>The whole seconds until the place opens again after a failure, or 0.</summary>
        public readonly int WaitSeconds;

        public PlaceReport(string standing, string news = null, int waitSeconds = 0)
        {
            Standing = standing;
            News = news;
            WaitSeconds = waitSeconds;
        }

        /// <summary>The report of a place that leads to missions: whether one was just unlocked, and the next to play.</summary>
        /// <param name="nextMission">The name of the next mission to play, or null when none is left.</param>
        public static PlaceReport ForMissions(string nextMission, bool unlocked)
        {
            return new PlaceReport(string.IsNullOrEmpty(nextMission) ? null : "Next: " + nextMission,
                unlocked ? "New mission" : null);
        }

        /// <summary>The report of a training: the player's level in it and the wait after a failure.</summary>
        public static PlaceReport ForTraining(int level, int waitSeconds)
        {
            return new PlaceReport("Level " + level, null, waitSeconds);
        }
    }
}
