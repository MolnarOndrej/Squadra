using System.Collections.Generic;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

namespace Squadra.EditorTools
{
    /// <summary>
    /// The hull of a Dart's close-up model as one light mesh, front along +Z and top up, for whatever draws many Darts at
    /// once or a Dart's outline alone: the parts that wear the hull's material, without the retro jets.
    /// </summary>
    static class DartHullMesh
    {
        // Folded away in flight.
        const string RetroJet = "RetroJet";

        /// <summary>A mesh of its own with at most <paramref name="mostTriangles"/> triangles, still readable.</summary>
        internal static Mesh Build(GameObject prefab, Material hull, int mostTriangles) => Reduce(Merge(prefab, hull), mostTriangles);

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
        static Mesh Reduce(Mesh whole, int mostTriangles)
        {
            MeshLodUtility.GenerateMeshLods(whole, -1);
            int level = 0;
            while (level < whole.lodCount - 1 && whole.GetLod(0, level).indexCount > 3 * mostTriangles) level++;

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
            return Make(newPoints, newNormals, newMaps, triangles);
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
