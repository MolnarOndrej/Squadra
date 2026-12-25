using System.Collections.Generic;
using System.IO;
using Unity.Collections;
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

        // Folded away in flight.
        const string RetroJet = "RetroJet";

        internal static void Ensure()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DartLookAsset.PrefabPath);
            Material hull = prefab.GetComponent<DartCloseUp>().Look.Hull;
            if (AssetDatabase.LoadAssetAtPath<Material>(MaterialPath) == null) AssetDatabase.CreateAsset(MakeMaterial(hull), MaterialPath);
            if (AssetDatabase.LoadAssetAtPath<Material>(LightsPath) == null) AssetDatabase.CreateAsset(MakeLights(), LightsPath);
            if (AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath) != null) return;

            Directory.CreateDirectory(Path.GetDirectoryName(MeshPath));
            AssetDatabase.Refresh();
            AssetDatabase.CreateAsset(Reduce(Merge(prefab, hull)), MeshPath);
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

        static Mesh Merge(GameObject prefab, Material hull)
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var maps = new List<Vector2>();
            var triangles = new List<int>();
            Matrix4x4 level = Matrix4x4.Rotate(Quaternion.LookRotation(Vector3.down, Vector3.left)) * prefab.transform.worldToLocalMatrix;
            foreach (MeshFilter part in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                if (part.name.Contains(RetroJet) || !part.TryGetComponent(out MeshRenderer renderer)) continue;

                Material[] materials = renderer.sharedMaterials;
                if (System.Array.IndexOf(materials, hull) < 0) continue;

                // The model's meshes are not readable in the game, but they are here.
                using Mesh.MeshDataArray read = MeshUtility.AcquireReadOnlyMeshData(part.sharedMesh);
                Mesh.MeshData mesh = read[0];
                using var partPoints = new NativeArray<Vector3>(mesh.vertexCount, Allocator.Temp);
                using var partNormals = new NativeArray<Vector3>(mesh.vertexCount, Allocator.Temp);
                using var partMaps = new NativeArray<Vector2>(mesh.vertexCount, Allocator.Temp);
                mesh.GetVertices(partPoints);
                mesh.GetNormals(partNormals);
                mesh.GetUVs(0, partMaps);

                Matrix4x4 to = level * part.transform.localToWorldMatrix;
                int first = points.Count;
                for (int i = 0; i < mesh.vertexCount; i++)
                {
                    points.Add(to.MultiplyPoint3x4(partPoints[i]));
                    normals.Add(to.MultiplyVector(partNormals[i]).normalized);
                    maps.Add(partMaps[i]);
                }

                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    if (materials[Mathf.Min(s, materials.Length - 1)] != hull) continue;

                    using var indices = new NativeArray<int>(mesh.GetSubMesh(s).indexCount, Allocator.Temp);
                    mesh.GetIndices(indices, s);
                    foreach (int index in indices) triangles.Add(first + index);
                }
            }

            return Make(points, normals, maps, triangles);
        }

        // The first of Unity's own levels of detail that is light enough, as a mesh of its own.
        static Mesh Reduce(Mesh whole)
        {
            MeshLodUtility.GenerateMeshLods(whole, -1);
            int level = 0;
            while (level < whole.lodCount - 1 && whole.GetLod(0, level).indexCount > 3 * MostTriangles) level++;

            Vector3[] points = whole.vertices;
            Vector3[] normals = whole.normals;
            Vector2[] maps = whole.uv;
            var kept = new Dictionary<int, int>();
            var newPoints = new List<Vector3>();
            var newNormals = new List<Vector3>();
            var newMaps = new List<Vector2>();
            var triangles = new List<int>();
            foreach (int index in whole.GetTriangles(0, level, true))
            {
                if (!kept.TryGetValue(index, out int at))
                {
                    kept.Add(index, at = newPoints.Count);
                    newPoints.Add(points[index]);
                    newNormals.Add(normals[index]);
                    newMaps.Add(maps[index]);
                }

                triangles.Add(at);
            }

            Object.DestroyImmediate(whole);
            Mesh light = Make(newPoints, newNormals, newMaps, triangles);
            light.name = "SquadronDart";
            light.UploadMeshData(true);
            return light;
        }

        static Mesh Make(List<Vector3> points, List<Vector3> normals, List<Vector2> maps, List<int> triangles)
        {
            var mesh = new Mesh();
            if (points.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, maps);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
