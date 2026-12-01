using System.Collections.Generic;
using System.IO;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Squadra.EditorTools.SceneWiring;

namespace Squadra.EditorTools
{
    /// <summary>
    /// The Dart's stand-in for the Showcase, until stage 2's Dart look replaces it: the stage 1 draft that
    /// <c>Art/Darts/build_drafts.py</c> exports to <c>Models/DartStandIn/DartDraftA.fbx</c>, its URP materials
    /// in the draft's colors, and the prefab that offers the Dart's controls (<see cref="DartStandIn"/>).
    /// What is missing is made here; what exists is left as it is, its materials as edited in the Inspector.
    /// </summary>
    // Its tables never change, so there is nothing to reset between play sessions.
    [NoAutoStaticsCleanup]
    static class DartStandInAsset
    {
        internal const string Folder = ProjectFolders.Root + "/Visuals/Models/DartStandIn";
        internal const string ModelPath = Folder + "/DartDraftA.fbx";
        internal const string PrefabPath = Folder + "/DartStandIn.prefab";
        const string MaterialFolder = Folder + "/Materials";
        const string LitShader = "Universal Render Pipeline/Lit";
        const string PaintName = "DartPaint";
        const string ChargeGlowName = "DartChargeGlow";

        static readonly string[] MountNames =
        {
            "Mount.Engine", "Mount.Gun.L", "Mount.Gun.R", "Mount.RetroJet.L", "Mount.RetroJet.R", "Mount.Shield",
            "Mount.Wing.L", "Mount.Wing.R",
        };

        static readonly string[] MuzzleNames = { "Muzzle.Gun.L", "Muzzle.Gun.R" };

        // The draft's materials (make_materials in build_drafts.py): base color, metallic, roughness, and the
        // glow's color and brightness. Blender's emission strengths are far above what bloom needs here.
        static readonly (string name, int color, float metallic, float roughness, int glow, float intensity)[] Looks =
        {
            (PaintName, 0x3FA9FF, 0f, 0.62f, 0, 0f),
            ("DartGunmetal", 0x50565E, 0.5f, 0.55f, 0, 0f),
            ("DartGraphite", 0x2A2E34, 0.5f, 0.6f, 0, 0f),
            ("DartHeatRim", 0x3A2A22, 0.9f, 0.42f, 0, 0f),
            ("DartNozzleInside", 0x101114, 0.8f, 0.5f, 0, 0f),
            ("DartSensorEye", 0x7FEFFF, 0f, 0.3f, 0x5CE6FF, 2.5f),
            ("DartEngineGlow", 0xFFE2B8, 0f, 0.4f, 0xFFD7A0, 4f),
            (ChargeGlowName, 0xB07848, 0.9f, 0.35f, 0xFF3CA0, 6f), // the glow at full charge; the stand-in sets it
            ("DartShieldNode", 0x6A7078, 0.5f, 0.4f, 0, 0f),
        };

        /// <summary>
        /// The stand-in's prefab, made with its materials and the model's import settings when missing, or
        /// null when the exported model is not there (run <c>Art/Darts/build_drafts.py</c>). Call it after any
        /// new scene has been opened: a reference taken before goes stale.
        /// </summary>
        public static GameObject Ensure()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab != null) return prefab;

            if (AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath) == null)
            {
                Debug.LogError("Squadra: the Dart's stand-in model " + ModelPath + " is missing. Export it with Art/Darts/build_drafts.py.");
                return null;
            }

            Dictionary<string, Material> materials = EnsureMaterials();
            ImportWith(materials);
            return BuildPrefab(materials[PaintName], materials[ChargeGlowName]);
        }

        static Dictionary<string, Material> EnsureMaterials()
        {
            Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.Refresh();

            var materials = new Dictionary<string, Material>();
            foreach (var look in Looks)
            {
                string path = MaterialFolder + "/" + look.name + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(Shader.Find(LitShader)) { name = look.name };
                    material.SetColor("_BaseColor", Hex(look.color));
                    material.SetFloat("_Metallic", look.metallic);
                    material.SetFloat("_Smoothness", 1f - look.roughness);
                    AssetDatabase.CreateAsset(material, path);
                    if (look.intensity > 0f) Glow(material, Hex(look.glow), look.intensity);
                }

                materials.Add(look.name, material);
            }

            AssetDatabase.SaveAssets();
            return materials;
        }

        // URP's Lit keeps its emission on only while the material emits directly in real time: it sets the
        // keyword from that flag whenever it checks the material.
        static void Glow(Material material, Color color, float intensity)
        {
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
            material.SetColor("_EmissionColor", new Color(color.r * intensity, color.g * intensity, color.b * intensity, 1f));
            material.EnableKeyword(new LocalKeyword(material.shader, "_EMISSION"));
            EditorUtility.SetDirty(material);
        }

        // The model brings its own materials by name; the stand-in's take their place. Nothing else of the
        // file is wanted.
        static void ImportWith(Dictionary<string, Material> materials)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
            importer.bakeAxisConversion = true;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.isReadable = false;
            foreach (KeyValuePair<string, Material> material in materials)
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), material.Key), material.Value);
            importer.SaveAndReimport();
        }

        // The root holds the controls; the body under it rolls with the bank; the draft under that lies flat on
        // the battlefield, nose along +X and top toward the camera, which is how it comes in under its root.
        static GameObject BuildPrefab(Material paint, Material chargeGlow)
        {
            var root = new GameObject("DartStandIn");
            try
            {
                var body = new GameObject("Body").transform;
                body.SetParent(root.transform, false);
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath));
                model.transform.SetParent(body, false);
                model.transform.localRotation = Quaternion.identity;

                var standIn = root.AddComponent<DartStandIn>();
                Wire(standIn, "body", body);
                Wire(standIn, "paint", paint);
                Wire(standIn, "chargeGlow", chargeGlow);
                Wire(standIn, "mountPoints", Find(model.transform, MountNames));
                Wire(standIn, "muzzlePoints", Find(model.transform, MuzzleNames));
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        static Object[] Find(Transform model, string[] names)
        {
            var found = new List<Object>();
            foreach (string name in names)
            {
                Transform point = FindDeep(model, name);
                if (point != null) found.Add(point);
                else Debug.LogWarning("Squadra: the Dart's stand-in has no point named " + name + ".");
            }

            return found.ToArray();
        }

        static Transform FindDeep(Transform parent, string name)
        {
            if (parent.name == name) return parent;
            foreach (Transform child in parent)
            {
                Transform found = FindDeep(child, name);
                if (found != null) return found;
            }

            return null;
        }

        static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
        }
    }
}
