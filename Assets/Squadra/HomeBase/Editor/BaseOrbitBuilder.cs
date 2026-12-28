using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Squadra.EditorTools.SceneWiring;

namespace Squadra.EditorTools
{
    /// <summary>
    /// What the scenes set at the base have in common: the sky with Aureole below, the light, the wheel the places stand on
    /// and the meteor shower passing by, all in the same place in each. Every scene keeps the values tuned in it, so a change
    /// made by hand in one is made in the others too; a test compares them (<c>BaseOrbitTests</c>).
    /// </summary>
    static class BaseOrbitBuilder
    {
        /// <summary>The scene's wheel, stood there if it isn't yet.</summary>
        internal static Transform EnsureWheel()
        {
            GameObject wheel = GameObject.Find("Wheel");
            if (wheel != null) return wheel.transform;

            wheel = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(HomeBaseAssets.WheelPath));
            wheel.name = "Wheel";
            return wheel.transform;
        }

        /// <summary>The scene's shower, made if there is none. It passes near the Evasion Field, whether that is open or not.</summary>
        internal static MeteorShower EnsureShower()
        {
            var shower = Object.FindAnyObjectByType<MeteorShower>();
            if (shower != null) return shower;

            shower = new GameObject("Meteor Shower").AddComponent<MeteorShower>();
            shower.transform.SetPositionAndRotation(new Vector3(22.2f, 11f, 13.1f),
                Quaternion.LookRotation(new Vector3(-0.222f, -0.317f, 0.922f)));
            Wire(shower, "rockMaterial", HomeBaseAssets.LoadMaterial("MeteorRock"));
            return shower;
        }

        // The star low on the left, from where it lights the clouds too: tops and left sides are bright and warm while the
        // fronts fall into shade, so forms turn. A cool light grazing the base from behind on the right keeps its dark
        // sides apart from the night side of the planet. bake.py bakes the star's bounced light from the same side
        // (STAR_LIGHT in layout.py), so the two change together.
        internal static void BuildLights()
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

        // Light from all round: a little cool sky above, and the warm glow of the clouds from below.
        internal static void LightScene()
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
            return AssetDatabase.LoadAssetAtPath<Texture>(path);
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
    }
}
