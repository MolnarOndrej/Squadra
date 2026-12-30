using System.IO;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;

namespace Squadra.EditorTools
{
    /// <summary>
    /// The Dart as the base's squadrons are drawn (<see cref="BaseSquadrons"/>): the hull parts of the close-up model as one
    /// mesh with a tenth of its triangles, front along +Z and top up, the hull's own material made to be drawn many at once,
    /// and the material of their position lights. Made here when missing; to follow a new export of the model, delete the mesh and run
    /// <c>Squadra &gt; Build Base of Operations Scene</c>.
    /// </summary>
    // Its table never changes, so there is nothing to reset between play sessions.
    [NoAutoStaticsCleanup]
    static class SquadronDartAsset
    {
        internal const string MeshPath = HomeBaseAssets.Folder + "/Meshes/SquadronDart.asset";
        internal const string MaterialPath = HomeBaseAssets.Folder + "/Materials/SquadronDart.mat";
        internal const string LightsPath = HomeBaseAssets.Folder + "/Materials/SquadronLights.mat";

        // About forty to seventy pixels long on a full HD screen, and twice that at 4K.
        const int MostTriangles = 6000;
        static readonly (string, float)[] Paint =
        {
            ("_PaintDepth", 0.5f), ("_PaintGrey", 0.12f), ("_PaintGreyest", 0.2f), ("_PaintFade", 0.6f), ("_WornPaintPale", 0.4f),
            // Without a gloss: the star glances along those on the outer pad and would turn their blue lavender.
            ("_ClearCoatMask", 0f), ("_Smoothness", 0.25f),
        };

        internal static void Ensure()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DartLookAsset.PrefabPath);
            Material hull = prefab.GetComponent<DartCloseUp>().Look.Hull;
            if (AssetDatabase.LoadAssetAtPath<Material>(MaterialPath) == null) AssetDatabase.CreateAsset(MakeMaterial(hull), MaterialPath);
            if (AssetDatabase.LoadAssetAtPath<Material>(LightsPath) == null) AssetDatabase.CreateAsset(MakeLights(), LightsPath);
            if (AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath) != null) return;

            Directory.CreateDirectory(Path.GetDirectoryName(MeshPath));
            AssetDatabase.Refresh();
            Mesh mesh = DartHullMesh.Build(prefab, hull, MostTriangles);
            mesh.name = "SquadronDart";
            mesh.UploadMeshData(true);
            AssetDatabase.CreateAsset(mesh, MeshPath);
        }

        // The base's star is far brighter than the lights the hull's paint was greyed for, and bleaches it to a pale lavender.
        static Material MakeMaterial(Material hull)
        {
            var material = new Material(hull) { name = "SquadronDart", parent = hull, enableInstancing = true };
            foreach ((string name, float value) in Paint) material.SetFloat(name, value);
            return material;
        }

        static Material MakeLights() =>
            new Material(Shader.Find("Squadra/SquadronLights")) { name = "SquadronLights", enableInstancing = true };
    }
}
