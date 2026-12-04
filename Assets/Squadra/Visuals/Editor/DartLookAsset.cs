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
    /// The shipped Dart look (<see cref="DartLook"/>): the close-up model that <c>Art/Darts/build_dart.py</c>
    /// exports to <c>Models/Dart/Dart.fbx</c> with its maps in <c>Models/Dart/Textures</c>, the look's materials,
    /// the close-up prefab that offers the Dart's controls (<see cref="DartCloseUp"/>) and the look asset that
    /// holds them all. What is missing is made here; what exists is left as it is, the materials and the look as
    /// edited in the Inspector.
    /// </summary>
    // Its tables never change, so there is nothing to reset between play sessions.
    [NoAutoStaticsCleanup]
    static class DartLookAsset
    {
        internal const string Folder = ProjectFolders.Root + "/Visuals/Models/Dart";
        internal const string ModelPath = Folder + "/Dart.fbx";
        internal const string PrefabPath = Folder + "/Dart.prefab";
        internal const string LookPath = Folder + "/DartLook.asset";
        const string TextureFolder = Folder + "/Textures";
        const string MaterialFolder = Folder + "/Materials";
        const int TextureSize = 4096;   // as build_dart.py bakes the maps
        const string HullShader = "Squadra/DartHull";
        const string PlumeShader = "Squadra/DartPlume";
        const string LitShader = "Universal Render Pipeline/Lit";

        // The export's materials by name (export_materials in build_dart.py).
        const string HullName = "DartHull";
        const string SensorEyeName = "DartSensorEye";
        const string EngineGlowName = "DartEngineGlow";
        const string ChargeGlowName = "DartChargeGlow";
        const string PlumeName = "DartPlume";

        // The glows, lit in URP: base color, metallic, smoothness, and the glow's color and brightness. The
        // charge glow's brightness comes from the look at runtime. The engine glow's base is the nozzles' dark
        // inside, which is what shows while it is off, as in a retro jet's throat when the jet isn't firing.
        static readonly (string name, int color, float metallic, float smoothness, int glow, float intensity)[] Glows =
        {
            (SensorEyeName, 0x7FEFFF, 0f, 0.7f, 0x5CE6FF, 3f),
            (EngineGlowName, 0x1C1D22, 0f, 0.6f, 0xFFD7A0, 5f),
            (ChargeGlowName, 0xB07848, 0.9f, 0.65f, 0x000000, 0f),
        };

        /// <summary>
        /// The shipped look's close-up prefab, made with the look, its materials and the model's import settings
        /// when missing, or null when the exported model is not there (run <c>Art/Darts/build_dart.py</c>). Call it
        /// after any new scene has been opened: a reference taken before goes stale.
        /// </summary>
        public static GameObject Ensure()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab != null) return prefab;

            if (AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath) == null)
            {
                Debug.LogError("Squadra: the Dart's close-up model " + ModelPath + " is missing. Export it with Art/Darts/build_dart.py.");
                return null;
            }

            Dictionary<string, Material> materials = EnsureMaterials();
            ImportWith(materials);
            DartLook look = EnsureLook(materials);
            prefab = BuildPrefab(look);
            Wire(look, "closeUpModel", prefab);
            EditorUtility.SetDirty(look);
            AssetDatabase.SaveAssets();
            return prefab;
        }

        // ------------------------------------------------------------------ materials

        static Dictionary<string, Material> EnsureMaterials()
        {
            Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.Refresh();
            Texture2D baseMap = EnsureTexture("DartBaseColor", TextureImporterType.Default, true);
            Texture2D mask = EnsureTexture("DartMask", TextureImporterType.Default, false);
            Texture2D normal = EnsureTexture("DartNormal", TextureImporterType.NormalMap, false);

            var materials = new Dictionary<string, Material>
            {
                [HullName] = EnsureMaterial(HullName, HullShader, material =>
                {
                    material.SetTexture("_BaseMap", baseMap);
                    material.SetTexture("_MetallicGlossMap", mask);
                    material.SetTexture("_OcclusionMap", mask);
                    material.SetTexture("_BumpMap", normal);
                }),
                [PlumeName] = EnsureMaterial(PlumeName, PlumeShader, null),
            };
            foreach (var glow in Glows)
            {
                materials[glow.name] = EnsureMaterial(glow.name, LitShader, material =>
                {
                    material.SetColor("_BaseColor", Hex(glow.color));
                    material.SetFloat("_Metallic", glow.metallic);
                    material.SetFloat("_Smoothness", glow.smoothness);
                    Glow(material, Hex(glow.glow), glow.intensity);
                });
            }

            AssetDatabase.SaveAssets();
            return materials;
        }

        static Material EnsureMaterial(string name, string shader, System.Action<Material> setUp)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;

            material = new Material(Shader.Find(shader)) { name = name };
            AssetDatabase.CreateAsset(material, path);
            setUp?.Invoke(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        // The base color is sRGB; the mask and the normals are data. The maps are TextureSize square, as baked.
        static Texture2D EnsureTexture(string name, TextureImporterType type, bool srgb)
        {
            string path = TextureFolder + "/" + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null)
            {
                Debug.LogError("Squadra: the Dart's map " + path + " is missing. Export it with Art/Darts/build_dart.py.");
                return null;
            }

            if (importer.textureType != type || importer.sRGBTexture != srgb || importer.alphaIsTransparency
                || importer.maxTextureSize != TextureSize)
            {
                importer.textureType = type;
                importer.sRGBTexture = srgb;
                importer.alphaIsTransparency = false;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.maxTextureSize = TextureSize;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // URP's Lit keeps its emission on only while the material emits directly in real time: it sets the
        // keyword from that flag whenever it checks the material. A glow set at runtime starts dark.
        static void Glow(Material material, Color color, float intensity)
        {
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
            material.SetColor("_EmissionColor", new Color(color.r * intensity, color.g * intensity, color.b * intensity, 1f));
            material.EnableKeyword(new LocalKeyword(material.shader, "_EMISSION"));
        }

        // The model brings its own materials by name; the look's take their place. Its normals are kept as built
        // (sharp where the surface turns sharply) and its tangents computed as the bake computed them, so the
        // normal map fits. Nothing else of the file is wanted.
        static void ImportWith(Dictionary<string, Material> materials)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
            importer.bakeAxisConversion = true;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.optimizeMeshVertices = false;
            importer.optimizeMeshPolygons = false;
            importer.isReadable = false;
            foreach (KeyValuePair<string, Material> material in materials)
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), material.Key), material.Value);
            importer.SaveAndReimport();
        }

        // ------------------------------------------------------------------ the look and its prefab

        static DartLook EnsureLook(Dictionary<string, Material> materials)
        {
            var look = AssetDatabase.LoadAssetAtPath<DartLook>(LookPath);
            if (look != null) return look;

            look = ScriptableObject.CreateInstance<DartLook>();
            AssetDatabase.CreateAsset(look, LookPath);
            Wire(look, "hull", materials[HullName]);
            Wire(look, "sensorEye", materials[SensorEyeName]);
            Wire(look, "engineGlow", materials[EngineGlowName]);
            Wire(look, "chargeGlow", materials[ChargeGlowName]);
            Wire(look, "plume", materials[PlumeName]);
            EditorUtility.SetDirty(look);
            return look;
        }

        // The root holds the controls; the body under it rolls with the bank; the model under that lies flat on
        // the battlefield, nose along +X and top toward the camera, which is how it comes in under its root. The
        // plumes are kept unlit and no longer than their roots until the engine first draws them.
        static GameObject BuildPrefab(DartLook look)
        {
            var root = new GameObject("Dart");
            try
            {
                var body = new GameObject("Body").transform;
                body.SetParent(root.transform, false);
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath));
                model.transform.SetParent(body, false);
                model.transform.localRotation = Quaternion.identity;

                Renderer enginePlume = FindRenderer(model.transform, "Engine.Plume");
                Object[] flames = FindRenderers(model.transform, "RetroJet.L.Flame", "RetroJet.R.Flame");
                Object[] puffs = FindRenderers(model.transform, "Engine.Puff.L", "Engine.Puff.R", "RetroJet.L.Puff", "RetroJet.R.Puff");
                Shorten(enginePlume);
                foreach (Renderer plume in flames)
                    Shorten(plume);
                foreach (Renderer plume in puffs)
                    Shorten(plume);

                var closeUp = root.AddComponent<DartCloseUp>();
                Wire(closeUp, "look", look);
                Wire(closeUp, "body", body);
                Wire(closeUp, "engine", FindRenderer(model.transform, "Engine"));
                Wire(closeUp, "retroJets", FindRenderers(model.transform, "RetroJet.L", "RetroJet.R"));
                Wire(closeUp, "enginePlume", enginePlume);
                Wire(closeUp, "retroFlames", flames);
                Wire(closeUp, "puffs", puffs);
                Wire(closeUp, "mountPoints", Find(model.transform, DartLook.MountNames));
                Wire(closeUp, "muzzlePoints", Find(model.transform, DartLook.MuzzleNames));
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // A plume as the prefab keeps it: unlit, and no longer than its root.
        static void Shorten(Renderer plume)
        {
            if (plume == null) return;
            plume.enabled = false;
            plume.shadowCastingMode = ShadowCastingMode.Off;
            plume.receiveShadows = false;
            Vector3 scale = plume.transform.localScale;
            scale[DartCloseUp.PlumeAxis(plume)] = 0f;
            plume.transform.localScale = scale;
        }

        static Renderer FindRenderer(Transform model, string name)
        {
            Transform found = FindDeep(model, name);
            Renderer renderer = found != null ? found.GetComponent<Renderer>() : null;
            if (renderer == null) Debug.LogWarning("Squadra: the Dart's close-up model has no part named " + name + ".");
            return renderer;
        }

        static Object[] FindRenderers(Transform model, params string[] names)
        {
            var found = new List<Object>();
            foreach (string name in names)
            {
                Renderer renderer = FindRenderer(model, name);
                if (renderer != null) found.Add(renderer);
            }

            return found.ToArray();
        }

        static Object[] Find(Transform model, string[] names)
        {
            var found = new List<Object>();
            foreach (string name in names)
            {
                Transform point = FindDeep(model, name);
                if (point != null) found.Add(point);
                else Debug.LogWarning("Squadra: the Dart's close-up model has no point named " + name + ".");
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
