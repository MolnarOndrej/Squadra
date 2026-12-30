using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Squadra.EditorTools.SceneWiring;

namespace Squadra.EditorTools
{
    /// <summary>
    /// The takes of the warp's sounds, which <c>Art/Warp/sounds/make_warp_sounds.py</c> makes, put into a scene's
    /// <see cref="WarpSounds"/>. A sound that has takes keeps them.
    /// </summary>
    static class WarpSoundTakes
    {
        const string Folder = ProjectFolders.Root + "/Warp/Sounds/";

        internal static void Wire(WarpSounds sounds)
        {
            Fill(sounds, "gather", "WarpGather");
            Fill(sounds, "leave", "WarpJump");
            Fill(sounds, "leaveNext", "WarpPass");
            Fill(sounds, "herald", "WarpHerald");
            Fill(sounds, "arrive", "WarpArrive");
            Fill(sounds, "arriveNext", "WarpFall");
        }

        // One take of that name, or several that are numbered from 1.
        static void Fill(WarpSounds sounds, string field, string name)
        {
            var serialized = new SerializedObject(sounds);
            SerializedProperty clips = Property(serialized, field).FindPropertyRelative("clips");
            if (clips.arraySize > 0) return;

            var takes = new List<AudioClip>();
            var only = AssetDatabase.LoadAssetAtPath<AudioClip>(Folder + name + ".wav");
            if (only != null) takes.Add(only);
            for (int number = 1; ; number++)
            {
                var take = AssetDatabase.LoadAssetAtPath<AudioClip>(Folder + name + number + ".wav");
                if (take == null) break;
                takes.Add(take);
            }

            if (takes.Count == 0) Debug.LogWarning("Squadra: no takes found of the warp's sound " + name);
            clips.arraySize = takes.Count;
            for (int i = 0; i < takes.Count; i++) clips.GetArrayElementAtIndex(i).objectReferenceValue = takes[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
