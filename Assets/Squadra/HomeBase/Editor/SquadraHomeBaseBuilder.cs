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
        const string VolumePath = HomeBaseAssets.Folder + "/HomeBaseVolume.asset";
        // The free platform on the left, the shuttle's.
        const string FreeLeft = "Free.1";
        const string TuningPath = ProjectFolders.Root + "/DodgePractice/PracticeTuning.asset";

        [MenuItem("Squadra/Build Base of Operations Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            if (!HomeBaseAssets.Ensure()) return;

            EnsureVolumeProfile();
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
                SquadraSceneBuilder.BuildVolume(Load<VolumeProfile>(VolumePath));

            HomeBaseCamera view = Object.FindAnyObjectByType<HomeBaseCamera>();
            if (view == null) view = BuildCamera();
            view.View.GetUniversalAdditionalCameraData().SetRenderer(rendererIndex);

            if (Object.FindAnyObjectByType<Light>() == null) BaseOrbitBuilder.BuildLights();
            if (!exists) BaseOrbitBuilder.LightScene();
            Transform wheel = BaseOrbitBuilder.EnsureWheel();
            BaseOrbitBuilder.EnsureShower();

            BaseTraffic traffic = Object.FindAnyObjectByType<BaseTraffic>();
            if (traffic == null) traffic = new GameObject("Traffic").AddComponent<BaseTraffic>();
            Wire(traffic, "wheel", wheel);
            Wire(traffic, "material", HomeBaseAssets.LoadHull());
            Wire(traffic, "tramCar", HomeBaseAssets.LoadModel("Tram"));
            Wire(traffic, "cart", HomeBaseAssets.LoadModel("Cart"));
            Wire(traffic, "crewMember", HomeBaseAssets.LoadModel("Crew"));
            if (Object.FindAnyObjectByType<BaseShuttle>() == null) BuildShuttles(wheel);
            // Both give way to a place that takes the platform they use.
            var places = Load<HomePlaces>(HomeBaseAssets.PlacesPath);
            var leftShuttle = GameObject.Find("Shuttles/Left").GetComponent<BaseShuttle>();
            Wire(leftShuttle, "freeDock", FreeLeft);
            Wire(leftShuttle, "places", places);
            BaseDelivery delivery = Object.FindAnyObjectByType<BaseDelivery>();
            if (delivery == null) delivery = new GameObject("Delivery").AddComponent<BaseDelivery>();
            Wire(delivery, "shuttle", leftShuttle);
            Wire(delivery, "stock", wheel.Find("Dock.ShieldLab"));
            Wire(delivery, "container", HomeBaseAssets.LoadModel("Container"));
            Wire(delivery, "porter", HomeBaseAssets.LoadModel(HomeBaseAssets.BuilderModel));
            StarDust dust = Object.FindAnyObjectByType<StarDust>();
            if (dust == null)
            {
                dust = new GameObject("Star Dust").AddComponent<StarDust>();
                dust.transform.position = new Vector3(0f, 5f, -2f);
            }

            Wire(dust, "material", HomeBaseAssets.LoadMaterial("StarDust"));
            Transform citadel = wheel.Find("Dock.Command");
            BaseHeart heart = Object.FindAnyObjectByType<BaseHeart>();
            if (heart == null) heart = new GameObject("Heart").AddComponent<BaseHeart>();
            Wire(heart, "wheel", wheel);
            Wire(heart, "citadel", citadel);
            Wire(heart, "roadLight", HomeBaseAssets.LoadMaterial("RoadLight"));
            WindowDrone windows = Object.FindAnyObjectByType<WindowDrone>();
            if (windows == null) windows = new GameObject("Window Drone").AddComponent<WindowDrone>();
            Wire(windows, "citadel", citadel);
            Wire(windows, "model", HomeBaseAssets.LoadModel(HomeBaseAssets.BuilderModel));
            BaseSquadrons squadrons = Object.FindAnyObjectByType<BaseSquadrons>();
            if (squadrons == null) squadrons = new GameObject("Squadrons").AddComponent<BaseSquadrons>();
            Wire(squadrons, "wheel", wheel);
            Wire(squadrons, "places", places);
            Wire(squadrons, "dartModel", Load<GameObject>(DartLookAsset.PrefabPath));
            Wire(squadrons, "farMesh", Load<Mesh>(SquadronDartAsset.MeshPath));
            Wire(squadrons, "farMaterial", Load<Material>(SquadronDartAsset.MaterialPath));
            Wire(squadrons, "lights", Load<Material>(SquadronDartAsset.LightsPath));
            Wire(squadrons, "crewMember", HomeBaseAssets.LoadModel("Crew"));
            Wire(squadrons, "cart", HomeBaseAssets.LoadModel("Cart"));
            Wire(squadrons, "crewMaterial", HomeBaseAssets.LoadHull());
            if (!squadrons.TryGetComponent(out BaseSalute salute)) salute = squadrons.gameObject.AddComponent<BaseSalute>();
            Wire(salute, "dartModel", Load<GameObject>(DartLookAsset.PrefabPath));
            Wire(salute, "hull", Load<Material>(SquadronDartAsset.MaterialPath));
            Wire(salute, "lights", Load<Material>(SquadronDartAsset.LightsPath));
            Wire(squadrons, "salute", salute);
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
            Wire(screen, "places", places);
            Wire(screen, "wheel", wheel);
            Wire(screen, "view", view);
            Wire(screen, "waking", waking);
            Wire(screen, "squadrons", squadrons);
            Wire(screen, "map", map);
            Wire(screen, "sounds", sounds);
            Wire(screen, "dodging", Load<DodgePracticeTuning>(TuningPath));
            Wire(screen, "style", Load<PlaceSiteStyle>(HomeBaseAssets.StylePath));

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

        // One on the free platform on the left, coming from its own side, and one on the citadel, coming from behind. The
        // free platform on the right is the watch's (BaseSquadrons). Their rounds are set apart, so mostly one is on its way.
        // Both leave between the decks and past the Flight Range's course, and the left one is as good as down when a
        // squadron salutes the player who comes home (BaseSalute).
        static void BuildShuttles(Transform wheel)
        {
            var root = new GameObject("Shuttles").transform;
            Vector3 deck = Vector3.up * 0.032f;
            AddShuttle(root, "Left", wheel.Find("Dock." + FreeLeft).position + deck, new Vector3(-34f, 6f, 9f), new Vector3(-42f, 12f, 28f), 34f, 24f, 49f);
            Vector3 pad = wheel.Find("Dock.Command").position + HomeBaseAssets.LoadModel("Command").transform.Find("Pad.0").localPosition;
            BaseShuttle citadel = AddShuttle(root, "Citadel", pad, new Vector3(-20f, 12f, 58f), new Vector3(-40f, 16f, 56f), 58f, 16f, 5f);
            Wire(citadel, "padOf", wheel.Find("Dock.Command"));
        }

        static BaseShuttle AddShuttle(Transform root, string name, Vector3 pad, Vector3 comesFrom, Vector3 leavesTo, float away,
            float stand, float startsAt)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(HomeBaseAssets.LoadModel("Shuttle"));
            go.name = name;
            go.transform.SetParent(root, false);
            go.transform.position = pad;
            var shuttle = go.AddComponent<BaseShuttle>();
            WireVector(shuttle, "comesFrom", comesFrom);
            WireVector(shuttle, "leavesTo", leavesTo);
            WireFloat(shuttle, "away", away);
            WireFloat(shuttle, "stand", stand);
            WireFloat(shuttle, "startsAt", startsAt);
            Wire(shuttle, "jet", AssetDatabase.LoadAssetAtPath<Material>("Assets/Squadra/Visuals/Models/Dart/Materials/DartJet.mat"));
            return shuttle;
        }

        // The base's own look of the picture, apart from the battle's (SpaceVolume): its sky fills the whole view, so it takes a
        // lighter vignette, and its many small lamps take less bloom.
        static void EnsureVolumeProfile()
        {
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath) != null) return;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumePath);

            var bloom = SquadraAssetBuilder.Add<Bloom>(profile);
            bloom.threshold.Override(1.1f);
            bloom.intensity.Override(0.65f);
            bloom.scatter.Override(0.68f);
            bloom.tint.Override(Color.Lerp(Color.white, Palette.Starlight, 0.5f));
            bloom.highQualityFiltering.Override(true);

            var vignette = SquadraAssetBuilder.Add<Vignette>(profile);
            vignette.color.Override(Palette.Void);
            vignette.intensity.Override(0.18f);
            vignette.smoothness.Override(0.55f);

            var tonemapping = SquadraAssetBuilder.Add<Tonemapping>(profile);
            tonemapping.mode.Override(TonemappingMode.Neutral);

            var color = SquadraAssetBuilder.Add<ColorAdjustments>(profile);
            color.contrast.Override(12f);
            color.saturation.Override(4f);

            var tones = SquadraAssetBuilder.Add<ShadowsMidtonesHighlights>(profile);
            tones.shadows.Override(new Vector4(0.93f, 0.97f, 1.08f, 0f));
            tones.highlights.Override(new Vector4(1.04f, 1f, 0.95f, 0f));

            EditorUtility.SetDirty(profile);
        }

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);
    }
}
