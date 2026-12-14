namespace Squadra.DodgePractice
{
    /// <summary>Draws what each launch sends. The drill draws at random; tests script the launches.</summary>
    public interface IDodgeLaunches
    {
        /// <summary>
        /// What the next launch sends: one thing along a lane, with its gap for a salvo, or a crossfire.
        /// <paramref name="streak"/> is the run's streak as it draws, and <paramref name="rush"/> is true when the
        /// launch belongs to a rush.
        /// </summary>
        DodgeVolley Next(DodgeTuning tuning, int streak, bool rush);
    }
}
