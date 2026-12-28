namespace Squadra.Campaign
{
    /// <summary>One mission of the campaign in its order, as the campaign rules see it.</summary>
    public readonly struct MissionSlot
    {
        /// <summary>Stable id, which progress is tracked by.</summary>
        public readonly string Id;

        /// <summary>True when the mission's file was prepared and the gameplay scene is in the build.</summary>
        public readonly bool Ready;

        /// <summary>
        /// Why a mission that has a file cannot be played, naming the mission and what is wrong with it. Null for a
        /// mission that is ready and for one that has no file yet.
        /// </summary>
        public readonly string Problem;

        public MissionSlot(string id, bool ready)
        {
            Id = id;
            Ready = ready;
            Problem = null;
        }

        MissionSlot(string id, string problem)
        {
            Id = id;
            Ready = false;
            Problem = problem;
        }

        /// <summary>A mission whose file could not be prepared.</summary>
        public static MissionSlot Failed(string id, string problem)
        {
            return new MissionSlot(id, string.IsNullOrEmpty(problem) ? "The mission could not be prepared." : problem);
        }

        public bool HasFailed => Problem != null;
    }
}
