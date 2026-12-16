using System.Collections.Generic;

namespace Squadra.DodgePractice
{
    /// <summary>Draws what each launch sends. The drill draws at random; tests script the launches.</summary>
    public interface IDodgeLaunches
    {
        /// <summary>
        /// What the next launch sends: one thing along a lane, with its gap for a salvo, or a crossfire.
        /// <paramref name="streak"/> is the run's streak as it draws, <paramref name="rush"/> is true when the
        /// launch belongs to a rush, and <paramref name="lanes"/> are the lanes it may come along, those of the
        /// training drones ready to fire, never none; a launch along another lane is refused.
        /// </summary>
        DodgeVolley Next(DodgeTuning tuning, int streak, bool rush, IReadOnlyList<DodgeLane> lanes);
    }
}
