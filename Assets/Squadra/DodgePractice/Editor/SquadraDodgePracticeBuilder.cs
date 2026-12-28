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
    /// Makes the Dodge Practice scene, its tuning, its materials and its look's post-processing, from <c>Squadra
    /// &gt; Build Dodge Practice Scene</c>. The first run makes the scene, set beside the base: the base's sky, light,
    /// wheel and meteor shower (<see cref="BaseOrbitBuilder"/>), the wheel with the base's places on it in the distance;
    /// the drill's camera, with the game's post-processing and the practice's own on top (a deeper vignette), and the
    /// grade's looks for a hit, a last call and a rush, weighted in by the drill as they happen; the stage with the Dart
    /// look's close-up model, its effects, its scenery, the training drones and the base's traffic; the display, the
    /// sounds, the run and the shared pause menu. From then on the scene is the author's, as the Showcase is: a later
    /// run adds only what is missing and points it at the shared looks, the tuning and the materials again, and keeps
    /// the lights and every value tuned in the scene. The tuning and the materials are made when missing and left as
    /// edited otherwise. To start over, delete the scene and run it again.
    ///
    /// The scene is entered on its own in the Editor: it is not put in the game's build. Its camera uses the
    /// Universal renderer the Showcase uses, which lights 3D models as the game's 2D renderer does not.
    /// </summary>
    public static class SquadraDodgePracticeBuilder
    {
        internal const string ScenePath = ProjectFolders.Root + "/DodgePractice/Scenes/DodgePractice.unity";
        internal const string TuningPath = ProjectFolders.Root + "/DodgePractice/PracticeTuning.asset";

        const string MaterialFolder = ProjectFolders.Root + "/DodgePractice/Materials";
        const string HudLayoutPath = ProjectFolders.Root + "/DodgePractice/UI/DodgeHud.uxml";
        const string EndLayoutPath = ProjectFolders.Root + "/DodgePractice/UI/DodgeEnd.uxml";

        // Above the display and below the pause menu's document.
        const float EndDocumentOrder = 5f;
        const string LookPath = ProjectFolders.Root + "/DodgePractice/PracticeLook.asset";
        const string HitLookPath = ProjectFolders.Root + "/DodgePractice/PracticeHitLook.asset";
        const string LastCallLookPath = ProjectFolders.Root + "/DodgePractice/PracticeLastCallLook.asset";
        const string RushLookPath = ProjectFolders.Root + "/DodgePractice/PracticeRushLook.asset";
        const string LitShader = "Universal Render Pipeline/Lit";
        const string CrystalShader = "Squadra/OrbCrystal";
        const string BeamShader = "Squadra/DodgeBeam";
        const string PlasmaShader = "Squadra/DodgePlasma";
        const string DroneShader = "Squadra/DodgeDrone";

        // Beside the meteor shower, some 64 Dart lengths from the base, and turned so that the Dart heads up the shower's
        // stream: the base hangs in the upper right, clear of the right drone, the shower passes on the left, and Aureole's
        // horizon lies behind the Dart. None of the shower's rocks flies through the drones or the lanes from here, and
        // nothing bright lies behind the side lanes, where it would wash out their lasers: check both before moving it.
        static readonly Vector3 StagePosition = new Vector3(-5.8f, -7.1f, 61.2f);
        static readonly Quaternion StageRotation = Quaternion.Euler(-14f, 149f, 0f);

        [MenuItem("Squadra/Build Dodge Practice Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            Directory.CreateDirectory(MaterialFolder);
            Directory.CreateDirectory(SquadraAssetBuilder.SettingsFolder);
            AssetDatabase.Refresh();

            SquadraAssetBuilder.EnsureMaterials();
            SquadraAssetBuilder.EnsureVolumeProfile();
            int rendererIndex = SquadraShowcaseBuilder.EnsureRenderer();
            EnsureTuning();
            EnsureShaderMaterial("Bolt", PlasmaShader);
            EnsureBeamMaterial("Laser", 2f, 0.5f, 0.3f);
            EnsureBeamMaterial("Halo", 2.5f, 0.4f, 0.25f);
            EnsureGlowMaterial("Glow");
            EnsureShaderMaterial("OrbCrystal", CrystalShader);
            EnsureShaderMaterial("Drone", DroneShader);
            EnsureMetalMaterial("DroneTrim", new Color(0.8f, 0.85f, 0.9f), 0.15f, 0.5f);
            EnsureLook();
            EnsureHitLook();
            EnsureLastCallLook();
            EnsureRushLook();
            DartLookAsset.Ensure();
            AssetDatabase.SaveAssets();
            // The base in the distance; after the drones' materials, which its Evasion Field takes.
            if (!HomeBaseAssets.Ensure()) return;

            SquadraMenuBuilder.EnsurePanel(); // before the scene opens: opening it drops assets created just now
            SquadraMenuBuilder.EnsureCatalog();

            bool exists = File.Exists(ScenePath);
            var scene = exists
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Loaded only now: an asset loaded before the scene was opened could be wired as nothing.
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(SquadraAssetBuilder.SettingsFolder + "/SpaceVolume.asset");
            var tuning = AssetDatabase.LoadAssetAtPath<DodgePracticeTuning>(TuningPath);
            var dart = AssetDatabase.LoadAssetAtPath<GameObject>(DartLookAsset.PrefabPath);

            if (Object.FindAnyObjectByType<Volume>() == null) SquadraSceneBuilder.BuildVolume(profile);
            if (FindVolume(LookPath) == null) BuildLookVolume();

            if (Object.FindAnyObjectByType<Light>() == null) BaseOrbitBuilder.BuildLights();
            if (!exists) BaseOrbitBuilder.LightScene();
            Transform wheel = BaseOrbitBuilder.EnsureWheel();
            DistantBase distant = Object.FindAnyObjectByType<DistantBase>();
            if (distant == null) distant = new GameObject("Distant Base").AddComponent<DistantBase>();
            Wire(distant, "places", AssetDatabase.LoadAssetAtPath<HomePlaces>(HomeBaseAssets.PlacesPath));
            Wire(distant, "wheel", wheel);
            Wire(distant, "style", AssetDatabase.LoadAssetAtPath<PlaceSiteStyle>(HomeBaseAssets.StylePath));
            Wire(distant, "missions", SquadraMenuBuilder.EnsureCatalog());

            DodgeStage stage = Object.FindAnyObjectByType<DodgeStage>();
            if (stage == null) stage = BuildStage();
            DodgeCamera chase = Ensure<DodgeCamera>(stage);
            Camera view = chase.View != null ? chase.View : BuildView(stage);
            UniversalAdditionalCameraData viewData = view.GetUniversalAdditionalCameraData();
            viewData.renderType = CameraRenderType.Base;
            viewData.SetRenderer(rendererIndex);
            viewData.renderPostProcessing = true;
            EditorUtility.SetDirty(viewData);
            Wire(chase, "view", view);
            Wire(chase, "style", CameraStyleAsset.Ensure());
            Wire(stage, "chase", chase);
            Wire(stage, "shieldMaterial", SquadraAssetBuilder.EnsureShieldMaterial());
            Wire(stage, "glowMaterial", LoadMaterial("Glow"));

            DodgeFlight flight = Ensure<DodgeFlight>(stage);
            Wire(flight, "dartModel", dart);
            Wire(stage, "flight", flight);

            DodgeShots shots = Ensure<DodgeShots>(stage);
            Wire(shots, "boltMaterial", LoadMaterial("Bolt"));
            Wire(shots, "orbMaterial", LoadMaterial("OrbCrystal"));
            Wire(shots, "laserMaterial", LoadMaterial("Laser"));
            Wire(shots, "haloMaterial", LoadMaterial("Halo"));
            Wire(shots, "glowMaterial", LoadMaterial("Glow"));
            Wire(stage, "shots", shots);

            DodgeEffects effects = Ensure<DodgeEffects>(stage);
            Wire(effects, "glowMaterial", LoadMaterial("Glow"));
            Wire(stage, "effects", effects);

            DodgeScenery scenery = Ensure<DodgeScenery>(stage);
            Wire(scenery, "shower", BaseOrbitBuilder.EnsureShower());
            Wire(scenery, "rockMaterial", HomeBaseAssets.LoadMaterial("MeteorRock"));

            DodgeTraffic traffic = Ensure<DodgeTraffic>(stage);
            Wire(traffic, "dartModel", dart);
            Wire(traffic, "home", wheel);
            Wire(traffic, "lights", AssetDatabase.LoadAssetAtPath<Material>(SquadronDartAsset.LightsPath));

            TrainingDrones drones = stage.GetComponentInChildren<TrainingDrones>();
            if (drones == null) drones = BuildDrones(stage);
            Wire(drones, "hullMaterial", LoadMaterial("Drone"));
            Wire(drones, "lensMaterial", LoadMaterial("Bolt"));
            Wire(drones, "flashMaterial", LoadMaterial("Halo"));
            Wire(drones, "trimMaterial", LoadMaterial("DroneTrim"));

            DodgeHud hud = Object.FindAnyObjectByType<DodgeHud>();
            if (hud == null) hud = BuildHud();
            WireHud(hud);

            DodgeSounds sounds = Object.FindAnyObjectByType<DodgeSounds>();
            if (sounds == null) sounds = new GameObject("Sounds").AddComponent<DodgeSounds>();
            WireSounds(sounds);

            DodgeGrade grade = Object.FindAnyObjectByType<DodgeGrade>();
            if (grade == null) grade = BuildGrade();
            WireRushVolume(grade);

            DodgePracticeRun run = Object.FindAnyObjectByType<DodgePracticeRun>();
            if (run == null) run = new GameObject("Dodge Practice").AddComponent<DodgePracticeRun>();
            Wire(run, "tuning", tuning);
            Wire(run, "stage", stage);
            Wire(run, "effects", effects);
            Wire(run, "scenery", scenery);
            Wire(run, "drones", drones);
            Wire(run, "traffic", traffic);
            Wire(run, "hud", hud);
            Wire(run, "sounds", sounds);
            Wire(run, "grade", grade);

            DodgeEnding ending = run.GetComponent<DodgeEnding>();
            if (ending == null) ending = run.gameObject.AddComponent<DodgeEnding>();
            Wire(run, "ending", ending);
            FillOrders(ending);
            DodgeEndScreen endScreen = Object.FindAnyObjectByType<DodgeEndScreen>();
            if (endScreen == null) endScreen = BuildEndScreen();
            Wire(run, "endScreen", endScreen);

            PauseMenu pause = Object.FindAnyObjectByType<PauseMenu>();
            if (pause == null) pause = SquadraSceneBuilder.BuildPause(run);
            else Wire(pause, "game", run);
            Wire(run, "pauseMenu", pause);

            if (!exists || scene.isDirty) EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log(exists
                ? "Squadra: checked the structure of " + ScenePath + "; its lights and values are as they were"
                : "Squadra: built " + ScenePath);
        }

        // ------------------------------------------------------------------ assets

        static void EnsureTuning()
        {
            if (AssetDatabase.LoadAssetAtPath<DodgePracticeTuning>(TuningPath) != null) return;

            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<DodgePracticeTuning>(), TuningPath);
        }

        // A soft additive glow (Squadra/DodgeBeam): <paramref name="falloff"/> how soft its edges, <paramref name="core"/>
        // and <paramref name="whiten"/> how hot and white its middle burns.
        static void EnsureBeamMaterial(string name, float falloff, float core, float whiten)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;

            var material = new Material(Shader.Find(BeamShader)) { name = name };
            material.SetFloat("_Falloff", falloff);
            material.SetFloat("_Core", core);
            material.SetFloat("_Whiten", whiten);
            AssetDatabase.CreateAsset(material, path);
        }

        // An additive particle material, glowing under the bloom and tinted by vertex color and its base color.
        static void EnsureGlowMaterial(string name)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;

            AssetDatabase.CreateAsset(GlowParticleMaterial.Make(name), path);
        }

        // A lit metal with the given color, metalness and smoothness.
        static void EnsureMetalMaterial(string name, Color color, float metallic, float smoothness)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;

            var material = new Material(Shader.Find(LitShader)) { name = name };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
        }

        // A material on one of the practice's own shaders, with the shader's defaults.
        static void EnsureShaderMaterial(string name, string shader)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;

            AssetDatabase.CreateAsset(new Material(Shader.Find(shader)) { name = name }, path);
        }

        // The practice's own post-processing over the game's: a deeper vignette that draws the eye to the Dart.
        static void EnsureLook()
        {
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(LookPath) != null) return;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, LookPath);

            var vignette = SquadraAssetBuilder.Add<Vignette>(profile);
            vignette.color.Override(Palette.Void);
            vignette.intensity.Override(0.42f);
            vignette.smoothness.Override(0.45f);

            EditorUtility.SetDirty(profile);
        }

        // A hit's jolt: the colors split toward the edges, the picture bulges a touch and brightens for a moment.
        static void EnsureHitLook()
        {
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(HitLookPath) != null) return;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, HitLookPath);
            SquadraAssetBuilder.Add<ChromaticAberration>(profile).intensity.Override(0.5f);
            SquadraAssetBuilder.Add<LensDistortion>(profile).intensity.Override(-0.12f);
            SquadraAssetBuilder.Add<ColorAdjustments>(profile).postExposure.Override(0.3f);
            EditorUtility.SetDirty(profile);
        }

        // A last call's slow motion: the world cooled and drained, the edges darker, so the golden streak stands out.
        static void EnsureLastCallLook()
        {
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(LastCallLookPath) != null) return;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, LastCallLookPath);
            var adjustments = SquadraAssetBuilder.Add<ColorAdjustments>(profile);
            adjustments.saturation.Override(-30f);
            adjustments.colorFilter.Override(new Color(0.9f, 0.96f, 1.08f));
            SquadraAssetBuilder.Add<ChromaticAberration>(profile).intensity.Override(0.35f);
            var vignette = SquadraAssetBuilder.Add<Vignette>(profile);
            vignette.color.Override(Palette.Void);
            vignette.intensity.Override(0.55f);
            vignette.smoothness.Override(0.45f);
            EditorUtility.SetDirty(profile);
        }

        // A rush: a cool, darker edge closes in and the colors split a little toward it, as the world speeds up.
        // Nothing bends the picture: the lanes' hints are placed on the undistorted view.
        static void EnsureRushLook()
        {
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(RushLookPath) != null) return;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, RushLookPath);
            SquadraAssetBuilder.Add<ChromaticAberration>(profile).intensity.Override(0.2f);
            var vignette = SquadraAssetBuilder.Add<Vignette>(profile);
            vignette.color.Override(new Color(0.02f, 0.06f, 0.16f));
            vignette.intensity.Override(0.42f);
            vignette.smoothness.Override(0.5f);
            SquadraAssetBuilder.Add<ColorAdjustments>(profile).colorFilter.Override(new Color(0.94f, 0.98f, 1.06f));
            EditorUtility.SetDirty(profile);
        }

        static Volume FindVolume(string profilePath)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            foreach (Volume volume in Object.FindObjectsByType<Volume>())
                if (volume.sharedProfile == profile) return volume;
            return null;
        }

        // Above the game's own volume, so its vignette wins.
        static void BuildLookVolume()
        {
            var volume = new GameObject("Practice Look").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(LookPath);
        }

        // The grade: a volume for each of its looks, above the practice's own, weighted in by the drill.
        static DodgeGrade BuildGrade()
        {
            var grade = new GameObject("Practice Grade").AddComponent<DodgeGrade>();
            Wire(grade, "hitVolume", GradeVolume(grade.transform, "Hit Look", HitLookPath));
            Wire(grade, "lastCallVolume", GradeVolume(grade.transform, "Last Call Look", LastCallLookPath));
            return grade;
        }

        // A grade made before rushes gets the rush's volume beside its others.
        static void WireRushVolume(DodgeGrade grade)
        {
            var serialized = new SerializedObject(grade);
            if (Property(serialized, "rushVolume").objectReferenceValue != null) return;

            Wire(grade, "rushVolume", GradeVolume(grade.transform, "Rush Look", RushLookPath));
        }

        static Volume GradeVolume(Transform parent, string name, string profilePath)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 2f;
            volume.weight = 0f;
            volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            return volume;
        }

        static Material LoadMaterial(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/" + name + ".mat");
        }

        // ------------------------------------------------------------------ scene objects

        // The drones fly round the stage, on an object of their own so their bodies stay apart from the stage's parts.
        static TrainingDrones BuildDrones(DodgeStage stage)
        {
            var go = new GameObject("Training Drones");
            go.transform.SetParent(stage.transform, false);
            return go.AddComponent<TrainingDrones>();
        }

        // One of the parts that sit beside the stage: the one there, with the values tuned in the scene, or a new one.
        static T Ensure<T>(DodgeStage stage) where T : Component
        {
            T part = stage.GetComponent<T>();
            return part != null ? part : stage.gameObject.AddComponent<T>();
        }

        static DodgeStage BuildStage()
        {
            var go = new GameObject("Stage");
            go.transform.SetPositionAndRotation(StagePosition, StageRotation);
            return go.AddComponent<DodgeStage>();
        }

        static Camera BuildView(DodgeStage stage)
        {
            var go = new GameObject("Practice Camera") { tag = "MainCamera" };
            go.transform.position = stage.transform.TransformPoint(0f, 0.6f, -2.6f);
            var camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.backgroundColor = Palette.Void;
            camera.allowHDR = true;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 260f; // beyond all of the base and its shower, as the base's own camera sees them
            camera.fieldOfView = 48f;
            go.AddComponent<AudioListener>();
            return camera;
        }

        static DodgeHud BuildHud()
        {
            var go = new GameObject("Display");
            go.AddComponent<UIDocument>();
            return go.AddComponent<DodgeHud>();
        }

        // What shows once a run is over: another UI document on the menu's panel, with its own copy of the interface cues.
        static DodgeEndScreen BuildEndScreen()
        {
            var layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(EndLayoutPath);
            PanelSettings settings = SquadraMenuBuilder.EnsurePanel();
            if (layout == null || settings == null)
                Debug.LogError("Squadra: Dodge Practice's end screen layout (" + EndLayoutPath + ") or the menu panel is missing.");

            var go = new GameObject("End Screen");
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = settings;
            document.visualTreeAsset = layout;
            document.sortingOrder = EndDocumentOrder;
            MenuAudio cues = SquadraSoundBuilder.AddMenuAudio(go);
            var screen = go.AddComponent<DodgeEndScreen>();
            Wire(screen, "document", document);
            Wire(screen, "sounds", cues);
            return screen;
        }

        // The display is a UI document on the menu's panel settings, below the pause menu so its scrim covers it.
        static void WireHud(DodgeHud hud)
        {
            var layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(HudLayoutPath);
            PanelSettings settings = SquadraMenuBuilder.EnsurePanel();
            if (layout == null || settings == null)
                Debug.LogError("Squadra: Dodge Practice's display layout (" + HudLayoutPath + ") or the menu panel is missing.");

            var document = hud.GetComponent<UIDocument>();
            document.panelSettings = settings;
            document.visualTreeAsset = layout;
            document.sortingOrder = 0f;
            EditorUtility.SetDirty(document);
            Wire(hud, "document", document);
        }

        // Placeholders from the battlefield's effects: a departure's sweep as each manoeuvre begins, a capture's
        // chime for an Orb and a shot's whiz for a safe dodge, played low as a near miss's whoosh; and from the menus, the
        // slider tick for a dropped press and the dialog's opening for a milestone. Then the drill's own
        // (DodgeSoundBuilder), rendered when any is missing. Only a sound without takes gets them: takes the author
        // chose in the scene stay.
        static void WireSounds(DodgeSounds sounds)
        {
            if (!SquadraSoundBuilder.HasSounds) SquadraSoundBuilder.Build();

            WireCue(sounds, "manoeuvre", SquadraSoundBuilder.LoadTakes(SquadraSoundBuilder.Departure));
            WireCue(sounds, "orb", SquadraSoundBuilder.LoadTakes(SquadraSoundBuilder.Capture));
            WireCue(sounds, "dodge", SquadraSoundBuilder.LoadTakes(SquadraSoundBuilder.Shot));
            WireCue(sounds, "nearMiss", SquadraSoundBuilder.LoadTakes(SquadraSoundBuilder.Shot));
            AudioClip tick = AssetDatabase.LoadAssetAtPath<AudioClip>(SquadraSoundBuilder.UiFolder + "/ui_slider_tick.wav");
            WireCue(sounds, "dropped", tick != null ? new[] { tick } : System.Array.Empty<AudioClip>());
            AudioClip chime = AssetDatabase.LoadAssetAtPath<AudioClip>(SquadraSoundBuilder.UiFolder + "/ui_dialog_open.wav");
            WireCue(sounds, "milestone", chime != null ? new[] { chime } : System.Array.Empty<AudioClip>());

            // The drill's own, synthesized: the shield's, the layers and the rush's.
            if (!DodgeSoundBuilder.HasSounds) DodgeSoundBuilder.Build();
            WireCue(sounds, "shieldImpact", Own(DodgeSoundBuilder.ShieldImpact));
            WireCue(sounds, "shieldRay", Own(DodgeSoundBuilder.ShieldRay));
            WireCue(sounds, "shieldHum", Own(DodgeSoundBuilder.ShieldHum));
            WireCue(sounds, "shieldDust", Own(DodgeSoundBuilder.ShieldDust));
            WireCue(sounds, "shieldLow", Own(DodgeSoundBuilder.ShieldLow));
            WireCue(sounds, "shimmer", Own(DodgeSoundBuilder.Shimmer));
            WireCue(sounds, "milestoneRun", Own(DodgeSoundBuilder.MilestoneRun));
            WireCue(sounds, "rushRiser", Own(DodgeSoundBuilder.RushRiser));
            WireCue(sounds, "rushCleared", Own(DodgeSoundBuilder.RushCleared));
            WireCue(sounds, "levelUp", Own(DodgeSoundBuilder.LevelUp));
            WireCue(sounds, "shieldBreak", Own(DodgeSoundBuilder.ShieldBreak));
            WireCue(sounds, "leaving", SquadraSoundBuilder.LoadTakes(SquadraSoundBuilder.Departure));
        }

        // The orders to abort, each with its recording. Only an empty list is filled: the author's orders stay.
        static void FillOrders(DodgeEnding ending)
        {
            var serialized = new SerializedObject(ending);
            SerializedProperty list = Property(serialized, "orders");
            if (list.arraySize > 0) return;

            list.arraySize = DodgeSoundBuilder.AbortOrders.Length;
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("words").stringValue = DodgeSoundBuilder.AbortOrders[i];
                entry.FindPropertyRelative("recording").objectReferenceValue = DodgeSoundBuilder.Load(DodgeSoundBuilder.AbortOrder(i));
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static AudioClip[] Own(string sound)
        {
            AudioClip clip = DodgeSoundBuilder.Load(sound);
            return clip != null ? new[] { clip } : System.Array.Empty<AudioClip>();
        }

        static void WireCue(Object target, string field, AudioClip[] takes)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty clips = Property(serialized, field).FindPropertyRelative("clips");
            if (clips.arraySize > 0) return;

            if (takes.Length == 0) Debug.LogWarning("Squadra: no takes found for Dodge Practice's " + field + " sound");
            clips.arraySize = takes.Length;
            for (int i = 0; i < takes.Length; i++)
                clips.GetArrayElementAtIndex(i).objectReferenceValue = takes[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
