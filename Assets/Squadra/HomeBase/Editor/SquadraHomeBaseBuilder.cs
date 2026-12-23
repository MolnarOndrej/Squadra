using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using static Squadra.EditorTools.SceneWiring;

namespace Squadra.EditorTools
{
    /// <summary>
    /// Creates the scene of the base of operations and adds whatever it misses: the wheel the places stand on, the
    /// camera, the sky with Aureole below, the light, the mission map and the interface. Run it from
    /// <c>Squadra &gt; Build Base of Operations Scene</c>, after exporting the models with
    /// <c>Art/HomeBase/build_base.py</c>. The lights, the camera's values and everything else tuned in the scene
    /// survive a rebuild, and so do the entries of the list of places (<see cref="HomeBaseAssets"/>).
    ///
    /// The places themselves are not in the scene: <see cref="HomeBaseScreen"/> stands them on their docks from the
    /// list as the base opens, so a new place needs no rebuild.
    /// </summary>
    public static class SquadraHomeBaseBuilder
    {
        internal const string ScenePath = HomeBaseAssets.Folder + "/Scenes/HomeBase.unity";
        const string LayoutPath = HomeBaseAssets.Folder + "/UI/HomeBase.uxml";
        const string TuningPath = ProjectFolders.Root + "/DodgePractice/PracticeTuning.asset";

        [MenuItem("Squadra/Build Base of Operations Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            if (!HomeBaseAssets.Ensure()) return;

            SquadraAssetBuilder.EnsureVolumeProfile();
            int rendererIndex = SquadraShowcaseBuilder.EnsureRenderer();
            SquadraMenuBuilder.EnsurePanel();
            SquadraMenuBuilder.EnsureCatalog();
            AssetDatabase.SaveAssets();

            bool exists = File.Exists(ScenePath);
            var scene = exists
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Loaded only now: an asset loaded before the scene was opened could be wired as nothing.
            if (Object.FindAnyObjectByType<Volume>() == null)
                SquadraSceneBuilder.BuildVolume(Load<VolumeProfile>(SquadraAssetBuilder.SettingsFolder + "/SpaceVolume.asset"));

            HomeBaseCamera view = Object.FindAnyObjectByType<HomeBaseCamera>();
            if (view == null) view = BuildCamera();
            view.View.GetUniversalAdditionalCameraData().SetRenderer(rendererIndex);

            if (Object.FindAnyObjectByType<Light>() == null) BuildLights();
            if (!exists) LightScene();

            GameObject wheel = GameObject.Find("Wheel");
            if (wheel == null)
            {
                wheel = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(HomeBaseAssets.WheelPath));
                wheel.name = "Wheel";
            }

            // It passes near the Evasion Field, whether that is open or not.
            if (Object.FindAnyObjectByType<MeteorShower>() == null)
            {
                var shower = new GameObject("Meteor Shower").AddComponent<MeteorShower>();
                shower.transform.SetPositionAndRotation(new Vector3(22.2f, 11f, 13.1f),
                    Quaternion.LookRotation(new Vector3(-0.222f, -0.317f, 0.922f)));
                Wire(shower, "rockMaterial", HomeBaseAssets.LoadMaterial("MeteorRock"));
            }

            BaseTraffic traffic = Object.FindAnyObjectByType<BaseTraffic>();
            if (traffic == null) traffic = new GameObject("Traffic").AddComponent<BaseTraffic>();
            Wire(traffic, "wheel", wheel.transform);
            Wire(traffic, "material", HomeBaseAssets.LoadHull());
            Wire(traffic, "tramCar", HomeBaseAssets.LoadModel("Tram"));
            Wire(traffic, "cart", HomeBaseAssets.LoadModel("Cart"));
            Wire(traffic, "crewMember", HomeBaseAssets.LoadModel("Crew"));
            if (Object.FindAnyObjectByType<BaseShuttle>() == null) BuildShuttles(wheel.transform);
            BaseWaking waking = Object.FindAnyObjectByType<BaseWaking>();
            if (waking == null) waking = new GameObject("Waking").AddComponent<BaseWaking>();

            MissionMap map = Object.FindAnyObjectByType<MissionMap>();
            if (map == null) map = new GameObject("Mission Map").AddComponent<MissionMap>();
            Wire(map, "catalog", SquadraMenuBuilder.EnsureCatalog());

            MenuAudio sounds = Object.FindAnyObjectByType<MenuAudio>();
            if (sounds == null) sounds = SquadraSoundBuilder.AddMenuAudio(new GameObject("Menu Sounds"));

            HomeBaseScreen screen = Object.FindAnyObjectByType<HomeBaseScreen>();
            if (screen == null) screen = new GameObject("Base").AddComponent<HomeBaseScreen>();
            var document = screen.GetComponent<UIDocument>();
            if (document == null) document = screen.gameObject.AddComponent<UIDocument>();
            document.panelSettings = SquadraMenuBuilder.EnsurePanel();
            document.visualTreeAsset = Load<VisualTreeAsset>(LayoutPath);
            Wire(screen, "document", document);
            Wire(screen, "places", Load<HomePlaces>(HomeBaseAssets.PlacesPath));
            Wire(screen, "wheel", wheel.transform);
            Wire(screen, "view", view);
            Wire(screen, "waking", waking);
            Wire(screen, "map", map);
            Wire(screen, "sounds", sounds);
            Wire(screen, "dodging", Load<DodgePracticeTuning>(TuningPath));
            Wire(screen, "style.plan", HomeBaseAssets.LoadMaterial("Plan"));
            Wire(screen, "style.planEdge", HomeBaseAssets.LoadMaterial("PlanEdge"));
            Wire(screen, "style.builder", Load<GameObject>(HomeBaseAssets.BuilderPath).GetComponent<BuilderDrone>());
            Wire(screen, "style.outlineMask", HomeBaseAssets.LoadMaterial("PlaceMask"));
            Wire(screen, "style.outlineLine", HomeBaseAssets.LoadMaterial("PlaceOutline"));

            // Always: an object made from code doesn't mark the scene as changed, so asking would lose the added ones.
            EditorSceneManager.SaveScene(scene, ScenePath);
            SquadraMenuBuilder.ArrangeBuild();
            Debug.Log(exists
                ? "Squadra: checked the structure of " + ScenePath + "; its lights, values and list of places are as they were"
                : "Squadra: built " + ScenePath);
        }

