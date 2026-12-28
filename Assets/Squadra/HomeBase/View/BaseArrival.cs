using Unity.Scripting.LifecycleManagement;
using UnityEngine.SceneManagement;

namespace Squadra
{
    /// <summary>
    /// The ways into the base of operations from the other scenes, and where in it the player arrives: at the place
    /// they left it from, or on the mission map (<see cref="CampaignSession.RequestMap"/>).
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class BaseArrival
    {
        /// <summary>Name of the base's scene in the build.</summary>
        public const string SceneName = "HomeBase";

        static string leftScene;

        /// <summary>
        /// Loads the base with the player coming back from a scene: from a mission to the place that sends them on
        /// missions, from a training to that training's own.
        /// </summary>
        /// <param name="scenePath">The scene they leave.</param>
        public static void ReturnFrom(string scenePath)
        {
            leftScene = scenePath;
            SceneManager.LoadScene(SceneName);
        }

        /// <summary>The scene the player comes back from, once per return; null when they come from the menu.</summary>
        public static string ConsumeReturn()
        {
            string left = leftScene;
            leftScene = null;
            return left;
        }
    }
}
