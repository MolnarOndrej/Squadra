using Squadra.Campaign;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Squadra
{
    /// <summary>
    /// What the campaign needs besides its missions: how many are planned, the looks their worlds are dressed in and
    /// the one scene they are all played in. The missions themselves are not listed here: <see cref="MissionLibrary"/>
    /// finds them in the missions folder at every start, each a Mission Editor file named like its id, and the number
    /// in the id is the mission's place in the campaign. Progress is tracked by the id, so never change one that has
    /// shipped. A planned mission without a file appears on the map as a locked preview; one whose file cannot be
    /// prepared is shown unavailable, with the reason.
    /// </summary>
    [CreateAssetMenu(menuName = "Squadra/Mission Catalog", fileName = "Missions")]
    public sealed class MissionCatalog : ScriptableObject
    {
        [Tooltip("How many missions the map shows at least. Those without a file in the missions folder yet show as Coming "
            + "soon. Missions found beyond this number are shown too.")]
        [Range(0, CampaignMissions.MaxMissions)]
        [SerializeField] int plannedMissions;

        [Tooltip("The surfaces and names the missions' worlds are dressed in.")]
        [SerializeField] WorldLooks looks;

#if UNITY_EDITOR
        [Tooltip("The scene every mission is played in. It must be in the build.")]
        [SerializeField] UnityEditor.SceneAsset gameplayScene;
#endif

        [Tooltip("Project path of the gameplay scene. Filled in from Gameplay Scene.")]
        [SerializeField] string gameplayScenePath;

        public WorldLooks Looks => looks;

        /// <summary>The scene every mission is played in.</summary>
        public string GameplayScenePath => gameplayScenePath;

        /// <summary>
        /// The campaign as its rules see it, in order: a mission without a file is a preview, one that
        /// <see cref="MissionLibrary"/> could not prepare has failed with its reason, and one that was prepared is
        /// ready when the gameplay scene is in the build.
        /// </summary>
        public MissionSlot[] ToSlots()
        {
            MissionSlot[] slots = MissionLibrary.ToSlots(plannedMissions);
            if (!string.IsNullOrEmpty(gameplayScenePath) && SceneUtility.GetBuildIndexByScenePath(gameplayScenePath) >= 0)
                return slots;

            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].Ready) continue;

                slots[i] = MissionSlot.Failed(slots[i].Id, CampaignRules.LabelFor(i) + " cannot be played: the gameplay scene \""
                    + gameplayScenePath + "\" is not in the build.");
            }

            return slots;
        }

        /// <summary>Builds a catalog in memory, for example one with more planned missions to try out paging.</summary>
        public static MissionCatalog Create(string gameplayScenePath, WorldLooks looks, int plannedMissions)
        {
            var catalog = CreateInstance<MissionCatalog>();
            catalog.plannedMissions = plannedMissions;
            catalog.looks = looks;
            catalog.gameplayScenePath = gameplayScenePath ?? string.Empty;
#if UNITY_EDITOR
            if (catalog.gameplayScenePath.Length > 0)
                catalog.gameplayScene = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(gameplayScenePath);
#endif
            return catalog;
        }

#if UNITY_EDITOR
        // The Gameplay Scene field is what the designer edits; the path the game reads follows it, also
        // when the scene asset is moved or renamed.
        void OnValidate()
        {
            gameplayScenePath = gameplayScene != null ? UnityEditor.AssetDatabase.GetAssetPath(gameplayScene) : string.Empty;
        }
#endif
    }
}
