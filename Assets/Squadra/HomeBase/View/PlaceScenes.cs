using UnityEngine.SceneManagement;

namespace Squadra
{
    /// <summary>
    /// The scenes the base leads to: whether one is there to be opened, and opening it. Played from the editor, the base also
    /// opens a scene that isn't in the build.
    /// </summary>
    static class PlaceScenes
    {
        public static bool IsThere(string scenePath)
        {
            if (string.IsNullOrEmpty(scenePath)) return false;
            if (SceneUtility.GetBuildIndexByScenePath(scenePath) >= 0) return true;
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.GetMainAssetTypeAtPath(scenePath) == typeof(UnityEditor.SceneAsset);
#else
            return false;
#endif
        }

        /// <summary>Starts loading a scene in place of the present one; false, and nothing happens, when that can't be done.</summary>
        public static bool Load(string scenePath)
        {
            if (!IsThere(scenePath)) return false;

#if UNITY_EDITOR
            if (SceneUtility.GetBuildIndexByScenePath(scenePath) < 0)
                return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath,
                    new LoadSceneParameters(LoadSceneMode.Single)) != null;
#endif
            return SceneManager.LoadSceneAsync(scenePath) != null;
        }
    }
}
