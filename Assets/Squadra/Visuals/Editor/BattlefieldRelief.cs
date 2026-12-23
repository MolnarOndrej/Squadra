using System.Collections.Generic;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

namespace Squadra.EditorTools
{
    /// <summary>Prepare the small readable batch source once. The artist's FBX stays read-only.</summary>
    public static class BattlefieldRelief
    {
        const string Path = DartLookAsset.Folder + "/Battlefield.asset";
        const string Materials = SquadraAssetBuilder.DartFolder + "/Work/";

        internal static void Ensure(DartLook look)
        {
            if (look.BattlefieldModel == null)
            {
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Path);
                if (mesh == null)
                {
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(DartLookAsset.Folder + "/Battlefield.fbx");
                    if (model == null) return;
                    mesh = Prepare(model.GetComponentInChildren<MeshFilter>().sharedMesh, out _);
                    AddSections(mesh);
                    AssetDatabase.CreateAsset(mesh, Path);
                }
                SceneWiring.Wire(look, "battlefieldModel", mesh);
            }
            if (look.BattlefieldHull == null)
                SceneWiring.Wire(look, "battlefieldHull", AssetDatabase.LoadAssetAtPath<Material>(Materials + "BattlefieldDart.mat"));
            if (look.BattlefieldDrive == null)
                SceneWiring.Wire(look, "battlefieldDrive", AssetDatabase.LoadAssetAtPath<Material>(Materials + "DartDrive.mat"));
        }

        // The lighting review uses the same normals with the original panel codes as its control.
        public static Mesh Prepare(Mesh source, out Vector2[] originalCodes)
        {
            var shape = new Mesh { name = "Battlefield" };
            Vector2[] litCodes;
            using (var data = MeshUtility.AcquireReadOnlyMeshData(source))
            {
                var model = data[0];
                using (var points = new NativeArray<Vector3>(model.vertexCount, Allocator.Temp))
                using (var uv = new NativeArray<Vector2>(model.vertexCount, Allocator.Temp))
                using (var indices = new NativeArray<int>(model.GetSubMesh(0).indexCount, Allocator.Temp))
                {
                    model.GetVertices(points);
                    model.GetUVs(0, uv);
                    model.GetIndices(indices, 0);
                    originalCodes = uv.ToArray();
                    litCodes = uv.ToArray();
                    var normals = new Vector3[points.Length];
                    for (int i = 0; i < points.Length; i++)
                    {
                        normals[i] = PanelNormal(points[i], uv[i]);
                        // Catch light on the needle between hull and sensor, even when narrower than a pixel.
                        if (-points[i].x >= 0.43f && points[i].z > 0.017f && uv[i].y < 0.1f)
                            litCodes[i] = new Vector2(0, 0.66f);
                    }
                    shape.vertices = points.ToArray();
                    shape.normals = normals;
                    shape.triangles = indices.ToArray();
                    shape.uv = litCodes;
                }
            }

            return shape;
        }

        public static void AddSections(Mesh shape)
        {
            // The overhead FBX has no side walls. Keep a section through the body and wings
            // behind the panels for the two edge-on views. Dimensions follow A_BODY and A_OUTLINE.
            var points = new List<Vector3>(shape.vertices);
            var normals = new List<Vector3>(shape.normals);
            var codes = new List<Vector2>(shape.uv);
            var triangles = new List<int>(shape.triangles);
            void Section(Vector3 offset, Vector3 axis, Vector3 normal, (float x, float depth)[] stations)
            {
                int start = points.Count;
                foreach (var station in stations)
                {
                    int k = points.Count;
                    points.Add(offset + station.x * axis);
                    points.Add(offset + station.x * axis - station.depth * Vector3.forward);
                    normals.Add((normal + Vector3.forward * 0.9f).normalized);
                    normals.Add((normal - Vector3.forward * 0.9f).normalized);
                    codes.Add(new Vector2(1f, 1f));
                    codes.Add(new Vector2(1f, 1f));
                    if (k > start) triangles.AddRange(new[] { k - 2, k - 1, k, k, k - 1, k + 1 });
                }
            }
            Section(Vector3.zero, Vector3.left, new Vector3(0, 1, 0.2f).normalized, new[]
            {
                (-0.46f, 0.075f), (-0.33f, 0.12f), (0.06f, 0.12f), (0.30f, 0.075f), (0.46f, 0.013f)
            });
            Section(Vector3.right * 0.44f, Vector3.up, new Vector3(-1, 0, 0.2f).normalized, new[]
            {
                (-0.30f, 0.012f), (-0.08f, 0.035f), (-0.045f, 0.12f), (0.045f, 0.12f), (0.08f, 0.035f), (0.30f, 0.012f)
            });
            shape.SetVertices(points);
            shape.SetNormals(normals);
            shape.SetUVs(0, codes);
            shape.SetTriangles(triangles, 0);
        }

        // Each part is a flat polygon in the approved relief. Give it a lighting normal
        // before batching. Local +X is aft and +Z is up in the imported mesh.
        static Vector3 PanelNormal(Vector3 p, Vector2 code)
        {
            float x = -p.x;
            float y = p.y;
            float t = code.y;
            float side = Mathf.Sign(y);
            Vector3 Slope(float forward, float across) => new Vector3(-forward, across, 1).normalized;
            if (code.x > 0.5f)
            {
                if (Mathf.Abs(t - 0.84f) < 0.01f || Mathf.Abs(t - 0.70f) < 0.01f)
                {
                    // The wing rolls away from the raised spine toward its tip.
                    float tip = Mathf.InverseLerp(0.08f, 0.31f, Mathf.Abs(y));
                    return Slope(x * 1.65f + 0.46f, side * (0.04f + 1.52f * tip));
                }

                // Two faces of the spine meet at a ridge. The strips outside it face down more steeply.
                bool shoulder = t < 0.45f || (t > 0.94f && t < 0.99f);
                float tilt = shoulder ? 1.65f : Mathf.Abs(y) * 20f;
                return Slope(x * 0.52f - 0.14f, side * tilt);
            }

            if (t > 1.5f) return Slope(-0.35f, y * 12f);
            if (p.z < 0.001f) return Slope(x > 0 ? 0.19f : -0.25f, side * 0.84f);
            if (x < -0.34f) return Slope((x + 0.4f) * 21f, y * 34f);
            if (t > 0.6f) return Slope((x + 0.292f) * 40f, (y - side * 0.138f) * 40f);
            return Slope(0.2f, side * 0.55f);
        }
    }
}
