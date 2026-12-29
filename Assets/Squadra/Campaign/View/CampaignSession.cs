using Squadra.Campaign;
using Unity.Scripting.LifecycleManagement;

namespace Squadra
{
    /// <summary>
    /// The campaign state that outlives a scene: progress for this game session, the mission being played
    /// and a pending request to open the base on the mission map. Nothing here is saved, so every launch
    /// starts a fresh campaign.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class CampaignSession
    {
        static CampaignProgress progress;
        static string activeMissionId;
        static bool mapRequested;
        static Homecoming homecoming;

        public static CampaignProgress Progress => progress ??= new CampaignProgress();

        static Homecoming Homecoming => homecoming ??= new Homecoming();

        /// <summary>The mission launched from the map, or null in the menu or a scene opened on its own.</summary>
        public static string ActiveMissionId => activeMissionId;

        /// <summary>Call when the map launches a mission, before its scene loads.</summary>
        public static void BeginMission(string missionId)
        {
            activeMissionId = missionId;
            Homecoming.SetOff();
        }

        /// <summary>
        /// Call when the match starts over, before its scene loads again. It stays the active mission, but the player sets
        /// off anew: leaving now, they don't come home with what they won before.
        /// </summary>
        public static void StartOver() => Homecoming.SetOff();

        /// <summary>Call when the player is back in the menu: a later victory belongs to no mission.</summary>
        public static void EndMission()
        {
            activeMissionId = null;
        }

        /// <summary>
        /// The campaign launch flow: starts the mission at <paramref name="index"/> of the catalog if the
        /// campaign allows it, and hands back the scene to load: the shared gameplay scene, which builds
        /// the active mission's battlefield. The map and the results screen's Next Mission both launch
        /// through here, so the same rules apply to both.
        /// </summary>
        public static bool TryBeginMission(MissionCatalog catalog, int index, out string scenePath)
        {
            scenePath = null;
            if (catalog == null) return false;

            MissionSlot[] missions = catalog.ToSlots();
            if (!CampaignRules.CanLaunch(missions, Progress, index)) return false;

            scenePath = catalog.GameplayScenePath;
            BeginMission(missions[index].Id);
            return true;
        }

        /// <summary>
        /// The match result boundary: call once when the running match ends. A win completes the active
        /// campaign mission; a defeat, a restart or leaving the scene never grants or takes away
        /// progress. Returns what the results screen offers next. A scene opened on its own, with no
        /// active mission, gets a plain result with no Next Mission.
        /// </summary>
        public static ResultsPlan ConcludeMission(MissionCatalog catalog, bool victory)
        {
            Homecoming.Conclude(Progress, activeMissionId, victory);
            MissionSlot[] missions = catalog != null ? catalog.ToSlots() : System.Array.Empty<MissionSlot>();
            return CampaignRules.ConcludeMission(missions, Progress, activeMissionId, victory);
        }

        /// <summary>
        /// Call when the base opens. True if the player comes home from the first win of a mission and is to be saluted, once.
        /// </summary>
        public static bool ConsumeSalute() => Homecoming.Arrive();

        /// <summary>Asks the base to open on the mission map the next time its scene loads.</summary>
        public static void RequestMap()
        {
            mapRequested = true;
        }

        /// <summary>True once per <see cref="RequestMap"/>.</summary>
        public static bool ConsumeMapRequest()
        {
            bool requested = mapRequested;
            mapRequested = false;
            return requested;
        }
    }
}
