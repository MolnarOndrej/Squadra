using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Squadra.EditorTools.SceneWiring;

namespace Squadra.EditorTools
{
    /// <summary>
    /// The shipped warp (<see cref="WarpLook"/>): its materials, the Dart's hull and the map of its lines, and the asset that
    /// holds them. What is missing is made here; what exists is left as edited in the Inspector. To follow a new export of the
    /// Dart's model, delete the mesh and the map and run <c>Squadra &gt; Build Showcase Scene</c>.
    /// </summary>
    static class WarpLookAsset
    {
        const string Folder = ProjectFolders.Root + "/Warp";
        internal const string LookPath = Folder + "/WarpLook.asset";
        const string MeshPath = Folder + "/Meshes/WarpHull.asset";
        const string MapPath = Folder + "/Textures/WarpHullLines.png";

        internal static WarpLook Ensure()
        {
            Directory.CreateDirectory(Folder + "/Meshes");
            Directory.CreateDirectory(Folder + "/Materials");
            Directory.CreateDirectory(Folder + "/Textures");
            AssetDatabase.Refresh();
            var look = AssetDatabase.LoadAssetAtPath<WarpLook>(LookPath);
            if (look == null) AssetDatabase.CreateAsset(look = ScriptableObject.CreateInstance<WarpLook>(), LookPath);

            WireEmpty(look, "hullMesh", EnsureMesh());
            Texture2D map = EnsureMap();
            WireEmpty(look, "hull", EnsureMaterial("WarpHull", "Squadra/WarpHull", material => material.SetTexture("_Map", map)));
            WireEmpty(look, "echo", EnsureMaterial("WarpEcho", "Squadra/WarpHull", material =>
            {
                material.SetTexture("_Map", map);
                material.SetFloat("_Echo", 1f);
                material.SetFloat("_Cull", (float)CullMode.Off);
                material.SetFloat("_ZWrite", 0f);
                material.renderQueue = (int)RenderQueue.Transparent + 8;
            }));
            foreach (string part in new[] { "Lens", "Rift", "Bow", "Threads", "Sparks" })
                WireEmpty(look, part.ToLowerInvariant(), EnsureMaterial("Warp" + part, "Squadra/Warp" + part, null));
            EditorUtility.SetDirty(look);
            AssetDatabase.SaveAssetIfDirty(look);
            return look;
        }

        // Another mesh or material set by hand stays.
        static void WireEmpty(WarpLook look, string field, Object value)
        {
            if (new SerializedObject(look).FindProperty(field).objectReferenceValue == null) Wire(look, field, value);
        }

        static Material EnsureMaterial(string name, string shader, System.Action<Material> setUp)
        {
            string path = Folder + "/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;

            material = new Material(Shader.Find(shader)) { name = name };
            setUp?.Invoke(material);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static Mesh EnsureMesh()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (mesh != null) return mesh;

            GameObject dart = DartLookAsset.Ensure();
            mesh = WarpHullMesh.Build(dart, dart.GetComponent<DartCloseUp>().Look.Hull);
            mesh.name = "WarpHull";
            mesh.UploadMeshData(true);
            AssetDatabase.CreateAsset(mesh, MeshPath);
            return mesh;
        }

        static Texture2D EnsureMap()
        {
            if (!File.Exists(MapPath))
            {
                GameObject dart = DartLookAsset.Ensure();
                Texture2D drawn = WarpHullMap.Draw(dart, dart.GetComponent<DartCloseUp>().Look.Hull);
                File.WriteAllBytes(MapPath, drawn.EncodeToPNG());
                Object.DestroyImmediate(drawn);
                AssetDatabase.ImportAsset(MapPath);
                var importer = (TextureImporter)AssetImporter.GetAtPath(MapPath);
                importer.sRGBTexture = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.anisoLevel = 8;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(MapPath);
        }
    }
}
