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
    /// &gt; Build Dodge Practice Scene</c>. The first run makes the scene: a still camera that only draws the space
    /// backdrop, as a mission shows it at its starting view; the drill's camera, drawn over it, with the game's
    /// post-processing and the practice's own on top (a deeper vignette), and the grade's looks for a hit, a
    /// last call and a rush, weighted in by the drill as they happen; lights and studio
    /// reflections for the close-up Dart, the rim light coming from the scenery's star; the stage with the Dart look's
    /// close-up model, its effects, its wingtip trails, its scenery, the sectors each level flies through with the
    /// jump's veil, and the fighting far off; the display, the sounds, the run and the shared pause menu. The sectors'
    /// list is filled with the game's own worlds when it is empty. From then on the scene is the author's, as the Showcase is: a later
    /// run adds only what is missing and points it at the shared looks, the tuning and the materials again, and keeps
    /// the lights and every value tuned in the scene. The tuning and the materials are made when missing and left as
    /// edited otherwise. To start over, delete the scene and run it again.
    ///
    /// The scene is entered on its own in the Editor: it is not put in the game's build. Both cameras use the
    /// Universal renderer the Showcase uses, which lights 3D models as the game's 2D renderer does not.
    /// </summary>
    public static class SquadraDodgePracticeBuilder
    {
        internal const string ScenePath = ProjectFolders.Root + "/DodgePractice/Scenes/DodgePractice.unity";
        internal const string TuningPath = ProjectFolders.Root + "/DodgePractice/PracticeTuning.asset";

        const string MaterialFolder = ProjectFolders.Root + "/DodgePractice/Materials";
        const string HudLayoutPath = ProjectFolders.Root + "/DodgePractice/UI/DodgeHud.uxml";
        const string LookPath = ProjectFolders.Root + "/DodgePractice/PracticeLook.asset";
        const string HitLookPath = ProjectFolders.Root + "/DodgePractice/PracticeHitLook.asset";
        const string LastCallLookPath = ProjectFolders.Root + "/DodgePractice/PracticeLastCallLook.asset";
        const string RushLookPath = ProjectFolders.Root + "/DodgePractice/PracticeRushLook.asset";
        // The scenery's planet and moon are the game's own.
        const string PlanetPath = SquadraAssetBuilder.PlanetFolder + "/Aureole.mat";
        const string MoonPath = SquadraAssetBuilder.MoonFolder + "/Lune.mat";
        const string UnlitShader = "Universal Render Pipeline/Unlit";
        const string CrystalShader = "Squadra/OrbCrystal";
        const string BeamShader = "Squadra/DodgeBeam";
        const string ShieldShader = "Squadra/DodgeShield";
        const string RockShader = "Squadra/DodgeRock";
        const string JumpShader = "Squadra/DodgeJump";

        // Far beyond the backdrop camera's far plane, so neither camera draws what the other shows.
        static readonly Vector3 StagePosition = new Vector3(0f, 0f, 100f);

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
            EnsureMaterial("Bolt", Color.white);
            EnsureBeamMaterial("Laser", 2f, 0.5f, 0.3f);
            EnsureBeamMaterial("Halo", 2.5f, 0.4f, 0.25f);
            EnsureShaderMaterial("Shield", ShieldShader);
            EnsureGlowMaterial("Glow");
            EnsureShaderMaterial("Rock", RockShader);
            EnsureShaderMaterial("OrbCrystal", CrystalShader);
            EnsureShaderMaterial("Veil", JumpShader);
            EnsureLook();
            EnsureHitLook();
            EnsureLastCallLook();
            EnsureRushLook();
            DartLookAsset.Ensure();
            AssetDatabase.SaveAssets();
            SquadraMenuBuilder.EnsurePanel(); // before the scene opens: opening it drops assets created just now

            bool exists = File.Exists(ScenePath);
            var scene = exists
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Loaded only now: an asset loaded before the scene was opened could be wired as nothing.
            SceneMaterials materials = SquadraAssetBuilder.EnsureMaterials();
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(SquadraAssetBuilder.SettingsFolder + "/SpaceVolume.asset");
            var tuning = AssetDatabase.LoadAssetAtPath<DodgePracticeTuning>(TuningPath);
            var dart = AssetDatabase.LoadAssetAtPath<GameObject>(DartLookAsset.PrefabPath);

            // The backdrop's camera: still, drawing the space backdrop only.
            CameraRig rig = Object.FindAnyObjectByType<CameraRig>();
            if (rig == null)
            {
                rig = SquadraSceneBuilder.BuildCamera();
                rig.name = "Backdrop Camera";
            }

            Wire(rig, "style", CameraStyleAsset.Ensure());
            UniversalAdditionalCameraData backdropData = rig.Camera.GetUniversalAdditionalCameraData();
            backdropData.renderType = CameraRenderType.Base;
            backdropData.SetRenderer(rendererIndex);
            // Post-processing runs once, on the drill's camera, the stack's last, over the backdrop and the stage.
            backdropData.renderPostProcessing = false;

            if (Object.FindAnyObjectByType<Volume>() == null) SquadraSceneBuilder.BuildVolume(profile);
            if (FindVolume(LookPath) == null) BuildLookVolume();
            if (Object.FindAnyObjectByType<Backdrop>() == null) SquadraSceneBuilder.BuildBackdrop(materials, rig);

            DodgeStage stage = Object.FindAnyObjectByType<DodgeStage>();
            if (stage == null) stage = BuildStage();
            Camera view = stage.View != null ? stage.View : BuildView(stage);
            UniversalAdditionalCameraData viewData = view.GetUniversalAdditionalCameraData();
            viewData.renderType = CameraRenderType.Overlay;
            viewData.SetRenderer(rendererIndex);
            viewData.renderPostProcessing = true;
            if (!backdropData.cameraStack.Contains(view)) backdropData.cameraStack.Add(view);
            EditorUtility.SetDirty(backdropData);
            EditorUtility.SetDirty(viewData);
            Wire(stage, "view", view);
            Wire(stage, "dartModel", dart);
            Wire(stage, "boltMaterial", LoadMaterial("Bolt"));
            Wire(stage, "orbMaterial", LoadMaterial("OrbCrystal"));
            Wire(stage, "laserMaterial", LoadMaterial("Laser"));
            Wire(stage, "haloMaterial", LoadMaterial("Halo"));
            Wire(stage, "shieldMaterial", LoadMaterial("Shield"));
            Wire(stage, "glowMaterial", LoadMaterial("Glow"));

            DodgeEffects effects = stage.GetComponent<DodgeEffects>();
            if (effects == null) effects = stage.gameObject.AddComponent<DodgeEffects>();
            Wire(effects, "glowMaterial", LoadMaterial("Glow"));
            Wire(stage, "effects", effects);

            WingTrails trails = stage.GetComponent<WingTrails>();
            if (trails == null) trails = stage.gameObject.AddComponent<WingTrails>();
            Wire(trails, "glowMaterial", LoadMaterial("Glow"));
            Wire(stage, "wingTrails", trails);

            DodgeScenery scenery = stage.GetComponent<DodgeScenery>();
            if (scenery == null) scenery = stage.gameObject.AddComponent<DodgeScenery>();
            Wire(scenery, "effects", effects);
            Wire(scenery, "planetMaterial", AssetDatabase.LoadAssetAtPath<Material>(PlanetPath));
            Wire(scenery, "moonMaterial", AssetDatabase.LoadAssetAtPath<Material>(MoonPath));
            Wire(scenery, "rockMaterial", LoadMaterial("Rock"));
            Wire(scenery, "backdrop", rig);

            DodgeSkirmish skirmish = stage.GetComponent<DodgeSkirmish>();
            if (skirmish == null) skirmish = stage.gameObject.AddComponent<DodgeSkirmish>();
            Wire(skirmish, "effects", effects);

            DodgeSectors sectors = stage.GetComponent<DodgeSectors>();
            if (sectors == null) sectors = stage.gameObject.AddComponent<DodgeSectors>();
            Wire(sectors, "scenery", scenery);
            Wire(sectors, "skirmish", skirmish);
            Wire(sectors, "sky", Object.FindAnyObjectByType<Backdrop>());
            Wire(sectors, "veilMaterial", LoadMaterial("Veil"));
            Light fill = FindLight("Fill Light");
            if (fill != null) Wire(sectors, "fill", fill);
            FillSectors(sectors);

            if (Object.FindAnyObjectByType<Light>() == null) BuildLights();
            if (Object.FindAnyObjectByType<ReflectionProbe>() == null) BuildReflections();
            if (!exists) LightScene();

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
            Wire(run, "sectors", sectors);
            Wire(run, "skirmish", skirmish);
            Wire(run, "hud", hud);
            Wire(run, "sounds", sounds);
            Wire(run, "grade", grade);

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

        // An unlit material that glows under the bloom; the stage tints each part through its base color.
        static void EnsureMaterial(string name, Color color)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;

            var material = new Material(Shader.Find(UnlitShader)) { name = name };
            material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, path);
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

        // A material on one of the practice's own shaders, with the shader's defaults.
        static void EnsureShaderMaterial(string name, string shader)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;

            AssetDatabase.CreateAsset(new Material(Shader.Find(shader)) { name = name }, path);
        }

        // The practice's own post-processing over the game's: a deeper vignette that draws the eye to the Dart.
        // The star's lens flare is the scenery's own, so no bright bolt casts a ghost that could pass for a threat.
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

        static DodgeStage BuildStage()
        {
            var go = new GameObject("Stage");
            go.transform.position = StagePosition;
            return go.AddComponent<DodgeStage>();
        }

        static Camera BuildView(DodgeStage stage)
        {
            var go = new GameObject("Practice Camera");
            go.transform.position = stage.transform.position + new Vector3(0f, 0.6f, -2.6f);
            var camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Depth;
            camera.allowHDR = true;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 120f; // the scenery's planet and star stand some 55 away
            camera.fieldOfView = 48f;
            return camera;
        }

        // Seen from behind and above: a key from above and behind on the left, so the top and the back read
        // brightest; a weak cool fill from below on the right; and a warm rim from the scenery's star, ahead and to
        // the left, nearly level, that catches the leading edges.
        static void BuildLights()
        {
            var root = new GameObject("Lights").transform;
            Color white = new Color(1f, 0.98f, 0.95f);
            BuildLight(root, "Key Light", new Vector3(0.35f, -0.8f, 0.5f), white, 1.1f, LightShadows.Soft);
            BuildLight(root, "Fill Light", new Vector3(-0.45f, 0.35f, 0.55f), new Color(0.75f, 0.82f, 1f), 0.3f, LightShadows.None);
            BuildLight(root, "Star Light", new Vector3(0.23f, -0.02f, -0.97f), new Color(1f, 0.86f, 0.68f), 1.2f, LightShadows.None);
        }

        static void BuildLight(Transform parent, string name, Vector3 direction, Color color, float intensity, LightShadows shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = shadows;
        }

        // The studio the Showcase's close-up Dart is judged against, so its paint and metal reflect the same room.
        static void BuildReflections()
        {
            var cubemap = AssetDatabase.LoadAssetAtPath<Cubemap>(SquadraShowcaseBuilder.ReflectionsPath);
            if (cubemap == null) Debug.LogError("Squadra: the studio reflections (" + SquadraShowcaseBuilder.ReflectionsPath + ") are missing.");

            var probe = new GameObject("Studio Reflections").AddComponent<ReflectionProbe>();
            probe.transform.position = StagePosition;
            probe.mode = ReflectionProbeMode.Custom;
            probe.customBakedTexture = cubemap;
            probe.size = new Vector3(200f, 200f, 200f);
            probe.boxProjection = false;
            probe.intensity = 0.3f;
        }

        // Only the lights light the Dart: a dim, flat ambient and no sky.
        static void LightScene()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.05f, 0.055f, 0.08f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = null;
            RenderSettings.reflectionIntensity = 0f;
        }

        static DodgeHud BuildHud()
        {
            var go = new GameObject("Display");
            go.AddComponent<UIDocument>();
            return go.AddComponent<DodgeHud>();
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
        // chime for an Orb, a shot's whiz for a safe dodge, played low as a near miss's whoosh, and an explosion for
        // a hit; and from the menus, the slider tick for a dropped press and the dialog's opening for a milestone. Then
        // the drill's own (DodgeSoundBuilder), rendered when any is missing. Only a sound without takes gets them:
        // takes the author chose in the scene stay.
        static void WireSounds(DodgeSounds sounds)
        {
            if (!SquadraSoundBuilder.HasSounds) SquadraSoundBuilder.Build();

            WireCue(sounds, "manoeuvre", SquadraSoundBuilder.LoadTakes(SquadraSoundBuilder.Departure));
            WireCue(sounds, "orb", SquadraSoundBuilder.LoadTakes(SquadraSoundBuilder.Capture));
            WireCue(sounds, "dodge", SquadraSoundBuilder.LoadTakes(SquadraSoundBuilder.Shot));
            WireCue(sounds, "nearMiss", SquadraSoundBuilder.LoadTakes(SquadraSoundBuilder.Shot));
            WireCue(sounds, "hit", SquadraSoundBuilder.LoadTakes(SquadraSoundBuilder.DartDestroyed));
            AudioClip tick = AssetDatabase.LoadAssetAtPath<AudioClip>(SquadraSoundBuilder.UiFolder + "/ui_slider_tick.wav");
            WireCue(sounds, "dropped", tick != null ? new[] { tick } : System.Array.Empty<AudioClip>());
            AudioClip chime = AssetDatabase.LoadAssetAtPath<AudioClip>(SquadraSoundBuilder.UiFolder + "/ui_dialog_open.wav");
            WireCue(sounds, "milestone", chime != null ? new[] { chime } : System.Array.Empty<AudioClip>());

            // The drill's own, synthesized: the layers and the rush's sounds.
            if (!DodgeSoundBuilder.HasSounds) DodgeSoundBuilder.Build();
            WireCue(sounds, "shieldImpact", Own(DodgeSoundBuilder.ShieldImpact));
            WireCue(sounds, "hitThump", Own(DodgeSoundBuilder.HitThump));
            WireCue(sounds, "shimmer", Own(DodgeSoundBuilder.Shimmer));
            WireCue(sounds, "milestoneRun", Own(DodgeSoundBuilder.MilestoneRun));
            WireCue(sounds, "rushRiser", Own(DodgeSoundBuilder.RushRiser));
            WireCue(sounds, "rushCleared", Own(DodgeSoundBuilder.RushCleared));
            WireCue(sounds, "jump", Own(DodgeSoundBuilder.Jump));
        }

        // The sectors a run flies through, a level each, among the game's own worlds: kept to the cooler planets and
        // the gray and icy moons, and nebulae kept dark and clear of red, orange and gold, so nothing distant
        // competes with a threat or an Orb. Only an empty list is filled: the author's sectors stay.
        static void FillSectors(DodgeSectors sectors)
        {
            var serialized = new SerializedObject(sectors);
            SerializedProperty list = Property(serialized, "sectors");
            if (list.arraySize > 0) return;

            var entries = new[]
            {
                Sector("Aureole Reach", "Aureole", "Lune", (0.137f, 0.165f, 0.42f), (0.29f, 0.137f, 0.439f), (0.071f, 0.349f, 0.42f), (0.02f, 0.024f, 0.059f), (0.88f, 0.84f, 0.8f)),
                Sector("Pelagos Drift", "Pelagos", "Floe", (0.05f, 0.2f, 0.4f), (0.1f, 0.13f, 0.36f), (0.04f, 0.36f, 0.42f), (0.01f, 0.03f, 0.055f), (0.6f, 0.8f, 1f)),
                Sector("Vesper Haze", "Vesper", "Cirque", (0.24f, 0.12f, 0.42f), (0.36f, 0.13f, 0.44f), (0.14f, 0.18f, 0.46f), (0.03f, 0.018f, 0.055f), (0.8f, 0.66f, 1f)),
                Sector("Rime Expanse", "Rime", "Mare", (0.14f, 0.24f, 0.4f), (0.2f, 0.22f, 0.38f), (0.26f, 0.4f, 0.48f), (0.018f, 0.028f, 0.048f), (0.76f, 0.9f, 1f)),
                Sector("Virelia Verge", "Virelia", "Floe", (0.05f, 0.24f, 0.26f), (0.12f, 0.14f, 0.34f), (0.1f, 0.34f, 0.24f), (0.01f, 0.03f, 0.035f), (0.66f, 0.9f, 0.76f)),
                Sector("Sahra Wastes", "Sahra", "Mare", (0.2f, 0.16f, 0.26f), (0.13f, 0.12f, 0.3f), (0.22f, 0.2f, 0.32f), (0.028f, 0.024f, 0.036f), (1f, 0.86f, 0.68f)),
                Sector("Thalassa Gate", "Thalassa", "Lune", (0.07f, 0.15f, 0.46f), (0.16f, 0.12f, 0.4f), (0.05f, 0.3f, 0.5f), (0.01f, 0.02f, 0.06f), (0.64f, 0.82f, 1f)),
                Sector("Halite Deep", "Halite", "Cirque", (0.1f, 0.1f, 0.22f), (0.18f, 0.1f, 0.27f), (0.07f, 0.16f, 0.24f), (0.008f, 0.01f, 0.025f), (0.84f, 0.84f, 0.9f)),
            };

            list.arraySize = entries.Length;
            for (int i = 0; i < entries.Length; i++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("name").stringValue = entries[i].Name;
                entry.FindPropertyRelative("planet").objectReferenceValue = entries[i].Planet;
                entry.FindPropertyRelative("moon").objectReferenceValue = entries[i].Moon;
                entry.FindPropertyRelative("nebulaA").colorValue = entries[i].NebulaA;
                entry.FindPropertyRelative("nebulaB").colorValue = entries[i].NebulaB;
                entry.FindPropertyRelative("nebulaC").colorValue = entries[i].NebulaC;
                entry.FindPropertyRelative("voidColor").colorValue = entries[i].VoidColor;
                entry.FindPropertyRelative("shine").colorValue = entries[i].Shine;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static DodgeSector Sector(string name, string planet, string moon, (float, float, float) a, (float, float, float) b,
            (float, float, float) c, (float, float, float) space, (float, float, float) shine)
        {
            return new DodgeSector(name,
                AssetDatabase.LoadAssetAtPath<Material>(SquadraAssetBuilder.PlanetFolder + "/" + planet + ".mat"),
                AssetDatabase.LoadAssetAtPath<Material>(SquadraAssetBuilder.MoonFolder + "/" + moon + ".mat"),
                Rgb(a), Rgb(b), Rgb(c), Rgb(space), Rgb(shine));
        }

        static Light FindLight(string name)
        {
            foreach (Light light in Object.FindObjectsByType<Light>())
                if (light.name == name) return light;
            return null;
        }

        static Color Rgb((float, float, float) c) => new Color(c.Item1, c.Item2, c.Item3);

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
