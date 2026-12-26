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

            if (Object.FindAnyObjectByType<Light>() == null) BuildLights();
            if (!exists) LightScene();

            GameObject wheel = GameObject.Find("Wheel");
            if (wheel == null)
            {
                wheel = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(HomeBaseAssets.WheelPath));
                wheel.name = "Wheel";
            }

            if (Object.FindAnyObjectByType<MeteorShower>() == null) BuildShower();

            BaseTraffic traffic = Object.FindAnyObjectByType<BaseTraffic>();
            if (traffic == null) traffic = new GameObject("Traffic").AddComponent<BaseTraffic>();
            Wire(traffic, "wheel", wheel.transform);
            Wire(traffic, "material", HomeBaseAssets.LoadHull());
            Wire(traffic, "tramCar", HomeBaseAssets.LoadModel("Tram"));
            Wire(traffic, "cart", HomeBaseAssets.LoadModel("Cart"));
            Wire(traffic, "crewMember", HomeBaseAssets.LoadModel("Crew"));
            if (Object.FindAnyObjectByType<BaseShuttle>() == null) BuildShuttles(wheel.transform);
            // Both give way to a place that takes the platform they use.
            var places = Load<HomePlaces>(HomeBaseAssets.PlacesPath);
            var leftShuttle = GameObject.Find("Shuttles/Left").GetComponent<BaseShuttle>();
            Wire(leftShuttle, "freeDock", FreeLeft);
            Wire(leftShuttle, "places", places);
            BaseDelivery delivery = Object.FindAnyObjectByType<BaseDelivery>();
            if (delivery == null) delivery = new GameObject("Delivery").AddComponent<BaseDelivery>();
            Wire(delivery, "shuttle", leftShuttle);
            Wire(delivery, "stock", wheel.transform.Find("Dock.ShieldLab"));
            Wire(delivery, "container", HomeBaseAssets.LoadModel("Container"));
            Wire(delivery, "porter", HomeBaseAssets.LoadModel(HomeBaseAssets.BuilderModel));
            StarDust dust = Object.FindAnyObjectByType<StarDust>();
            if (dust == null)
            {
                dust = new GameObject("Star Dust").AddComponent<StarDust>();
                dust.transform.position = new Vector3(0f, 5f, -2f);
            }

            Wire(dust, "material", HomeBaseAssets.LoadMaterial("StarDust"));
            Transform citadel = wheel.transform.Find("Dock.Command");
            BaseHeart heart = Object.FindAnyObjectByType<BaseHeart>();
            if (heart == null) heart = new GameObject("Heart").AddComponent<BaseHeart>();
            Wire(heart, "wheel", wheel.transform);
            Wire(heart, "citadel", citadel);
            Wire(heart, "roadLight", HomeBaseAssets.LoadMaterial("RoadLight"));
            WindowDrone windows = Object.FindAnyObjectByType<WindowDrone>();
            if (windows == null) windows = new GameObject("Window Drone").AddComponent<WindowDrone>();
            Wire(windows, "citadel", citadel);
            Wire(windows, "model", HomeBaseAssets.LoadModel(HomeBaseAssets.BuilderModel));
            BaseSquadrons squadrons = Object.FindAnyObjectByType<BaseSquadrons>();
            if (squadrons == null) squadrons = new GameObject("Squadrons").AddComponent<BaseSquadrons>();
            Wire(squadrons, "wheel", wheel.transform);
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
            Wire(screen, "wheel", wheel.transform);
            Wire(screen, "view", view);
            Wire(screen, "waking", waking);
            Wire(screen, "squadrons", squadrons);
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

        // It passes near the Evasion Field, whether that is open or not.
        static void BuildShower()
        {
            var shower = new GameObject("Meteor Shower").AddComponent<MeteorShower>();
            shower.transform.SetPositionAndRotation(new Vector3(22.2f, 11f, 13.1f),
                Quaternion.LookRotation(new Vector3(-0.222f, -0.317f, 0.922f)));
            Wire(shower, "rockMaterial", HomeBaseAssets.LoadMaterial("MeteorRock"));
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

        // The star low on the left, from where it lights the clouds too: tops and left sides are bright and warm while the
        // fronts fall into shade, so forms turn. A cool light grazing the base from behind on the right keeps its dark
        // sides apart from the night side of the planet. bake.py bakes the star's bounced light from the same side
        // (STAR_LIGHT in layout.py), so the two change together.
        static void BuildLights()
        {
            var root = new GameObject("Lights").transform;
            Light star = AddLight(root, "Star Light", new Vector3(0.90f, -0.42f, -0.06f), new Color(1f, 0.84f, 0.71f), 10f);
            star.shadows = LightShadows.Soft;
            RenderSettings.sun = star;
            AddLight(root, "Rim Light", new Vector3(-0.50f, -0.10f, -0.86f), new Color(0.55f, 0.68f, 1f), 1.3f);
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

        // Light from all round: a little cool sky above, and the warm glow of the clouds from below.
        static void LightScene()
        {
            RenderSettings.skybox = HomeBaseAssets.LoadMaterial("OrbitSky");
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.30f, 0.36f, 0.50f);
            RenderSettings.ambientEquatorColor = new Color(0.25f, 0.30f, 0.43f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.23f, 0.23f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = EnsureReflection();
            RenderSettings.reflectionIntensity = 0.8f;
            RenderSettings.fog = false;
        }

        // What the armor and the bare metal mirror: the sky round the base alone, which hardly changes as the camera flies.
        // Delete the file to have it drawn again after a change of the sky.
        static Texture EnsureReflection()
        {
            const string path = "Assets/Squadra/Visuals/Models/HomeBase/Textures/SkyReflection.exr";
            if (!File.Exists(path)) DrawReflection(path);
            return Load<Texture>(path);
        }

        // The six sides beside one another, as Unity's importer reads a cube from one picture. Drawn by hand, a box round
        // the eye with the sky's material: outside Play Mode a camera and a reflection probe that see no objects leave
        // the sky out and fill the picture with one plain color.
        static void DrawReflection(string path)
        {
            const int size = 256;
            var eye = new Vector3(0f, 1f, 0f);
            Vector3[] ways = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            Vector3[] ups = { Vector3.up, Vector3.up, Vector3.back, Vector3.forward, Vector3.up, Vector3.up };
            var sides = new RenderTexture(size * 6, size, 0, RenderTextureFormat.ARGBHalf);
            var draw = new CommandBuffer();
            draw.SetRenderTarget(sides);
            draw.ClearRenderTarget(true, true, Color.black);
            for (int side = 0; side < 6; side++)
            {
                Matrix4x4 view = Matrix4x4.Scale(new Vector3(1f, 1f, -1f))
                    * Matrix4x4.TRS(eye, Quaternion.LookRotation(ways[side], ups[side]), Vector3.one).inverse;
                draw.SetViewport(new Rect(side * size, 0, size, size));
                draw.SetViewProjectionMatrices(view, Matrix4x4.Perspective(90f, 1f, 0.1f, 100f));
                draw.SetGlobalVector("_WorldSpaceCameraPos", eye);
                draw.DrawMesh(Resources.GetBuiltinResource<Mesh>("Cube.fbx"), Matrix4x4.TRS(eye, Quaternion.identity, Vector3.one * 20f),
                    RenderSettings.skybox, 0, 0);
            }

            Graphics.ExecuteCommandBuffer(draw);
            draw.Release();
            var picture = new Texture2D(size * 6, size, TextureFormat.RGBAHalf, false);
            RenderTexture.active = sides;
            picture.ReadPixels(new Rect(0, 0, size * 6, size), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(path, picture.EncodeToEXR(Texture2D.EXRFlags.CompressZIP));
            Object.DestroyImmediate(picture);
            Object.DestroyImmediate(sides);

            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureShape = TextureImporterShape.TextureCube;
            importer.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            // Blurred down its mip levels, for the rougher parts of the hull.
            settings.cubemapConvolution = TextureImporterCubemapConvolution.Specular;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);
    }
}