        static HomeBaseCamera BuildCamera()
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.backgroundColor = Palette.Void;
            camera.allowHDR = true;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 260f;
            go.AddComponent<AudioListener>();
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var view = go.AddComponent<HomeBaseCamera>();
            view.Advance(0f);
            return view;
        }

        // One on each free platform, coming from its own side, and one on the citadel, coming from behind. Their rounds
        // are set apart, so mostly one is on its way.
        static void BuildShuttles(Transform wheel)
        {
            var root = new GameObject("Shuttles").transform;
            Vector3 deck = Vector3.up * 0.032f;
            AddShuttle(root, "Left", wheel.Find("Dock.Free.1").position + deck, new Vector3(-34f, 6f, 9f), new Vector3(-30f, 12f, 34f), 34f, 66f);
            AddShuttle(root, "Right", wheel.Find("Dock.Free.2").position + deck, new Vector3(32f, 7f, 14f), new Vector3(34f, 13f, 26f), 47f, 20f);
            Vector3 pad = wheel.Find("Dock.Command").position + HomeBaseAssets.LoadModel("Command").transform.Find("Pad.0").localPosition;
            AddShuttle(root, "Citadel", pad, new Vector3(-26f, 9f, 60f), new Vector3(-48f, 16f, 52f), 58f, 5f);
        }

        static void AddShuttle(Transform root, string name, Vector3 pad, Vector3 comesFrom, Vector3 leavesTo, float away, float startsAt)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(HomeBaseAssets.LoadModel("Shuttle"));
            go.name = name;
            go.transform.SetParent(root, false);
            go.transform.position = pad;
            var shuttle = go.AddComponent<BaseShuttle>();
            WireVector(shuttle, "comesFrom", comesFrom);
            WireVector(shuttle, "leavesTo", leavesTo);
            WireFloat(shuttle, "away", away);
            WireFloat(shuttle, "startsAt", startsAt);
        }

        // The low warm star from the left, and a faint cool light from behind that keeps the armor's edges apart from
        // the night side of the planet.
        static void BuildLights()
        {
            var root = new GameObject("Lights").transform;
            Light star = AddLight(root, "Star Light", new Vector3(0.80f, -0.42f, 0.36f), new Color(1f, 0.82f, 0.64f), 3.3f);
            star.shadows = LightShadows.Soft;
            RenderSettings.sun = star;
            AddLight(root, "Rim Light", new Vector3(-0.35f, -0.35f, -0.85f), new Color(0.55f, 0.68f, 1f), 0.75f);
        }

        static Light AddLight(Transform parent, string name, Vector3 direction, Color color, float intensity)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.rotation = Quaternion.LookRotation(direction.normalized);
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            return light;
        }

        // Light from all round: a little cool sky above, and the warm glow of the clouds from below.
        static void LightScene()
        {
            RenderSettings.skybox = HomeBaseAssets.LoadMaterial("OrbitSky");
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.39f, 0.44f, 0.56f);
            RenderSettings.ambientEquatorColor = new Color(0.28f, 0.30f, 0.39f);
            RenderSettings.ambientGroundColor = new Color(0.34f, 0.25f, 0.20f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = EnsureReflection();
            RenderSettings.reflectionIntensity = 0.8f;
            RenderSettings.fog = false;
        }

        // What the armor and the bare metal mirror: the sky round the base alone, which hardly changes as the camera flies.
        static Texture EnsureReflection()
        {
            const string path = "Assets/Squadra/Visuals/Models/HomeBase/Textures/SkyReflection.exr";
            if (!File.Exists(path))
            {
                var probe = new GameObject("Sky Probe").AddComponent<ReflectionProbe>();
                probe.transform.position = new Vector3(0f, 1f, 0f);
                probe.mode = ReflectionProbeMode.Baked;
                probe.cullingMask = 0;
                probe.resolution = 256;
                probe.hdr = true;
                probe.farClipPlane = 10f;
                if (!Lightmapping.BakeReflectionProbe(probe, path)) Debug.LogError("Squadra: the base's sky could not be baked for reflections.");
                Object.DestroyImmediate(probe.gameObject);
            }

            return Load<Texture>(path);
        }

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);
    }
}
