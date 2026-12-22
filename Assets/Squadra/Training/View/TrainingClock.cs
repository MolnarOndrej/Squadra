using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The clock every training's wait after a failure (<see cref="Squadra.Training.Grounding"/>) runs on, for the
    /// trainings and for whatever offers them.
    /// </summary>
    public static class TrainingClock
    {
        /// <summary>
        /// Seconds since the game started, in real time, which neither a pause, a menu, another scene nor the game's speed
        /// holds up.
        /// </summary>
        public static double Now => Time.realtimeSinceStartupAsDouble;
    }
}
