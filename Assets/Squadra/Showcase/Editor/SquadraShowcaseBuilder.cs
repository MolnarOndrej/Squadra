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
    /// Makes the Showcase scene and its list of models, from <c>Squadra &gt; Build Showcase Scene</c>. The
    /// first run makes the list with the Dart's close-up model as its one model, and the scene: a still camera that
    /// only draws the space backdrop, as a mission shows it at its starting view; the orbit camera that draws
    /// the model over it; studio lights and reflections that light only the model; the game's post-processing;
    /// the panel; the warp of the model; and the Showcase itself. From then on both are the author's, as the Sandbox is: a later run
    /// adds only what is missing and points it at the shared looks and the list again, and keeps the lights,
    /// the reflections, the list's entries and every value tuned in the scene. To start over, delete the scene and run it again.
    ///
    /// The scene is an authoring scene, played in the Editor: it is not put in the game's build. The model is
    /// drawn on a layer of its own, which only the orbit camera and the lights see, and both cameras use a
    /// Universal renderer, which lights 3D models as the 2D renderer of the rest of the game does not.
    /// </summary>
    public static class SquadraShowcaseBuilder
    {
        internal const string ScenePath = ProjectFolders.Root + "/Showcase/Scenes/Showcase.unity";
        internal const string ModelsPath = ProjectFolders.Root + "/Showcase/Models.asset";

        const string PanelLayoutPath = ProjectFolders.Root + "/Showcase/UI/Showcase.uxml";
        internal const string ReflectionsPath = ProjectFolders.Root + "/Showcase/Lighting/StudioReflections.hdr";
        const string PipelinePath = "Assets/Settings/UniversalRP.asset";
        const string RendererPath = "Assets/Settings/UniversalRenderer.asset";
        const string TagManagerPath = "ProjectSettings/TagManager.asset";

        // The first user layer, the one a new project leaves free.
        const int FirstUserLayer = 8;

        // The Dart's closest view, its training still size: the view twice its length high, so that it fills
        // about half the screen's height. A first guess, to be confirmed with the author.
        const float DartClosestView = 2f;

        [MenuItem("Squadra/Build Showcase Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            Directory.CreateDirectory(SquadraAssetBuilder.SettingsFolder);
            AssetDatabase.Refresh();

            SquadraAssetBuilder.EnsureMaterials();
            SquadraAssetBuilder.EnsureVolumeProfile();
            int layer = EnsureLayer();
            int rendererIndex = EnsureRenderer();
            EnsureModels();
            WarpLookAsset.Ensure();
            AssetDatabase.SaveAssets();
            SquadraMenuBuilder.EnsurePanel(); // before the scene opens: opening it drops assets created just now

            bool exists = File.Exists(ScenePath);
            var scene = exists
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Loaded only now: an asset loaded before the scene was opened could be wired as nothing.
            SceneMaterials materials = SquadraAssetBuilder.EnsureMaterials();
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(SquadraAssetBuilder.SettingsFolder + "/SpaceVolume.asset");
            var models = AssetDatabase.LoadAssetAtPath<ShowcaseModels>(ModelsPath);

            // The backdrop's camera: still, seeing everything but the model.
            CameraRig rig = Object.FindAnyObjectByType<CameraRig>();
            if (rig == null)
            {
                rig = SquadraSceneBuilder.BuildCamera();
                rig.name = "Backdrop Camera";
            }

            Wire(rig, "style", CameraStyleAsset.Ensure());
            rig.Camera.cullingMask = ~(1 << layer);
            UniversalAdditionalCameraData backdropData = rig.Camera.GetUniversalAdditionalCameraData();
            backdropData.renderType = CameraRenderType.Base;
            backdropData.SetRenderer(rendererIndex);
            // Post-processing runs on the orbit camera, the stack's last, over the backdrop and the model
            // together. On this camera too, it would darken the backdrop a second time, which a mission never
            // does. The stack's anti-aliasing is still this camera's (ShowcaseCamera.Antialiasing).
            backdropData.renderPostProcessing = false;

            if (Object.FindAnyObjectByType<Volume>() == null) SquadraSceneBuilder.BuildVolume(profile);
            if (Object.FindAnyObjectByType<Backdrop>() == null) SquadraSceneBuilder.BuildBackdrop(materials, rig);

            // The model's camera, drawn over the backdrop's.
            ShowcaseCamera orbit = Object.FindAnyObjectByType<ShowcaseCamera>();
            if (orbit == null) orbit = BuildOrbitCamera();
            Camera orbitCamera = orbit.Camera;
            orbitCamera.cullingMask = 1 << layer;
            UniversalAdditionalCameraData orbitData = orbitCamera.GetUniversalAdditionalCameraData();
            orbitData.renderType = CameraRenderType.Overlay;
            orbitData.SetRenderer(rendererIndex);
            orbitData.renderPostProcessing = true;
            if (!backdropData.cameraStack.Contains(orbitCamera)) backdropData.cameraStack.Add(orbitCamera);
            Wire(orbit, "drawnOver", rig.Camera);
            EditorUtility.SetDirty(backdropData);
            EditorUtility.SetDirty(orbitData);

            if (Object.FindAnyObjectByType<Light>() == null) BuildLights(layer);
            if (Object.FindAnyObjectByType<ReflectionProbe>() == null) BuildReflections(layer);
            if (!exists) LightScene();

            ShowcasePanel panel = Object.FindAnyObjectByType<ShowcasePanel>();
            if (panel == null) panel = BuildPanel();
            WirePanel(panel);

            Showcase showcase = Object.FindAnyObjectByType<Showcase>();
            if (showcase == null) showcase = new GameObject("Showcase").AddComponent<Showcase>();
            Wire(showcase, "models", models);
            Wire(showcase, "orbit", orbit);
            Wire(showcase, "panel", panel);
            Wire(showcase, "warp", EnsureWarp(showcase.gameObject));
            Relayout(showcase);

            if (!exists || scene.isDirty) EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log(exists
                ? "Squadra: checked the structure of " + ScenePath + "; its lights, the list's entries and its values are as they were"
                : "Squadra: built " + ScenePath);
        }

        // ------------------------------------------------------------------ project settings

        // The layer the model is drawn on, added to the first free user layer when the project lacks it.
        static int EnsureLayer()
        {
            int layer = LayerMask.NameToLayer(Showcase.ModelLayer);
            if (layer >= 0) return layer;

            var tags = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(TagManagerPath));
            SerializedProperty layers = Property(tags, "layers");
            for (int i = FirstUserLayer; i < layers.arraySize; i++)
            {
                SerializedProperty slot = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(slot.stringValue)) continue;

                slot.stringValue = Showcase.ModelLayer;
                tags.ApplyModifiedPropertiesWithoutUndo();
                return i;
            }

            throw new System.InvalidOperationException("Every user layer is taken; free one for " + Showcase.ModelLayer + ".");
        }

        // A Universal renderer beside the game's 2D renderer in the pipeline's list, made when missing. The
        // game's cameras keep the 2D renderer, the list's default. Dodge Practice draws its close-up Dart with it too.
        internal static int EnsureRenderer()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null) throw new System.InvalidOperationException("The render pipeline asset " + PipelinePath + " is missing.");

            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer == null)
            {
                // With the post-processing resources the game's 2D renderer uses.
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                var game = new SerializedObject(pipeline.rendererDataList[0]);
                renderer.postProcessData = Property(game, "m_PostProcessData").objectReferenceValue as PostProcessData;
                AssetDatabase.CreateAsset(renderer, RendererPath);
            }

            var serialized = new SerializedObject(pipeline);
            SerializedProperty list = Property(serialized, "m_RendererDataList");
            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == renderer) return i;
            }

            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = renderer;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);
            return list.arraySize - 1;
        }

        // ------------------------------------------------------------------ the list

        // The list, made with the Dart's close-up model as its one model when missing; otherwise left as it is.
        static void EnsureModels()
        {
            if (AssetDatabase.LoadAssetAtPath<ShowcaseModels>(ModelsPath) != null) return;

            GameObject dart = DartLookAsset.Ensure();
            var models = ScriptableObject.CreateInstance<ShowcaseModels>();
            AssetDatabase.CreateAsset(models, ModelsPath);

            var serialized = new SerializedObject(models);
            SerializedProperty list = Property(serialized, "models");
            list.arraySize = 1;
            SerializedProperty entry = list.GetArrayElementAtIndex(0);
            entry.FindPropertyRelative("name").stringValue = "Dart";
            entry.FindPropertyRelative("model").objectReferenceValue = dart;
            entry.FindPropertyRelative("closestView").floatValue = DartClosestView;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(models);
        }

        // ------------------------------------------------------------------ scene objects

        static ShowcaseCamera BuildOrbitCamera()
        {
            var go = new GameObject("Orbit Camera");
            var camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Depth;
            camera.allowHDR = true;
            return go.AddComponent<ShowcaseCamera>();
        }

        // The same for every model, tuned against the Dart's concept: a key from the upper left as seen from the
        // top preset (the side the backdrop's sun and the battlefield's light come from) and high, so the faces
        // that look up read brightest; a low kicker from the same side that lights only the faces turned toward
        // it, so each facet of a body reads at its own brightness; a cool fill from the other side, low, so it
        // reaches the steep sides turned away from the rest, and shows their paint, without flattening the
        // faces that look up; a rim from behind and below for the silhouette in the angled views; and a wing
        // light, a point light off to the upper left, so broad flat faces shade from light to dark across their
        // width as no directional light can. It stands well off to the side: above the model it would mirror
        // into the top preset's camera as a white glare.
        static void BuildLights(int layer)
        {
            var root = new GameObject("Studio Lights").transform;
            Color white = new Color(1f, 0.98f, 0.95f);
            BuildLight(root, "Key Light", new Vector3(0.35f, -0.40f, 0.85f), white, 1f, LightShadows.Soft, layer);
            BuildLight(root, "Kicker Light", new Vector3(0.10f, -0.97f, 0.22f), white, 0.5f, LightShadows.None, layer);
            BuildLight(root, "Fill Light", new Vector3(-0.25f, 0.90f, 0.35f), new Color(0.75f, 0.86f, 1f), 0.55f, LightShadows.None, layer);
            BuildLight(root, "Rim Light", new Vector3(-0.35f, -0.55f, -0.75f), new Color(0.70f, 0.85f, 1f), 0.9f, LightShadows.None, layer);
            BuildPointLight(root, "Wing Light", new Vector3(-0.9f, 1f, -0.9f), white, 1f, 8f, layer);
        }

        static void BuildLight(Transform parent, string name, Vector3 direction, Color color, float intensity,
            LightShadows shadows, int layer)
        {
            Light light = NewLight(parent, name, LightType.Directional, color, intensity, layer);
            light.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.back);
            light.shadows = shadows;
        }

        // A light at a point of the scene (the Dart is one unit long, its middle at the origin), turned toward the
        // middle.
        static void BuildPointLight(Transform parent, string name, Vector3 position, Color color, float intensity,
            float range, int layer)
        {
            Light light = NewLight(parent, name, LightType.Point, color, intensity, layer);
            light.transform.SetPositionAndRotation(position, Quaternion.LookRotation(-position.normalized, Vector3.back));
            light.range = range;
            light.shadows = LightShadows.None;
        }

        static Light NewLight(Transform parent, string name, LightType type, Color color, float intensity, int layer)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var light = go.AddComponent<Light>();
            light.type = type;
            light.color = color;
            light.intensity = intensity;
            light.cullingMask = 1 << layer;
            return light;
        }

        // What glossy paint and bare metal reflect: a studio of soft lights over a dark room
        // (Art/Showcase/build_studio_reflections.py), placed where the studio lights shine from. The scene's own
        // reflections stay off, so the probe is the one source, and its bounds reach far past where a model is
        // shown or flies. Only the model's lit materials read it: the backdrop is unlit.
        static void BuildReflections(int layer)
        {
            var cubemap = AssetDatabase.LoadAssetAtPath<Cubemap>(ReflectionsPath);
            if (cubemap == null) Debug.LogError("Squadra: the Showcase's studio reflections (" + ReflectionsPath + ") are missing.");

            var probe = new GameObject("Studio Reflections").AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Custom;
            probe.customBakedTexture = cubemap;
            probe.size = new Vector3(1000f, 1000f, 1000f);
            probe.boxProjection = false;
            // Well under full, the studio's soft lights show on the paint's facets as a sheen, not as glare over
            // whole panels, and the Dart doesn't look wet as it turns.
            probe.intensity = 0.3f;
            probe.cullingMask = 1 << layer;
        }

        // Only the studio lights light the model: a dim, flat ambient and no sky.
        static void LightScene()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.04f, 0.045f, 0.065f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = null;
            RenderSettings.reflectionIntensity = 0f;
        }

        // What warps the model, beside the Showcase itself, with the shipped look and sounds.
        static ShowcaseWarp EnsureWarp(GameObject go)
        {
            if (!go.TryGetComponent(out SquadronWarp squadron)) squadron = go.AddComponent<SquadronWarp>();
            if (!go.TryGetComponent(out WarpSounds sounds)) sounds = go.AddComponent<WarpSounds>();
            WarpSoundTakes.Wire(sounds);
            if (!go.TryGetComponent(out ShowcaseWarp warp)) warp = go.AddComponent<ShowcaseWarp>();
            Wire(squadron, "look", AssetDatabase.LoadAssetAtPath<WarpLook>(WarpLookAsset.LookPath));
            Wire(squadron, "sounds", sounds);
            Wire(warp, "warp", squadron);
            return warp;
        }

        static ShowcasePanel BuildPanel()
        {
            var go = new GameObject("Panel");
            go.AddComponent<UIDocument>();
            return go.AddComponent<ShowcasePanel>();
        }

        // The panel is a UI document on the menu's panel settings, which scale the 1920 x 1080 layout.
        static void WirePanel(ShowcasePanel panel)
        {
            var layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(PanelLayoutPath);
            PanelSettings settings = SquadraMenuBuilder.EnsurePanel();
            if (layout == null || settings == null)
                Debug.LogError("Squadra: the Showcase panel layout (" + PanelLayoutPath + ") or the menu panel is missing.");

            var document = panel.GetComponent<UIDocument>();
            document.panelSettings = settings;
            document.visualTreeAsset = layout;
            EditorUtility.SetDirty(document);
            Wire(panel, "document", document);
        }
    }
}
