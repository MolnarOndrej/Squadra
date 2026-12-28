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
    /// and of the base's own shaders, the prefabs of the finished places and of the builder drone, the list of places
    /// (<c>HomeBase/Places.asset</c>) and how they are lit (<c>HomeBase/PlaceSiteStyle.asset</c>). What is missing is
    /// made here; what exists is left as it is, as edited in the Inspector. Only the models' import settings are set
    /// every time, since an export brings a new file.
    /// </summary>
    // Its tables never change, so there is nothing to reset between play sessions.
    [NoAutoStaticsCleanup]
    static class HomeBaseAssets
    {
        internal const string Folder = ProjectFolders.Root + "/HomeBase";
        internal const string PlacesPath = Folder + "/Places.asset";
        internal const string StylePath = Folder + "/PlaceSiteStyle.asset";
        internal const string ModelFolder = ProjectFolders.Root + "/Visuals/Models/HomeBase";
        internal const string WheelPath = ModelFolder + "/Wheel.fbx";
        internal const string BuilderPath = PrefabFolder + "/BuilderDrone.prefab";
        internal const string BuilderModel = "BuilderDrone";
        const string ModelMaterialFolder = ModelFolder + "/Materials";
        const string MaterialFolder = Folder + "/Materials";
        const string PrefabFolder = Folder + "/Prefabs";
        const string DronePath = ProjectFolders.Root + "/DodgePractice/Materials/Drone.mat";
        const string DroneTrimPath = ProjectFolders.Root + "/DodgePractice/Materials/DroneTrim.mat";

        const string TextureFolder = ModelFolder + "/Textures";
        const string HullShader = "Squadra/HomeBaseHull";
        const string HullName = "Hull";
        // The sheets of the tiling surfaces (SHEET in surfaces.py): tiles across and down.
        const int SheetColumns = 3;
        const int SheetRows = 2;

        // What moves about the base (traffic.py, and the container of places.py). Too small for baked light of their own, so
        // they share the plain hull.
        internal static readonly string[] TrafficModels = { "Tram", "Cart", "Shuttle", "Crew", "Container" };

        // One entry of the list as it is first made. Points and views are measured from the place's dock.
        sealed class Entry
        {
            public string Id;
            public string Name;
            public int Color;
            public PlaceSignKind Emblem;
            public string Purpose;
            public string Sentence;
            public string Dock;
            public Vector3 Title;
            public Color32 Shade;
            public Vector2 ShadeReach = new Vector2(96f, 44f);
            public Vector3 Light;
            public float Range;
            public Vector3 From;
            public Vector3 At;
            public float Margin = 0.35f;
            public Pulse Pulse;
            public bool Finished;   // its finished look exists already
            public bool Built;
            public PlaceDestination LeadsTo;
            public string Scene = string.Empty;
            public PlaceTraining Training;
        }

        // The light that runs through a place: PlacePulse as it is first set.
        sealed class Pulse
        {
            public Vector3[] From;
            public Vector3 Axes = Vector3.one;
            public float Speed;
            public float Reach;
            public float Every;
            public int Burst = 1;
            public float Trail;
            public float Waves;
            public float Strength = 1f;
        }

        // As Places.asset stands. A value changed there belongs here too, or a list made anew would bring the old one back.
        static readonly Entry[] Places =
        {
            new Entry
            {
                Id = "command", Name = "Command", Color = 0x5AA9FF, Purpose = "Missions",
                Sentence = "Choose the next world to fight for and send your fleets.",
                Emblem = PlaceSignKind.CrownedStar, Shade = new Color32(5, 5, 11, 153),
                Dock = "Command", Title = new Vector3(0f, 6.45f, 0f),
                Light = new Vector3(0f, 5.4f, -1.7f), Range = 9f,
                From = new Vector3(0.5f, 4.68f, -4.6f), At = new Vector3(0f, 4.95f, 0f),
                Pulse = new Pulse
                {
                    Axes = new Vector3(0f, 1f, 0f), Speed = 1.5f, Reach = 7f, Every = 8f, Trail = 0.55f,
                    From = new[] { new Vector3(0f, -0.3f, 0f) },
                },
                Margin = 0f, Finished = true, Built = true, LeadsTo = PlaceDestination.MissionMap,
            },
            new Entry
            {
                Id = "evasion-field", Name = "Evasion Field", Color = 0xFF94CF, Purpose = "Dodging training",
                Sentence = "Fly a Dart through the drill and learn to slip whatever comes at you.",
                Emblem = PlaceSignKind.Slip, Shade = new Color32(8, 6, 8, 235), ShadeReach = new Vector2(104f, 48f),
                Dock = "EvasionField", Title = new Vector3(0.42f, 1.8f, 0.35f),
                Light = new Vector3(-1.1f, 1.3f, -0.9f), Range = 5f,
                From = new Vector3(-0.2f, 2.5f, -5.6f), At = new Vector3(-1.5f, 1f, 0f),
                Pulse = new Pulse
                {
                    Speed = 2f, Reach = 1.7f, Every = 3f, Burst = 2, Trail = 0.2f,
                    From = new[] { new Vector3(-0.42f, 0.5f, 0.35f), new Vector3(0.42f, 0.5f, 0.35f) },
                },
                Finished = true, LeadsTo = PlaceDestination.Scene,
                Scene = SquadraDodgePracticeBuilder.ScenePath, Training = PlaceTraining.DodgePractice,
            },
            new Entry
            {
                Id = "hangar", Name = "Hangar", Color = 0xFFD9A0, Purpose = "Dart upgrades",
                Sentence = "Better weapons, health, shields and fuel tanks for your Darts.",
                Emblem = PlaceSignKind.Hangar, Shade = new Color32(22, 16, 15, 214),
                Dock = "Hangar", Title = new Vector3(-0.2f, 2.1f, 1.88f),
                Light = new Vector3(0.1f, 1.6f, -1.9f), Range = 6f,
                From = new Vector3(0f, 3.15f, -7.2f), At = new Vector3(-0.15f, 0.75f, 0f),
                Pulse = new Pulse
                {
                    Speed = 1.1f, Reach = 3.4f, Every = 4.6f, Trail = 0.45f, Strength = 1.4f,
                    From = new[] { new Vector3(0.15f, 0.15f, -1f) },
                },
            },
            new Entry
            {
                Id = "flight-range", Name = "Flight Range", Color = 0x5EE6C1, Purpose = "Speed training",
                Sentence = "Race a Dart through the gates and learn to fly faster.",
                Emblem = PlaceSignKind.Gates, Shade = new Color32(108, 60, 30, 238), ShadeReach = new Vector2(200f, 18f),
                Dock = "FlightRange", Title = new Vector3(-0.2f, 2.17f, 0.19f),
                Light = new Vector3(0f, 1.8f, -0.8f), Range = 5f,
                From = new Vector3(-1.2f, 1.45f, -6.2f), At = new Vector3(-0.7f, 1.3f, 0f),
                Pulse = new Pulse
                {
                    Speed = 1.9f, Reach = 2.4f, Every = 2.6f, Trail = 0.45f, Strength = 1.3f,
                    From = new[] { new Vector3(0f, 0.24f, 0.2f) },
                },
            },
            new Entry
            {
                Id = "gunnery-range", Name = "Gunnery Range", Color = 0xFFB84D, Purpose = "Aim training",
                Sentence = "Hit the targets from a moving Dart and learn to aim.",
                Emblem = PlaceSignKind.Target, Shade = new Color32(5, 5, 11, 70),
                Dock = "GunneryRange", Title = new Vector3(-0.05f, 1.02f, 0.03f),
                Light = new Vector3(0f, 1.4f, -0.6f), Range = 4f,
                From = new Vector3(0.4f, 2f, -5.6f), At = new Vector3(0.85f, 0.75f, 0f),
                Pulse = new Pulse
                {
                    Speed = 4f, Reach = 1.9f, Every = 3.2f, Burst = 3, Trail = 0.25f,
                    From = new[] { new Vector3(0.92f, 0.6f, 0.12f) },
                },
            },
            new Entry
            {
                Id = "shield-lab", Name = "Shield Lab", Color = 0xA592FF, Purpose = "Shield training",
                Sentence = "Take test shots and make every charge of the shield last longer.",
                Emblem = PlaceSignKind.Dome, Shade = new Color32(22, 16, 15, 204),
                Dock = "ShieldLab", Title = new Vector3(0.1f, 1f, 0.2f),
                Light = new Vector3(0f, 1.5f, -0.6f), Range = 5f,
                From = new Vector3(0f, 2.184f, -5.2f), At = new Vector3(0f, 0.7f, 0f),
                Pulse = new Pulse
                {
                    Speed = 0.7f, Reach = 1.5f, Every = 3f, Trail = 0.4f, Waves = 5f,
                    From = new[]
                    {
                        new Vector3(-0.46f, 0.64f, -0.57f), new Vector3(0.51f, 0.55f, -0.62f),
                        new Vector3(0.09f, 0.88f, -0.46f), new Vector3(-0.66f, 0.37f, -0.57f),
                    },
                },
            },
            new Entry
            {
                Id = "fuel-depot", Name = "Fuel Depot", Color = 0x7BE37B, Purpose = "Fuel training",
                Sentence = "Fly further on the same tank.",
                Emblem = PlaceSignKind.Drop, Shade = new Color32(10, 7, 8, 150),
                Dock = "FuelDepot", Title = new Vector3(0.89f, 1.4f, 0.27f),
                Light = new Vector3(0.2f, 1.9f, -0.7f), Range = 5f,
                From = new Vector3(0f, 2.436f, -5.8f), At = new Vector3(0f, 0.7f, 0f),
                Pulse = new Pulse
                {
                    Axes = new Vector3(0f, 1f, 0f), Speed = 0.4f, Reach = 1.8f, Every = 6f, Trail = 4f, Strength = 0.45f,
                    From = new[] { new Vector3(0f, 0.2f, 0f) },
                },
            },
            new Entry
            {
                Id = "repair-dock", Name = "Repair Dock", Color = 0xE9F1FF, Purpose = "Repair training",
                Sentence = "Bring damaged Darts home and get them flying again sooner.",
                Emblem = PlaceSignKind.Wrench, Shade = new Color32(62, 35, 24, 205), ShadeReach = new Vector2(170f, 44f),
                Dock = "RepairDock", Title = new Vector3(-0.1f, 1.44f, 0.62f),
                Light = new Vector3(0f, 1.5f, -1.4f), Range = 5f,
                From = new Vector3(0f, 2.352f, -5.6f), At = new Vector3(0f, 0.7f, 0f),
                Pulse = new Pulse
                {
                    Axes = new Vector3(1f, 0f, 0f), Speed = 0.9f, Reach = 3.2f, Every = 4.2f, Trail = 0.18f, Strength = 1.3f,
                    From = new[] { new Vector3(-1.6f, 0.6f, 0.25f), new Vector3(1.6f, 0.6f, 0.25f) },
                },
            },
        };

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
            materials.Add("Plan", EnsureMaterial("Plan"));
            materials.Add("PlanEdge", EnsureMaterial("PlanEdge"));
            foreach (string name in ModelNames())
            {
                bool stands = name != BuilderModel && System.Array.IndexOf(TrafficModels, name) < 0;
                materials[HullName] = stands ? EnsureLitHull(name, hull) : hull;
                ImportWith(ModelFolder + "/" + name + ".fbx", materials, stands);
            }

            ImportWeather("Clouds");
            ImportWeather("Storm");
            ImportWeather("CloudsFine");
            foreach (string name in new[] { "OrbitSky", "HoloGalaxy", "GalaxyBeam", "LaneBeam", "MeteorRock", "Spark", "WeldSeam", "StarDust", "RoadLight", "PlaceMask", "PlaceOutline" })
                EnsureMaterial(name);
            DartLookAsset.Ensure();
            SquadronDartAsset.Ensure();
            AssetDatabase.SaveAssets();

            EnsurePrefab("Command", MakeCommand);
            EnsurePrefab("EvasionField", MakeEvasionField);
            EnsurePrefab(BuilderModel, MakeBuilder);
            EnsurePlaces();
            EnsureStyle();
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

            hull = MakeHull();
            AssetDatabase.CreateAsset(hull, path);
            return hull;
        }

        static Material MakeHull()
        {
            var hull = new Material(Shader.Find(HullShader)) { name = HullName, enableInstancing = true };
            hull.SetTexture("_HullShape", AssetDatabase.LoadAssetAtPath<Texture2DArray>(TextureFolder + "/HullShape.png"));
            hull.SetTexture("_HullTone", AssetDatabase.LoadAssetAtPath<Texture2DArray>(TextureFolder + "/HullTone.png"));
            return hull;
        }

        // A model's own variant of it, with the map of the model's baked light.
        static Material EnsureLitHull(string model, Material hull)
        {
            string map = TextureFolder + "/" + model + "Light.png";
            if (File.Exists(map)) ImportMap(map, TextureWrapMode.Clamp, 4);
            string path = ModelMaterialFolder + "/" + model + HullName + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = MakeLitHull(model, hull);
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetTexture("_BakedLight", AssetDatabase.LoadAssetAtPath<Texture2D>(map));
            return material;
        }

        static Material MakeLitHull(string model, Material hull)
        {
            var material = new Material(hull) { name = model + HullName, parent = hull };
            // The citadel is by far the largest surface in sight, where panels of different shades would look like a checkerboard.
            if (model == "Command") material.SetFloat("_PanelContrast", 0.28f);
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

        // A picture of the planet's weather. The project is a 2D one, where Unity takes each new picture for a sheet of
        // sprites and looks for them in the clouds.
        static void ImportWeather(string name)
        {
            string path = TextureFolder + "/" + name + ".png";
            ((TextureImporter)AssetImporter.GetAtPath(path)).textureType = TextureImporterType.Default;
            ImportMap(path, TextureWrapMode.Repeat, 16);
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

        static Material EnsureMaterial(string name)
        {
            Material material = LoadMaterial(name);
            if (material != null) return material;

            material = MakeMaterial(name);
            AssetDatabase.CreateAsset(material, MaterialFolder + "/" + name + ".mat");
            return material;
        }

        // The base's own materials as they are first made: what differs from their shader's defaults. As with the list of
        // places, a value changed in the material belongs here too.
        static Material MakeMaterial(string name)
        {
            Material made;
            switch (name)
            {
                case "Plan":
                    return Made("Squadra/HoloPlan");
                case "PlanEdge":
                    made = Made("Squadra/HoloPlan");
                    made.SetFloat("_Fill", 0.6f);
                    made.SetFloat("_Rim", 0f);
                    made.SetFloat("_Lines", 0f);
                    made.SetFloat("_Pulse", 2.2f);
                    made.SetFloat("_Cover", 0.6f);
                    return made;
                case "OrbitSky":
                    made = Made("Squadra/OrbitSky");
                    foreach (string map in new[] { "Clouds", "Storm", "CloudsFine" })
                        made.SetTexture("_" + map, AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "/" + map + ".png"));
                    return made;
                case "HoloGalaxy":
                    return Made("Squadra/HoloGalaxy");
                case "GalaxyBeam":
                    return Made("Squadra/HoloBeam");
                case "LaneBeam":
                    made = Made("Squadra/HoloBeam");
                    made.SetColor("_Color", Hex(0xFF94CF));
                    return made;
                case "MeteorRock":
                    made = Made("Squadra/DodgeRock");
                    made.enableInstancing = true;
                    // The practice's haze starts a few units from its close camera; here the whole base is further than that.
                    made.SetFloat("_HazeStart", 34f);
                    made.SetFloat("_HazeEnd", 120f);
                    // And its cold rim, meant for a dark backdrop, would outshine the warm star here.
                    made.SetColor("_RimColor", new Color(0.035f, 0.055f, 0.095f));
                    made.SetFloat("_RimPower", 4f);
                    return made;
                case "Spark":
                    return Made("Squadra/WeldSpark");
                case "WeldSeam":
                    return Made("Squadra/WeldSeam");
                case "StarDust":
                    return Made("Squadra/StarDust");
                case "RoadLight":
                    return Made("Squadra/RoadLight");
                case "PlaceMask":
                    return Made("Squadra/PlaceMask");
                case "PlaceOutline":
                    return Made("Squadra/PlaceOutline");
                default:
                    throw new System.ArgumentException("The base has no material " + name, nameof(name));
            }

            Material Made(string shader) => new Material(Shader.Find(shader)) { name = name };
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

        static void EnsurePrefab(string name, System.Func<GameObject> make)
        {
            string path = PrefabFolder + "/" + name + ".prefab";
            if (File.Exists(path)) return;

            GameObject root = make();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        // The citadel with the hologram of a galaxy above it, thrown up by a beam from its top.
        static GameObject MakeCommand()
        {
            GameObject root = Begin("Command");
            GameObject galaxy = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(galaxy.GetComponent<Collider>());
            Adopt(root, galaxy, "Galaxy", new Vector3(0f, 5.85f, 0f), Quaternion.Euler(82f, 0f, 0f));
            galaxy.transform.localScale = Vector3.one * 5.2f;
            Plain(galaxy.GetComponent<MeshRenderer>(), LoadMaterial("HoloGalaxy"));
            galaxy.AddComponent<HoloGalaxy>();
            root.transform.GetChild(0).Find("Radar").gameObject.AddComponent<TurningDish>();
            Beam(root, "Projector", new Vector3(0f, 4.68f, 0f), LoadMaterial("GalaxyBeam"), 0.2f, 1.6f, 1.15f, 0.3f, 0.7f);
            Wire(galaxy.GetComponent<HoloGalaxy>(), "beam", root.transform.Find("Projector").GetComponent<LightBeam>());
            Wire(root.AddComponent<WarRoom>(), "galaxy", LoadMaterial("HoloGalaxy"));
            return root;
        }

        // The launch platform with the two beams that mark the lane, a Dart practicing at the edge of the shower that
        // streams past behind it, and a drone outside the drones' hangar. Its look for when it opens.
        static GameObject MakeEvasionField()
        {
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
            return root;
        }

        // The drone that puts the building sites together, with the part it carries and the spark of its weld.
        static GameObject MakeBuilder()
        {
            GameObject root = Begin(BuilderModel);
            Transform model = root.transform.GetChild(0);
            GameObject spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(spark.GetComponent<Collider>());
            Adopt(root, spark, "Spark", new Vector3(0f, -0.03f, 0.28f), Quaternion.identity);
            spark.transform.localScale = Vector3.one * 0.05f;
            Plain(spark.GetComponent<MeshRenderer>(), LoadMaterial("Spark"));
            spark.AddComponent<WeldSpark>();
            var drone = root.AddComponent<BuilderDrone>();
            Wire(drone, "part", model.Find("Part"));
            Wire(drone, "spark", spark.GetComponent<MeshRenderer>());
            Wire(drone, "hotSeam", LoadMaterial("WeldSeam"));
            return root;
        }

        // A prefab round the exported model, which stays linked to its file.
        static GameObject Begin(string name)
        {
            var root = new GameObject(name);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelFolder + "/" + name + ".fbx"));
            model.transform.SetParent(root.transform, false);
            return root;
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

            AssetDatabase.CreateAsset(MakePlaces(), PlacesPath);
        }

        // Its values stay as they are tuned; what it is drawn with is set every time.
        static void EnsureStyle()
        {
            var style = AssetDatabase.LoadAssetAtPath<PlaceSiteStyle>(StylePath);
            if (style == null)
            {
                style = ScriptableObject.CreateInstance<PlaceSiteStyle>();
                AssetDatabase.CreateAsset(style, StylePath);
            }

            Wire(style, "plan", LoadMaterial("Plan"));
            Wire(style, "planEdge", LoadMaterial("PlanEdge"));
            Wire(style, "builder", AssetDatabase.LoadAssetAtPath<GameObject>(BuilderPath).GetComponent<BuilderDrone>());
            Wire(style, "outlineMask", LoadMaterial("PlaceMask"));
            Wire(style, "outlineLine", LoadMaterial("PlaceOutline"));
        }

        static HomePlaces MakePlaces()
        {
            var places = ScriptableObject.CreateInstance<HomePlaces>();
            var serialized = new SerializedObject(places);
            SerializedProperty list = Property(serialized, "places");
            list.arraySize = Places.Length;
            for (int i = 0; i < Places.Length; i++) Fill(list.GetArrayElementAtIndex(i), Places[i]);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return places;
        }

        static void Fill(SerializedProperty place, Entry entry)
        {
            Of("id").stringValue = entry.Id;
            Of("name").stringValue = entry.Name;
            Of("color").colorValue = Hex(entry.Color);
            Of("emblem").intValue = (int)entry.Emblem;
            Of("purpose").stringValue = entry.Purpose;
            Of("sentence").stringValue = entry.Sentence;
            Of("dock").stringValue = entry.Dock;
            Of("titlePoint").vector3Value = entry.Title;
            Of("titleShade").colorValue = entry.Shade;
            Of("titleShadeReach").vector2Value = entry.ShadeReach;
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

            Pulse pulse = entry.Pulse;
            SerializedProperty from = Of("pulse.from");
            from.arraySize = pulse.From.Length;
            for (int i = 0; i < pulse.From.Length; i++) from.GetArrayElementAtIndex(i).vector3Value = pulse.From[i];
            Of("pulse.axes").vector3Value = pulse.Axes;
            Of("pulse.speed").floatValue = pulse.Speed;
            Of("pulse.reach").floatValue = pulse.Reach;
            Of("pulse.everySeconds").floatValue = pulse.Every;
            Of("pulse.burst").intValue = pulse.Burst;
            Of("pulse.trail").floatValue = pulse.Trail;
            Of("pulse.waves").floatValue = pulse.Waves;
            Of("pulse.strength").floatValue = pulse.Strength;

            SerializedProperty Of(string field) => place.FindPropertyRelative(field)
                ?? throw new System.InvalidOperationException("HomePlace has no field " + field);
        }

        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
