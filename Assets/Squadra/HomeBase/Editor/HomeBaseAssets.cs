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
    /// The base's assets other than its scene: the materials of the models <c>Art/HomeBase/build_base.py</c> exports
    /// and of the base's own shaders, the prefabs of the finished places and of the builder drone, and the list of places
    /// (<c>HomeBase/Places.asset</c>). What is missing is made here; what exists is left as it is, as edited in the
    /// Inspector. Only the models' import settings are set every time, since an export brings a new file.
    /// </summary>
    // Its tables never change, so there is nothing to reset between play sessions.
    [NoAutoStaticsCleanup]
    static class HomeBaseAssets
    {
        internal const string Folder = ProjectFolders.Root + "/HomeBase";
        internal const string PlacesPath = Folder + "/Places.asset";
        internal const string ModelFolder = ProjectFolders.Root + "/Visuals/Models/HomeBase";
        internal const string WheelPath = ModelFolder + "/Wheel.fbx";
        internal const string BuilderPath = PrefabFolder + "/BuilderDrone.prefab";
        const string BuilderModel = "BuilderDrone";
        const string ModelMaterialFolder = ModelFolder + "/Materials";
        const string MaterialFolder = Folder + "/Materials";
        const string PrefabFolder = Folder + "/Prefabs";
        const string LitShader = "Universal Render Pipeline/Lit";
        const string DronePath = ProjectFolders.Root + "/DodgePractice/Materials/Drone.mat";
        const string DroneTrimPath = ProjectFolders.Root + "/DodgePractice/Materials/DroneTrim.mat";

        const string TextureFolder = ModelFolder + "/Textures";
        const string HullShader = "Squadra/HomeBaseHull";
        const string HullName = "Hull";
        // The sheets of the tiling surfaces (SHEET in surfaces.py): tiles across and down.
        const int SheetColumns = 3;
        const int SheetRows = 2;

        // What moves about the base (traffic.py). Too small for baked light of their own, so they share the plain hull.
        internal static readonly string[] TrafficModels = { "Tram", "Cart", "Shuttle", "Crew" };

        // One entry of the list as it is first made. Points and views are measured from the place's dock.
        sealed class Entry
        {
            public string Id;
            public string Name;
            public int Color;
            public string Purpose;
            public string Sentence;
            public string Dock;
            public Vector3 Title;
            public Vector3 Light;
            public float Range;
            public Vector3 From;
            public Vector3 At;
            public float Margin = 0.35f;
            public bool Finished;   // its finished look exists already
            public bool Built;
            public PlaceDestination LeadsTo;
            public string Scene = string.Empty;
            public PlaceTraining Training;
        }

        static readonly Entry[] Places =
        {
            new Entry
            {
                Id = "command", Name = "Command", Color = 0x5AA9FF, Purpose = "Missions",
                Sentence = "Choose the next world to fight for and send your fleets.",
                Dock = "Command", Title = new Vector3(0f, 6.75f, 0f), Light = new Vector3(0f, 5.4f, -1.7f), Range = 9f,
                From = new Vector3(0.6f, 5.2f, -6.2f), At = new Vector3(0f, 4.9f, 0f),
                Margin = 0f, Finished = true, Built = true, LeadsTo = PlaceDestination.MissionMap,
            },
            new Entry
            {
                Id = "evasion-field", Name = "Evasion Field", Color = 0xFF94CF, Purpose = "Trains dodging",
                Sentence = "Fly a Dart through the drill and learn to slip whatever comes at you.",
                Dock = "EvasionField", Title = new Vector3(-2.0f, 1.05f, 0f), Light = new Vector3(-1.1f, 1.3f, -0.9f), Range = 5f,
                From = new Vector3(0.3f, 2.6f, -5.4f), At = new Vector3(0.1f, 2.5f, 3f),
                Finished = true, LeadsTo = PlaceDestination.Scene, Scene = SquadraDodgePracticeBuilder.ScenePath,
                Training = PlaceTraining.DodgePractice,
            },
            Site("hangar", "Hangar", 0xFFD9A0, "All upgrades", "Better weapons, health, shields and fuel tanks for your Darts.",
                "Hangar", new Vector3(-0.45f, 2.45f, 0.15f), new Vector3(0.1f, 1.6f, -1.9f), 6f, 7.5f),
            Site("flight-range", "Flight Range", 0x5EE6C1, "Trains speed", "Race a Dart through the gates and learn to fly faster.",
                "FlightRange", new Vector3(0f, 2.55f, 0.2f), new Vector3(0f, 1.8f, -0.8f), 5f, 5.5f),
            Site("gunnery-range", "Gunnery Range", 0xFFB84D, "Trains shooting accuracy", "Hit the targets from a moving Dart and learn to aim.",
                "GunneryRange", new Vector3(0.3f, 1.9f, 0.4f), new Vector3(0f, 1.4f, -0.6f), 4f, 4.8f),
            Site("shield-lab", "Shield Lab", 0xA592FF, "Trains energy shield efficiency", "Take test shots and make every charge of the shield last longer.",
                "ShieldLab", new Vector3(0f, 1.45f, 0.4f), new Vector3(0f, 1.5f, -0.6f), 5f, 5.2f),
            Site("fuel-depot", "Fuel Depot", 0x7BE37B, "Trains fuel efficiency", "Fly further on the same tank.",
                "FuelDepot", new Vector3(0.1f, 1.75f, 0.4f), new Vector3(0.2f, 1.9f, -0.7f), 5f, 5.8f),
            Site("repair-dock", "Repair Dock", 0xE9F1FF, "Trains repair efficiency", "Bring damaged Darts home and get them flying again sooner.",
                "RepairDock", new Vector3(0f, 1.75f, 0.4f), new Vector3(0f, 1.5f, -1.4f), 5f, 5.6f),
        };

        static Entry Site(string id, string name, int color, string purpose, string sentence, string dock, Vector3 title,
            Vector3 light, float range, float away)
        {
            return new Entry
            {
                Id = id,
                Name = name,
                Color = color,
                Purpose = purpose,
                Sentence = sentence,
                Dock = dock,
                Title = title,
                Light = light,
                Range = range,
                From = new Vector3(0f, away * 0.42f, -away),
                At = new Vector3(0f, 0.7f, 0f),
            };
        }

        /// <summary>Makes what is missing. Null-safe to call again; false when the exported models are not there.</summary>
        internal static bool Ensure()
        {
            foreach (string name in ModelNames())
            {
                if (File.Exists(ModelFolder + "/" + name + ".fbx")) continue;

                Debug.LogError("Squadra: the base's model " + name + ".fbx is missing. Run Art/HomeBase/build_base.py in Blender.");
                return false;
            }

            foreach (string folder in new[] { ModelMaterialFolder, MaterialFolder, PrefabFolder }) Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();

            Material hull = EnsureHull();
            var materials = new Dictionary<string, Material>();
            materials.Add("Plan", EnsureMaterial("Plan", "Squadra/HoloPlan"));
            materials.Add("PlanEdge", EnsureMaterial("PlanEdge", "Squadra/HoloPlan", made =>
            {
                made.SetFloat("_Fill", 0.6f);
                made.SetFloat("_Rim", 0f);
                made.SetFloat("_Lines", 0f);
            }));
            foreach (string name in ModelNames())
            {
                bool stands = name != BuilderModel && System.Array.IndexOf(TrafficModels, name) < 0;
                materials[HullName] = stands ? EnsureLitHull(name, hull) : hull;
                ImportWith(ModelFolder + "/" + name + ".fbx", materials, stands);
            }

            const string clouds = TextureFolder + "/Clouds.png";
            ImportMap(clouds, TextureWrapMode.Repeat, 16);
            EnsureMaterial("OrbitSky", "Squadra/OrbitSky", made => made.SetTexture("_Clouds", AssetDatabase.LoadAssetAtPath<Texture2D>(clouds)));
            EnsureMaterial("HoloGalaxy", "Squadra/HoloGalaxy");
            Material galaxyBeam = EnsureMaterial("GalaxyBeam", "Squadra/HoloBeam");
            EnsureMaterial("LaneBeam", "Squadra/HoloBeam", made => made.SetColor("_Color", Hex(0xFF94CF)));
            EnsureMaterial("MeteorRock", "Squadra/DodgeRock", made =>
            {
                made.enableInstancing = true;
                // The practice's haze starts a few units from its close camera; here the whole base is further than that.
                made.SetFloat("_HazeStart", 34f);
                made.SetFloat("_HazeEnd", 120f);
            });
            EnsureMaterial("Spark", LitShader, made =>
            {
                made.SetColor("_BaseColor", Color.black);
                made.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
                made.EnableKeyword(new LocalKeyword(made.shader, "_EMISSION"));
            });
            EnsureMaterial("PlaceMask", "Squadra/PlaceMask");
            EnsureMaterial("PlaceOutline", "Squadra/PlaceOutline");
            DartLookAsset.Ensure();
            AssetDatabase.SaveAssets();

            EnsureCommand(galaxyBeam);
            EnsureEvasionField();
            EnsureBuilder();
            EnsurePlaces();
            AssetDatabase.SaveAssets();
            return true;
        }

        /// <summary>The material of everything solid, without any model's baked light.</summary>
        internal static Material LoadHull() => AssetDatabase.LoadAssetAtPath<Material>(ModelMaterialFolder + "/" + HullName + ".mat");

        internal static GameObject LoadModel(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(ModelFolder + "/" + name + ".fbx");

        internal static Material LoadMaterial(string name) => AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/" + name + ".mat");

        static IEnumerable<string> ModelNames()
        {
            yield return "Wheel";
            yield return BuilderModel;
            foreach (string name in TrafficModels) yield return name;
            foreach (Entry place in Places)
            {
                if (place.Finished) yield return place.Dock;
                if (!place.Built) yield return SiteName(place);
            }
        }

        // The export names a place's finished model like its dock, and its building site with Site after that.
        static string SiteName(Entry place) => place.Dock + "Site";

        // ------------------------------------------------------------------ materials and models

        // The one material of everything solid: its colors, wear and glow are tuned there for the whole base.
        static Material EnsureHull()
        {
            string path = ModelMaterialFolder + "/" + HullName + ".mat";
            ImportSheet("HullShape", 8192);
            ImportSheet("HullTone", 4096);
            var hull = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (hull != null) return hull;

            hull = new Material(Shader.Find(HullShader)) { name = HullName, enableInstancing = true };
            hull.SetTexture("_HullShape", AssetDatabase.LoadAssetAtPath<Texture2DArray>(TextureFolder + "/HullShape.png"));
            hull.SetTexture("_HullTone", AssetDatabase.LoadAssetAtPath<Texture2DArray>(TextureFolder + "/HullTone.png"));
            AssetDatabase.CreateAsset(hull, path);
            return hull;
        }

        // A model's own variant of it, which changes nothing but the map of the model's baked light.
        static Material EnsureLitHull(string model, Material hull)
        {
            string map = TextureFolder + "/" + model + "Light.png";
            if (File.Exists(map)) ImportMap(map, TextureWrapMode.Clamp, 4);
            string path = ModelMaterialFolder + "/" + model + HullName + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(hull) { name = model + HullName, parent = hull };
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetTexture("_BakedLight", AssetDatabase.LoadAssetAtPath<Texture2D>(map));
            return material;
        }

        // A sheet of tiles, cut into a texture array with a tile for every surface.
        static void ImportSheet(string name, int size)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(TextureFolder + "/" + name + ".png");
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureShape = TextureImporterShape.Texture2DArray;
            settings.flipbookColumns = SheetColumns;
            settings.flipbookRows = SheetRows;
            settings.wrapMode = TextureWrapMode.Repeat;
            settings.aniso = 8;
            SaveData(importer, settings, size);
        }

        static void ImportMap(string path, TextureWrapMode wrap, int anisotropy)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.wrapMode = wrap;
            settings.aniso = anisotropy;
            SaveData(importer, settings, 4096);
        }

        // Values rather than a picture: nothing converted, nothing scaled, and compressed well.
        static void SaveData(TextureImporter importer, TextureImporterSettings settings, int size)
        {
            settings.sRGBTexture = false;
            settings.alphaSource = TextureImporterAlphaSource.FromInput;
            settings.alphaIsTransparency = false;
            settings.mipmapEnabled = true;
            settings.npotScale = TextureImporterNPOTScale.None;
            settings.filterMode = FilterMode.Trilinear;
            importer.SetTextureSettings(settings);
            importer.maxTextureSize = size;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        }

        static Material EnsureMaterial(string name, string shader, System.Action<Material> setUp = null)
        {
            Material material = LoadMaterial(name);
            if (material != null) return material;

            material = new Material(Shader.Find(shader)) { name = name };
            setUp?.Invoke(material);
            AssetDatabase.CreateAsset(material, MaterialFolder + "/" + name + ".mat");
            return material;
        }

        // The solid parts get colliders: they are what the player points at and what a highlight's outline goes round.
        static void ImportWith(string path, Dictionary<string, Material> materials, bool solid)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.bakeAxisConversion = true;   // X, Z and Y as the script lays them out, with nothing turned
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.addCollider = solid;
            foreach (KeyValuePair<string, Material> material in materials)
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), material.Key), material.Value);
            if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        }

        // ------------------------------------------------------------------ the finished places and the builder drone

        // The citadel with the hologram of a galaxy above it, thrown up by a beam from its top.
        static void EnsureCommand(Material beamMaterial)
        {
            string path = PrefabFolder + "/Command.prefab";
            if (File.Exists(path)) return;

            GameObject root = Begin("Command");
            GameObject galaxy = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(galaxy.GetComponent<Collider>());
            Adopt(root, galaxy, "Galaxy", new Vector3(0f, 5.85f, 0f), Quaternion.Euler(82f, 0f, 0f));
            galaxy.transform.localScale = Vector3.one * 5.2f;
            Plain(galaxy.GetComponent<MeshRenderer>(), LoadMaterial("HoloGalaxy"));
            galaxy.AddComponent<HoloGalaxy>();
            root.transform.GetChild(0).Find("Radar").gameObject.AddComponent<TurningDish>();
            Beam(root, "Projector", new Vector3(0f, 4.68f, 0f), beamMaterial, 0.2f, 1.6f, 1.15f, 0.3f, 0.7f);
            Finish(root, path);
        }

        // The launch platform with the two beams that mark the lane, a Dart practicing at the edge of the shower that
        // streams past behind it, and a drone outside the drones' hangar. Its look for when it opens.
        static void EnsureEvasionField()
        {
            string path = PrefabFolder + "/EvasionField.prefab";
            if (File.Exists(path)) return;

            GameObject root = Begin("EvasionField");
            Material lane = LoadMaterial("LaneBeam");
            Beam(root, "Lane Beam Left", new Vector3(-0.42f, 0.5f, 0.35f), lane, 0.07f, 0.42f, 2.1f, 0.35f, 1.1f);
            Beam(root, "Lane Beam Right", new Vector3(0.42f, 0.5f, 0.35f), lane, 0.07f, 0.42f, 2.1f, 0.35f, 1.1f);

            var dart = new GameObject("Practice Dart");
            Adopt(root, dart, dart.name, new Vector3(0f, 3.3f, 1.4f), Quaternion.Euler(-6f, 20f, 0f));
            Wire(dart.AddComponent<ShowerDart>(), "dartModel", AssetDatabase.LoadAssetAtPath<GameObject>(DartLookAsset.PrefabPath));

            var drone = new GameObject("Drone");
            Adopt(root, drone, drone.name, new Vector3(-3.6f, 1.0f, -1.1f), Quaternion.Euler(0f, 160f, 0f));
            drone.transform.localScale = Vector3.one * 0.42f;
            var standIn = drone.AddComponent<DroneStandIn>();
            Wire(standIn, "hullMaterial", AssetDatabase.LoadAssetAtPath<Material>(DronePath));
            Wire(standIn, "trimMaterial", AssetDatabase.LoadAssetAtPath<Material>(DroneTrimPath));
            Finish(root, path);
        }

        // The drone that puts the building sites together, with the part it carries and the spark of its weld.
        static void EnsureBuilder()
        {
            if (File.Exists(BuilderPath)) return;

            GameObject root = Begin(BuilderModel);
            Transform model = root.transform.GetChild(0);
            GameObject spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(spark.GetComponent<Collider>());
            Adopt(root, spark, "Spark", new Vector3(0f, -0.03f, 0.28f), Quaternion.identity);
            spark.transform.localScale = Vector3.one * 0.05f;
            Plain(spark.GetComponent<MeshRenderer>(), LoadMaterial("Spark"));
            var drone = root.AddComponent<BuilderDrone>();
            Wire(drone, "part", model.Find("Part"));
            Wire(drone, "spark", spark.GetComponent<MeshRenderer>());
            Finish(root, BuilderPath);
        }

        // A prefab round the exported model, which stays linked to its file.
        static GameObject Begin(string name)
        {
            var root = new GameObject(name);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelFolder + "/" + name + ".fbx"));
            model.transform.SetParent(root.transform, false);
            return root;
        }

        static void Finish(GameObject root, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        static void Adopt(GameObject root, GameObject child, string name, Vector3 position, Quaternion rotation)
        {
            child.name = name;
            child.transform.SetParent(root.transform, false);
            child.transform.SetLocalPositionAndRotation(position, rotation);
        }

        static void Beam(GameObject root, string name, Vector3 foot, Material material, float footRadius, float endRadius,
            float length, float brightness, float highlighted)
        {
            var go = new GameObject(name);
            Adopt(root, go, name, foot, Quaternion.identity);
            var beam = go.AddComponent<LightBeam>();
            Plain(go.GetComponent<MeshRenderer>(), material);
            WireFloat(beam, "footRadius", footRadius);
            WireFloat(beam, "endRadius", endRadius);
            WireFloat(beam, "length", length);
            WireFloat(beam, "brightness", brightness);
            WireFloat(beam, "brightnessHighlighted", highlighted);
        }

        static void Plain(MeshRenderer renderer, Material material)
        {
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        // ------------------------------------------------------------------ the list of places

        static void EnsurePlaces()
        {
            if (AssetDatabase.LoadAssetAtPath<HomePlaces>(PlacesPath) != null) return;

            var places = ScriptableObject.CreateInstance<HomePlaces>();
            AssetDatabase.CreateAsset(places, PlacesPath);
            var serialized = new SerializedObject(places);
            SerializedProperty list = Property(serialized, "places");
            list.arraySize = Places.Length;
            for (int i = 0; i < Places.Length; i++) Fill(list.GetArrayElementAtIndex(i), Places[i]);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(places);
        }

        static void Fill(SerializedProperty place, Entry entry)
        {
            Of("id").stringValue = entry.Id;
            Of("name").stringValue = entry.Name;
            Of("color").colorValue = Hex(entry.Color);
            Of("purpose").stringValue = entry.Purpose;
            Of("sentence").stringValue = entry.Sentence;
            Of("dock").stringValue = entry.Dock;
            Of("titlePoint").vector3Value = entry.Title;
            Of("lightPoint").vector3Value = entry.Light;
            Of("lightRange").floatValue = entry.Range;
            Of("pointMargin").floatValue = entry.Margin;
            Of("viewFrom").vector3Value = entry.From;
            Of("viewAt").vector3Value = entry.At;
            Of("finishedModel").objectReferenceValue =
                entry.Finished ? AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/" + entry.Dock + ".prefab") : null;
            Of("siteModel").objectReferenceValue =
                entry.Built ? null : AssetDatabase.LoadAssetAtPath<GameObject>(ModelFolder + "/" + SiteName(entry) + ".fbx");
            Of("built").boolValue = entry.Built;
            Of("leadsTo").intValue = (int)entry.LeadsTo;
            Of("scenePath").stringValue = entry.Scene;
            Of("training").intValue = (int)entry.Training;

            SerializedProperty Of(string field) => place.FindPropertyRelative(field)
                ?? throw new System.InvalidOperationException("HomePlace has no field " + field);
        }

        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
