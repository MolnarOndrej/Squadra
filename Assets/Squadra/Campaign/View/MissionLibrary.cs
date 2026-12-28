using System.Collections.Generic;
using Squadra.Campaign;
using Squadra.Preparation;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The campaign's missions as found and prepared for this session. The first screen that needs them looks into the
    /// missions folder once and prepares every mission in it, locked ones included, before it takes any input; afterwards
    /// a mission is only looked up. The worlds' looks are dealt then and kept, so a restart, a return to the menu and a
    /// replay all show the same named worlds. A mission that cannot be prepared keeps its reason, and the reason is
    /// logged once. Nothing here is saved: a new launch looks, prepares and deals afresh.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class MissionLibrary
    {
        static CampaignMissions campaign;
        static Dictionary<string, PreparedMission> standalone;
        static System.Random random;

        static System.Random Random => random ??= new System.Random();

        /// <summary>
        /// Finds and prepares the campaign's missions, unless this session has done so already. It creates no battlefield
        /// and starts no match.
        /// </summary>
        public static void Prepare(MissionCatalog catalog)
        {
            if (catalog == null || campaign != null) return;

            LocalMissionFolder folder = LocalMissionFolder.OfTheGame;
            campaign = CampaignMissions.Load(folder, PoolsOf(catalog.Looks), Random);
            Report(campaign, folder.Location);
        }

        /// <summary>The prepared mission with this id. False when it was not prepared or could not be.</summary>
        public static bool TryGet(string missionId, out PreparedMission mission)
        {
            mission = campaign?.Find(missionId)?.Mission;
            return mission != null;
        }

        /// <summary>
        /// Why the mission with this id cannot be played, naming the mission and what is wrong. Null when it
        /// was prepared, has no file, or the missions have not been looked for.
        /// </summary>
        public static string ProblemOf(string missionId) => campaign?.Find(missionId)?.Problem;

        /// <summary>
        /// The campaign as its rules see it: every mission found, and previews up to <paramref name="planned"/>. Before the
        /// missions have been looked for, all are previews.
        /// </summary>
        public static MissionSlot[] ToSlots(int planned) => (campaign ?? CampaignMissions.None).ToSlots(planned);

        /// <summary>
        /// Prepares a file of the missions folder outside the campaign, for a mission scene opened on its own during
        /// development. The file needs no campaign number, only the name of its ID, so a draft can be tried this way. It
        /// counts for no campaign mission, and is prepared once per session like the rest. Null, after logging why, when
        /// it cannot be played.
        /// </summary>
        public static PreparedMission PrepareStandalone(string missionId, WorldLooks looks)
        {
            if (string.IsNullOrEmpty(missionId))
            {
                Debug.LogError("Squadra: this mission scene was opened on its own and has no mission to play.");
                return null;
            }

            standalone ??= new Dictionary<string, PreparedMission>();
            if (standalone.TryGetValue(missionId, out PreparedMission mission)) return mission;

            string fileName = CampaignMissions.FileNameOf(missionId);
            if (LocalMissionFolder.OfTheGame.TryRead(fileName, out string text, out string problem))
            {
                PreparationOutcome outcome = MissionPreparation.Prepare(null, missionId, text, PoolsOf(looks), Random);
                mission = outcome.Mission;
                problem = outcome.Explanation;
                ReportWarnings(fileName, outcome.Warnings);
            }

            if (mission == null) Debug.LogError("Squadra: " + fileName + " cannot be played:\n" + problem);
            standalone.Add(missionId, mission);
            return mission;
        }

        static WorldPools PoolsOf(WorldLooks looks) => looks != null ? looks.ToPools() : new WorldPools(null, null, null, null);

        static void Report(CampaignMissions missions, string folder)
        {
            if (missions.FolderProblem != null)
                Debug.LogError("Squadra: the missions folder \"" + folder + "\" cannot be read: " + missions.FolderProblem);
            else if (missions.Found.Count == 0)
                Debug.LogError("Squadra: there is no campaign mission in \"" + folder + "\".");

            foreach (CampaignMission mission in missions.Found)
            {
                if (mission.Problem != null) Debug.LogError("Squadra: " + mission.Problem);
                else ReportWarnings(mission.Label, mission.Warnings);
            }

            if (missions.LeftOut.Count > 0)
            {
                Debug.LogWarning("Squadra: these files in \"" + folder + "\" are not in the campaign: "
                    + string.Join(", ", missions.LeftOut) + ". A campaign mission's file is named like its ID, from "
                    + CampaignMissions.FileNameOf(CampaignMissions.IdOf(1)) + " to "
                    + CampaignMissions.FileNameOf(CampaignMissions.IdOf(CampaignMissions.MaxMissions)) + ", case included.");
            }
        }

        static void ReportWarnings(string label, IReadOnlyList<string> warnings)
        {
            if (warnings.Count > 0)
                Debug.LogWarning("Squadra: " + label + " was prepared with warnings:\n" + string.Join("\n", warnings));
        }
    }
}
