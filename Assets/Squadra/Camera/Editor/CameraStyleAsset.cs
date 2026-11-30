using System.IO;
using UnityEditor;
using UnityEngine;

namespace Squadra.EditorTools
{
    /// <summary>
    /// The camera style every scene's camera shares. The scene builders get it from here: it is created
    /// with its defaults when it is missing and otherwise left as edited in the Inspector.
    /// </summary>
    static class CameraStyleAsset
    {
        internal const string Folder = ProjectFolders.Root + "/Camera/Styles";
        internal const string Path = Folder + "/CameraStyle.asset";

        /// <summary>
        /// The shared camera style, created if missing. Call it after any new scene has been opened: a
        /// reference taken before goes stale.
        /// </summary>
        public static CameraStyle Ensure()
        {
            var style = AssetDatabase.LoadAssetAtPath<CameraStyle>(Path);
            if (style != null) return style;

            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            style = ScriptableObject.CreateInstance<CameraStyle>();
            AssetDatabase.CreateAsset(style, Path);
            AssetDatabase.SaveAssets();
            return style;
        }
    }
}
