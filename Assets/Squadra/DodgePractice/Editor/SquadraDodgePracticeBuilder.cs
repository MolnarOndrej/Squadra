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
    /// post-processing and the practice's own on top (a deeper vignette); lights and studio
    /// reflections for the close-up Dart, the rim light coming from the scenery's star; the stage with the Dart look's
    /// close-up model, its effects and its scenery; the display, the sounds, the run and the shared pause menu. From then on the scene is the author's, as the Showcase is: a later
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
        // The scenery's planet is one of the game's own.
        const string PlanetPath = SquadraAssetBuilder.PlanetFolder + "/Aureole.mat";
        const string UnlitShader = "Universal Render Pipeline/Unlit";
        const string ParticleShader = "Universal Render Pipeline/Particles/Unlit";
        const string LitShader = "Universal Render Pipeline/Lit";
        const string CrystalShader = "Squadra/OrbCrystal";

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
            EnsureMaterial("Laser", Color.white);
            EnsureGlowMaterial("Glow");
            EnsureLitMaterial("Rock", new Color(0.3f, 0.27f, 0.25f), 0.15f);
            EnsureShaderMaterial("OrbCrystal", CrystalShader);
            EnsureLook();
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
            Wire(stage, "glowMaterial", LoadMaterial("Glow"));

            DodgeEffects effects = stage.GetComponent<DodgeEffects>();
            if (effects == null) effects = stage.gameObject.AddComponent<DodgeEffects>();
            Wire(effects, "glowMaterial", LoadMaterial("Glow"));
            Wire(stage, "effects", effects);

            DodgeScenery scenery = stage.GetComponent<DodgeScenery>();
            if (scenery == null) scenery = stage.gameObject.AddComponent<DodgeScenery>();
            Wire(scenery, "effects", effects);
            Wire(scenery, "planetMaterial", AssetDatabase.LoadAssetAtPath<Material>(PlanetPath));
            Wire(scenery, "rockMaterial", LoadMaterial("Rock"));
            Wire(scenery, "backdrop", rig);

            if (Object.FindAnyObjectByType<Light>() == null) BuildLights();
            if (Object.FindAnyObjectByType<ReflectionProbe>() == null) BuildReflections();
            if (!exists) LightScene();

            DodgeHud hud = Object.FindAnyObjectByType<DodgeHud>();
            if (hud == null) hud = BuildHud();
            WireHud(hud);

            DodgeSounds sounds = Object.FindAnyObjectByType<DodgeSounds>();
            if (sounds == null) sounds = new GameObject("Sounds").AddComponent<DodgeSounds>();
            WireSounds(sounds);

            DodgePracticeRun run = Object.FindAnyObjectByType<DodgePracticeRun>();
            if (run == null) run = new GameObject("Dodge Practice").AddComponent<DodgePracticeRun>();
            Wire(run, "tuning", tuning);
            Wire(run, "stage", stage);
            Wire(run, "effects", effects);
            Wire(run, "scenery", scenery);
            Wire(run, "hud", hud);
            Wire(run, "sounds", sounds);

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

        // An additive particle material, glowing under the bloom and tinted by vertex color and its base color.
        static void EnsureGlowMaterial(string name)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;

            var material = new Material(Shader.Find(ParticleShader)) { name = name };
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Surface", 1f); // transparent
            material.SetFloat("_Blend", 2f); // additive
            material.SetFloat("_Cull", (float)CullMode.Off);
            BaseShaderGUI.SetupMaterialBlendMode(material);
            AssetDatabase.CreateAsset(material, path);
        }

        static void EnsureLitMaterial(string name, Color color, float smoothness)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;

            var material = new Material(Shader.Find(LitShader)) { name = name };
            material.SetColor("_BaseColor", color);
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
        // a hit; and the menus' slider tick for a dropped press. Only a sound without takes gets them: takes the
        // author chose in the scene stay.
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
