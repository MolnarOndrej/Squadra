namespace Squadra
{
    /// <summary>
    /// What a screen the player comes back to between missions does as it opens, so that each starts from the same
    /// state: the main menu and the base of operations do it first thing.
    /// </summary>
    public static class BetweenMissions
    {
        /// <summary>
        /// Leaves the last run behind, starts the menu's music and finds the campaign's missions. Call it in Awake,
        /// before the screen takes input.
        /// </summary>
        public static void Begin(MissionCatalog catalog)
        {
            // The menus run at normal speed whatever the game speed; a mission left behind takes its
            // pause with it.
            GameSettings.Clock.EndRun();
            CampaignSession.EndMission();
            MusicPlayer.PlayMenu();

            // Every mission in the missions folder is prepared before the player can choose one, so the campaign knows
            // which can be played. Once done, this session keeps them as they are.
            MissionLibrary.Prepare(catalog);
        }
    }
}
