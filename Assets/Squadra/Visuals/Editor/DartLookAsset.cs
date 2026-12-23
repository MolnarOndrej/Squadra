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
    /// edited in the Inspector. A prefab or look made before the model had its positioning thrusters gets them,
    /// the prefab updated where it stands, so what refers to it keeps doing so, a look made before the exhaust's
    /// particles gets their material, and a hull material made before the panel lines gets their texture.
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
        const string PanelLinesName = "DartPanelLines";
        const string PanelLinesProperty = "_PanelLines";
        const string HullShader = "Squadra/DartHull";
        const string PlumeShader = "Squadra/DartPlume";
        const string LitShader = "Universal Render Pipeline/Lit";

        // The export's materials by name (export_materials in build_dart.py).
        const string HullName = "DartHull";
        const string SensorEyeName = "DartSensorEye";
        const string EngineGlowName = "DartEngineGlow";
        const string ChargeGlowName = "DartChargeGlow";
        const string PlumeName = "DartPlume";
        const string ThrusterGlowTopName = "DartThrusterGlowTop";
        const string ThrusterGlowUnderName = "DartThrusterGlowUnder";
        const string ThrusterVanesTopName = "DartThrusterVanesTop";
        const string ThrusterVanesUnderName = "DartThrusterVanesUnder";

        // The exhaust's particles and the main engine's flame, made here rather than exported.
        const string ExhaustName = "DartExhaust";
        const string FlameName = "DartFlame";
        const string FlameShader = "Squadra/DartFlame";

        // The positioning thrusters (the close-up's order: the left wing's, the right wing's, the spine's), and
        // each one's jets, up then down.
        static readonly string[] ThrusterNames = { "Thruster.Wing.L", "Thruster.Wing.R", "Thruster.Spine" };
        static readonly string[] JetNames =
        {
            "Thruster.Wing.L.Jet.Up", "Thruster.Wing.L.Jet.Down", "Thruster.Wing.R.Jet.Up", "Thruster.Wing.R.Jet.Down",
            "Thruster.Spine.Jet.Up", "Thruster.Spine.Jet.Down",
        };

        // The glows, lit in URP: base color, metallic, smoothness, and the glow's color and brightness. The
        // charge glow's brightness comes from the look at runtime. The engine glow's base is the nozzles' dark
        // inside, which is what shows while it is off, as in a retro jet's throat when the jet isn't firing. The
        // thrusters' light rings glow faintly at rest, which their own glow sets, and their vanes are bare metal;
        // firing, both burn in the owner's color at the look's brightness. The engine glow is a cool white and not
        // so bright that the bloom spreads it over the whole bell: seen from behind, it is the hot centre of the
        // nozzle, and the bell glowing round it shows.
        static readonly (string name, int color, float metallic, float smoothness, int glow, float intensity)[] Glows =
        {
            (SensorEyeName, 0x7FEFFF, 0f, 0.7f, 0x5CE6FF, 3f),
            (EngineGlowName, 0x1C1D22, 0f, 0.6f, 0xD8E6FF, 1f),
            (ChargeGlowName, 0xB07848, 0.9f, 0.65f, 0x000000, 0f),
            (ThrusterGlowTopName, 0x1C1D22, 0f, 0.6f, 0x5CE6FF, 1f),
            (ThrusterGlowUnderName, 0x1C1D22, 0f, 0.6f, 0x5CE6FF, 1f),
            (ThrusterVanesTopName, 0x5A6068, 0.65f, 0.58f, 0x000000, 0f),
            (ThrusterVanesUnderName, 0x5A6068, 0.65f, 0.58f, 0x000000, 0f),
        };

        /// <summary>
        /// The shipped look's close-up prefab, made with the look, its materials and the model's import settings
        /// when missing, or null when the exported model is not there (run <c>Art/Darts/build_dart.py</c>). Call it
        /// after any new scene has been opened: a reference taken before goes stale.
        /// </summary>
        public static GameObject Ensure()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab != null && Complete(prefab))
            {
                DartLook complete = prefab.GetComponent<DartCloseUp>().Look;
                AddExhaust(complete);
                AddGasMaterials(complete);
                AddPanelLines(complete.Hull);
                return prefab;
            }

            if (AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath) == null)
            {
                Debug.LogError("Squadra: the Dart's close-up model " + ModelPath + " is missing. Export it with Art/Darts/build_dart.py.");
                return prefab;
            }

            Dictionary<string, Material> materials = EnsureMaterials();
            ImportWith(materials);
            DartLook look = EnsureLook(materials);
            if (prefab == null)
            {
                prefab = BuildPrefab(look);
                Wire(look, "closeUpModel", prefab);
            }
            else
            {
                AddThrusters();
            }

            EditorUtility.SetDirty(look);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        }

        // Whether the prefab and its look have everything made here: the last to come were the thrusters.
        static bool Complete(GameObject prefab)
        {
            var closeUp = prefab.GetComponent<DartCloseUp>();
            DartLook look = closeUp != null ? closeUp.Look : null;
            if (look == null || look.ThrusterGlowTop == null || look.ThrusterGlowUnder == null
                || look.ThrusterVanesTop == null || look.ThrusterVanesUnder == null)
                return false;

            return new SerializedObject(closeUp).FindProperty("thrusters").arraySize == ThrusterNames.Length;
        }

        // ------------------------------------------------------------------ materials

        static Dictionary<string, Material> EnsureMaterials()
        {
            Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.Refresh();
            Texture2D baseMap = EnsureTexture("DartBaseColor", TextureImporterType.Default, true);
            Texture2D mask = EnsureTexture("DartMask", TextureImporterType.Default, false);
            Texture2D finish = EnsureTexture("DartFinish", TextureImporterType.Default, false);

            var materials = new Dictionary<string, Material>
            {
                [HullName] = EnsureMaterial(HullName, HullShader, material =>
                {
                    material.SetTexture("_BaseMap", baseMap);
                    material.SetTexture("_MetallicGlossMap", mask);
                    material.SetTexture("_OcclusionMap", mask);
                }),
                [PlumeName] = EnsureMaterial(PlumeName, PlumeShader, null),
            };
            // A hull made before the finish gets its map beside the others.
            Material hull = materials[HullName];
            if (hull.GetTexture("_FinishMap") == null && finish != null)
            {
                hull.SetTexture("_FinishMap", finish);
                EditorUtility.SetDirty(hull);
            }
            AddPanelLines(hull);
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

        // The base color is sRGB; the mask and the finish are data. The maps are TextureSize square, as baked.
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

        // The panel lines and screw heads (Art/Darts/panel_lines.py), which came after the other maps: a hull
        // material without them gets them. Two channels and uncompressed, since a block compression's steps would
        // bend the lines' edges; clamped at its borders; kept at its own size, which is not a power of two; and
        // without mipmaps: read from the full texture, a distance is exact where a pixel reads it and the shader
        // finds the pixel's share of the line from it, where a mipmap's averaged distances would thin the lines far
        // off.
        static void AddPanelLines(Material hull)
        {
            if (hull == null || hull.GetTexture(PanelLinesProperty) != null) return;

            string path = TextureFolder + "/" + PanelLinesName + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null)
            {
                Debug.LogError("Squadra: the Dart's panel lines " + path + " are missing. Write them with Art/Darts/panel_lines.py.");
                return;
            }

            // Two channels of distances, the lines' (r) and the screw heads' (g): data, read exactly.
            importer.textureType = TextureImporterType.Default;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.sRGBTexture = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = TextureSize;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            TextureImporterPlatformSettings platform = importer.GetDefaultPlatformTextureSettings();
            platform.format = TextureImporterFormat.RG16;
            importer.SetPlatformTextureSettings(platform);
            importer.SaveAndReimport();

            hull.SetTexture(PanelLinesProperty, AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            EditorUtility.SetDirty(hull);
            AssetDatabase.SaveAssets();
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
        // (sharp where the surface turns sharply) and its tangents computed as the bake computes them. Nothing else
        // of the file is wanted.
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
            if (look != null)
            {
                AddThrusterMaterials(look, materials);
                AddExhaust(look);
                AddGasMaterials(look);
                return look;
            }

            look = ScriptableObject.CreateInstance<DartLook>();
            AssetDatabase.CreateAsset(look, LookPath);
            Wire(look, "hull", materials[HullName]);
            Wire(look, "sensorEye", materials[SensorEyeName]);
            Wire(look, "engineGlow", materials[EngineGlowName]);
            Wire(look, "chargeGlow", materials[ChargeGlowName]);
            Wire(look, "plume", materials[PlumeName]);
            AddThrusterMaterials(look, materials);
            AddExhaust(look);
            AddGasMaterials(look);
            EditorUtility.SetDirty(look);
            return look;
        }

        // A look made before the positioning thrusters gets their materials; what it holds already stays.
        static void AddThrusterMaterials(DartLook look, Dictionary<string, Material> materials)
        {
            if (look.ThrusterGlowTop == null) Wire(look, "thrusterGlowTop", materials[ThrusterGlowTopName]);
            if (look.ThrusterGlowUnder == null) Wire(look, "thrusterGlowUnder", materials[ThrusterGlowUnderName]);
            if (look.ThrusterVanesTop == null) Wire(look, "thrusterVanesTop", materials[ThrusterVanesTopName]);
            if (look.ThrusterVanesUnder == null) Wire(look, "thrusterVanesUnder", materials[ThrusterVanesUnderName]);
        }

        // A look made before the exhaust's particles gets their material, made when missing; a look that has one
        // keeps it.
        static void AddExhaust(DartLook look)
        {
            if (look == null || look.Exhaust != null) return;

            string path = MaterialFolder + "/" + ExhaustName + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = GlowParticleMaterial.Make(ExhaustName);
                AssetDatabase.CreateAsset(material, path);
            }

            Wire(look, "exhaust", material);
            EditorUtility.SetDirty(look);
            AssetDatabase.SaveAssets();
        }

        // A look built with the earlier cones keeps its tuning and gains the missing volumes.
        static void AddGasMaterials(DartLook look)
        {
            if (look == null || (look.EngineFlame != null && look.PositioningJet != null)) return;

            if (look.EngineFlame == null)
                Wire(look, "engineFlame", EnsureMaterial(FlameName, FlameShader, null));
            if (look.PositioningJet == null)
                Wire(look, "positioningJet", EnsureMaterial("DartJet", "Squadra/DartJet", null));
            EditorUtility.SetDirty(look);
            AssetDatabase.SaveAssets();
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

                Object[] flames = FindRenderers(model.transform, "RetroJet.L.Flame", "RetroJet.R.Flame");
                Object[] puffs = FindRenderers(model.transform, "Engine.Puff.L", "Engine.Puff.R", "RetroJet.L.Puff", "RetroJet.R.Puff");
                // The exported cone the engine burned as before its flame was a volume (EngineFlame): never drawn.
                Shorten(FindRenderer(model.transform, "Engine.Plume"));
                foreach (Renderer plume in flames)
                    Shorten(plume);
                foreach (Renderer plume in puffs)
                    Shorten(plume);

                var closeUp = root.AddComponent<DartCloseUp>();
                Wire(closeUp, "look", look);
                Wire(closeUp, "body", body);
                Wire(closeUp, "engine", FindRenderer(model.transform, "Engine"));
                Wire(closeUp, "retroJets", FindRenderers(model.transform, "RetroJet.L", "RetroJet.R"));
                Wire(closeUp, "retroFlames", flames);
                Wire(closeUp, "puffs", puffs);
                Wire(closeUp, "mountPoints", Find(model.transform, DartLook.MountNames));
                Wire(closeUp, "muzzlePoints", Find(model.transform, DartLook.MuzzleNames));
                WireThrusters(closeUp, model.transform);
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // The prefab as it stands, edited in place so every reference to it and its parts holds: the model in it
        // follows the reimported file, and the close-up's controls are wired to the thrusters and the mount points
        // that came with them.
        static void AddThrusters()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var closeUp = root.GetComponent<DartCloseUp>();
                Wire(closeUp, "mountPoints", Find(root.transform, DartLook.MountNames));
                WireThrusters(closeUp, root.transform);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // The positioning thrusters, their jets, kept unlit and no longer than their roots as the plumes are, and
        // the centre of mass they push about.
        static void WireThrusters(DartCloseUp closeUp, Transform model)
        {
            Object[] jets = FindRenderers(model, JetNames);
            foreach (Renderer jet in jets)
                Shorten(jet);

            Wire(closeUp, "thrusters", FindRenderers(model, ThrusterNames));
            Wire(closeUp, "thrusterJets", jets);
            Object[] centre = Find(model, new[] { "CentreOfMass" });
            Wire(closeUp, "centreOfMass", centre.Length > 0 ? centre[0] : null);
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
