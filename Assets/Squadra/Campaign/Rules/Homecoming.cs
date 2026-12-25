namespace Squadra.Campaign
{
    /// <summary>
    /// Whether the player who comes home is to be saluted: only straight from the match in which they won a mission for the
    /// first time, and only once. Any other way home has nothing special about it: after a defeat, from a mission left
    /// early, from one already won before, or a second time.
    /// </summary>
    public sealed class Homecoming
    {
        bool salutes;

        /// <summary>
        /// Call when a mission is launched or started over: whatever was won before it, the player didn't come home with it.
        /// </summary>
        public void SetOff() => salutes = false;

        /// <summary>
        /// Call when a match ends, before <paramref name="progress"/> learns of the victory: it tells whether the mission had
        /// been won already.
        /// </summary>
        /// <param name="missionId">Null for a match that belongs to no mission.</param>
        public void Conclude(CampaignProgress progress, string missionId, bool victory)
        {
            salutes = victory && !string.IsNullOrEmpty(missionId) && !progress.IsCompleted(missionId);
        }

        /// <summary>Call when the player is home. True if they are to be saluted, once.</summary>
        public bool Arrive()
        {
            bool due = salutes;
            salutes = false;
            return due;
        }
    }
}
