using System.Collections.Generic;

namespace Squadra.Campaign
{
    /// <summary>
    /// The campaign's unlock rules. A mission can be launched when it is ready and the mission right
    /// before it in the catalog is completed; the first mission has no prerequisite.
    /// </summary>
    public static class CampaignRules
    {
        /// <summary>"Mission 1" for the campaign's first mission, and so on.</summary>
        public static string LabelFor(int index) => "Mission " + (index + 1);

        public static MissionState StateOf(IReadOnlyList<MissionSlot> missions, CampaignProgress progress, int index)
        {
            MissionSlot mission = missions[index];
            if (mission.HasFailed) return MissionState.Unavailable;
            if (!mission.Ready) return MissionState.Preview;
            if (progress.IsCompleted(mission.Id)) return MissionState.Completed;
            if (index == 0 || progress.IsCompleted(missions[index - 1].Id)) return MissionState.Available;
            return MissionState.Locked;
        }

        public static bool CanLaunch(IReadOnlyList<MissionSlot> missions, CampaignProgress progress, int index)
        {
            if (index < 0 || index >= missions.Count) return false;

            MissionState state = StateOf(missions, progress, index);
            return state == MissionState.Available || state == MissionState.Completed;
        }

        /// <summary>
        /// True when the mission became available by completing its predecessor and the map has not shown
        /// that yet. The first mission is available from the start, so it never needs a reveal.
        /// </summary>
        public static bool NeedsReveal(IReadOnlyList<MissionSlot> missions, CampaignProgress progress, int index)
        {
            return index > 0
                && StateOf(missions, progress, index) == MissionState.Available
                && !progress.IsRevealed(missions[index].Id);
        }

        /// <summary>The first mission waiting for its unlock to be shown, or -1.</summary>
        public static int FirstPendingReveal(IReadOnlyList<MissionSlot> missions, CampaignProgress progress)
        {
            for (int i = 1; i < missions.Count; i++)
            {
                if (NeedsReveal(missions, progress, i)) return i;
            }

            return -1;
        }

        /// <summary>The first mission that is available and not won yet, or -1: where the player goes next.</summary>
        public static int NextMission(IReadOnlyList<MissionSlot> missions, CampaignProgress progress)
        {
            for (int i = 0; i < missions.Count; i++)
            {
                if (StateOf(missions, progress, i) == MissionState.Available) return i;
            }

            return -1;
        }

        /// <summary>
        /// The mission the main menu offers to play straight away, or -1 for none: once the player has won a
        /// campaign mission, the first mission in catalog order that can be played now and has not been won.
        /// A new player gets none, so they go through Single Player and the mission map first.
        /// </summary>
        public static int QuickPlayMission(IReadOnlyList<MissionSlot> missions, CampaignProgress progress)
        {
            return progress.CompletedCount > 0 ? NextMission(missions, progress) : -1;
        }

        /// <summary>
        /// How many of the catalog's missions are won: the campaign progress the mission map shows. A won
        /// mission the catalog no longer has does not count, nor does one whose file could not be loaded.
        /// </summary>
        public static int CompletedMissions(IReadOnlyList<MissionSlot> missions, CampaignProgress progress)
        {
            int completed = 0;
            for (int i = 0; i < missions.Count; i++)
            {
                if (StateOf(missions, progress, i) == MissionState.Completed) completed++;
            }

            return completed;
        }

        /// <summary>The catalog index of a mission id, or -1 when the catalog has no such mission.</summary>
        public static int IndexOf(IReadOnlyList<MissionSlot> missions, string missionId)
        {
            if (string.IsNullOrEmpty(missionId)) return -1;

            for (int i = 0; i < missions.Count; i++)
            {
                if (missions[i].Id == missionId) return i;
            }

            return -1;
        }

        /// <summary>
        /// The match result boundary: call once when an attempt at a mission ends. A victory is recorded
        /// first, so that it counts toward what the results screen then offers; a defeat changes nothing.
        /// The mission that follows is always the very next catalog entry, never a later one that happens
        /// to be ready. Winning the last catalog entry completes the campaign.
        /// A match played outside the campaign (<paramref name="missionId"/> is null or not in the
        /// catalog) gets a plain Victory or Defeat with no Next Mission.
        /// </summary>
        public static ResultsPlan ConcludeMission(IReadOnlyList<MissionSlot> missions, CampaignProgress progress,
            string missionId, bool victory)
        {
            if (victory) progress.Complete(missionId);

            ResultsHeading heading = victory ? ResultsHeading.Victory : ResultsHeading.Defeat;
            int index = IndexOf(missions, missionId);
            if (index < 0)
                return new ResultsPlan(heading, NextMissionState.Hidden, -1, ResultsAction.Restart);

            int next = index + 1;
            if (next >= missions.Count)
            {
                return victory
                    ? new ResultsPlan(ResultsHeading.CampaignComplete, NextMissionState.Hidden, -1,
                        ResultsAction.BackToMenu)
                    : new ResultsPlan(heading, NextMissionState.Hidden, -1, ResultsAction.Restart);
            }

            if (!victory)
                return new ResultsPlan(heading, NextMissionState.WinRequired, next, ResultsAction.Restart);

            if (CanLaunch(missions, progress, next))
                return new ResultsPlan(heading, NextMissionState.Enabled, next, ResultsAction.NextMission);

            NextMissionState blocked = StateOf(missions, progress, next) == MissionState.Unavailable
                ? NextMissionState.Unavailable
                : NextMissionState.ComingSoon;
            return new ResultsPlan(heading, blocked, next, ResultsAction.Restart);
        }
    }
}
