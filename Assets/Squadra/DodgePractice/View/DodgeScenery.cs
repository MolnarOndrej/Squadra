using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// What Dodge Practice's Dart flies past, around the stage: a distant planet lit from the side by a bright
    /// star, and rocks tumbling by below the lanes. It sets the scene and decides nothing.
    ///
    /// The planet is one of the game's own worlds, its globe drawn on a quad turned to the eye and lit from where the
    /// star stands, so it shows a lit side and a night side whatever lights the Dart. The star is a glowing dot
    /// the bloom spreads, with a lens flare of its own: a warm glow round it, and no ghosts, which would cross the
    /// middle of the view where the Dart flies and pass for something there. Only the star flares, so no bright
    /// bolt casts a flare that could be taken for a threat. The rocks keep to a band below the Dart, clear of the lanes, so nothing
    /// they do reads as a threat; each comes back ahead once it has passed the camera. Everything is made when the
    /// run starts; moving the rocks allocates nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DodgeScenery : MonoBehaviour
    {
        const int RockShapes = 3;
        static readonly int BodyRadiusId = Shader.PropertyToID("_BodyRadius");
        static readonly int LightDirId = Shader.PropertyToID("_LightDir");

        [Tooltip("Lends its glowing dot to the star.")]
        [SerializeField] DodgeEffects effects;
        [Tooltip("A world's surface material, drawing its globe on a quad: the planet.")]
        [SerializeField] Material planetMaterial;
        [Tooltip("A lit material for the rocks.")]
        [SerializeField] Material rockMaterial;

        [Header("Planet")]
        [Tooltip("Where the planet stands, from the Dart: off to the right, clear of the lanes and the pause button.")]
        [SerializeField] Vector3 planetPosition = new Vector3(25f, -20f, 42f);
        [SerializeField] float planetRadius = 3f;

        [Header("Star")]
        [SerializeField] Vector3 starPosition = new Vector3(-12f, -12f, 48f);
        [SerializeField] float starSize = 2.6f;
        [SerializeField, ColorUsage(false, true)] Color starColor = new Color(9f, 7f, 5f);
        [SerializeField, Range(0f, 2f)] float flareIntensity = 0.8f;

        [Header("Rocks")]
        [SerializeField] int rockCount = 9;
        [Tooltip("How fast the rocks pass, as the Dart's speed past them.")]
        [SerializeField] float flightSpeed = 6f;
        [SerializeField] Vector2 rockSize = new Vector2(0.06f, 0.22f);
        [Tooltip("How far out to either side the rocks pass.")]
        [SerializeField] float rockSpread = 7f;
        [Tooltip("The band below the Dart the rocks keep to: from this far below it…")]
        [SerializeField] float rockTop = 1.3f;
        [Tooltip("…to this far below it.")]
        [SerializeField] float rockBottom = 5f;
        [Tooltip("How far either side of the lane from below the rocks keep off.")]
        [SerializeField] float rockClear = 1.2f;
        [Tooltip("Where the rocks come from ahead, and where they go behind the camera.")]
        [SerializeField] Vector2 rockRange = new Vector2(16f, -6f);

        Transform[] rocks;
        Vector3[] spins;

        /// <summary>Makes the planet, the star and the rocks, the glows turned to <paramref name="view"/>.</summary>
        public void Build(Camera view)
        {
            if (effects == null || planetMaterial == null || rockMaterial == null)
            {
                Debug.LogError("Squadra: Dodge Practice's scenery is missing its effects or materials. "
                    + "Run Squadra > Build Dodge Practice Scene.", this);
                enabled = false;
                return;
            }

            Vector3 eye = view != null ? transform.InverseTransformPoint(view.transform.position) : Vector3.zero;
            Mesh quad = BuildQuad();
            BuildPlanet(quad, eye);
            GameObject star = Glow("Star", quad, starPosition, starSize, starColor, eye);
            AddFlare(star);
            BuildRocks();
        }

        /// <summary>Moves the rocks on by <paramref name="deltaTime"/> seconds of the drill.</summary>
        public void Advance(float deltaTime)
        {
            if (rocks == null) return;

            for (int i = 0; i < rocks.Length; i++)
            {
                Transform rock = rocks[i];
                Vector3 position = rock.localPosition;
                position.z -= flightSpeed * deltaTime;
                if (position.z < rockRange.y) position = RockPlace(rockRange.x);
                rock.localPosition = position;
                rock.localRotation *= Quaternion.Euler(spins[i] * deltaTime);
            }
        }

        // ------------------------------------------------------------------ building

        // The globe fills the material's body radius of its quad, so the quad is sized to give it the planet's.
        // The material is a copy, lit from the star as the planet sees it in the quad's own frame: x right and
        // y up as the eye sees it, z toward the eye.
        void BuildPlanet(Mesh quad, Vector3 eye)
        {
            var planet = new GameObject("Planet");
            planet.transform.SetParent(transform, false);
            planet.transform.SetLocalPositionAndRotation(planetPosition, Quaternion.LookRotation(planetPosition - eye, Vector3.up));
            var material = new Material(planetMaterial) { name = "Dodge Planet" };
            float body = material.HasProperty(BodyRadiusId) ? Mathf.Max(0.1f, material.GetFloat(BodyRadiusId)) : 1f;
            planet.transform.localScale = Vector3.one * (planetRadius * 2f / body);

            Vector3 towardStar = planet.transform.InverseTransformDirection(
                transform.TransformDirection((starPosition - planetPosition).normalized));
            material.SetVector(LightDirId, new Vector4(towardStar.x, towardStar.y, -towardStar.z, 0f));

            planet.AddComponent<MeshFilter>().sharedMesh = quad;
            var renderer = planet.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        // The star's flare, drawn by the post-processing: a warm glow on the star.
        void AddFlare(GameObject star)
        {
            var data = ScriptableObject.CreateInstance<LensFlareDataSRP>();
            data.name = "Dodge Star Flare";
            data.elements = new[]
            {
                new LensFlareDataElementSRP
                {
                    flareType = SRPLensFlareType.Circle,
                    uniformScale = 0.45f,
                    tint = new Color(1f, 0.82f, 0.55f, 0.5f),
                    fallOff = 1f,
                    blendMode = SRPLensFlareBlendMode.Additive,
                },
            };

            var flare = star.AddComponent<LensFlareComponentSRP>();
            flare.lensFlareData = data;
            flare.intensity = flareIntensity;
            flare.attenuationByLightShape = false;
            flare.useOcclusion = false;
            flare.maxAttenuationDistance = 1000f;
            flare.maxAttenuationScale = 1000f;
        }

        // A soft glowing dot, a quad turned to face the eye.
        GameObject Glow(string name, Mesh quad, Vector3 position, float size, Color color, Vector3 eye)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.SetLocalPositionAndRotation(position, Quaternion.LookRotation(position - eye, Vector3.up));
            go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = quad;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = effects.Glow(color);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }

        void BuildRocks()
        {
            var shapes = new Mesh[RockShapes];
            for (int i = 0; i < shapes.Length; i++)
                shapes[i] = RockShape(i);

            rocks = new Transform[Mathf.Max(0, rockCount)];
            spins = new Vector3[rocks.Length];
            for (int i = 0; i < rocks.Length; i++)
            {
                var go = new GameObject("Rock " + i);
                go.transform.SetParent(transform, false);
                go.transform.localPosition = RockPlace(Mathf.Lerp(rockRange.x, rockRange.y, (i + 0.5f) / rocks.Length));
                go.transform.localRotation = Random.rotationUniform;
                go.transform.localScale = new Vector3(Random.Range(0.8f, 1.2f), Random.Range(0.6f, 1f), Random.Range(0.8f, 1.3f))
                    * Random.Range(rockSize.x, rockSize.y);
                go.AddComponent<MeshFilter>().sharedMesh = shapes[i % shapes.Length];
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = rockMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                rocks[i] = go.transform;
                spins[i] = Random.onUnitSphere * Random.Range(20f, 70f);
            }
        }

        // Somewhere in the band below the Dart, off the lane from below, at <paramref name="ahead"/>.
        Vector3 RockPlace(float ahead)
        {
            float side = Random.Range(rockClear, rockSpread) * (Random.value < 0.5f ? -1f : 1f);
            return new Vector3(side, -Random.Range(rockTop, rockBottom), ahead);
        }

        // A lumpy rock: the built-in sphere pushed in and out by noise, faceted by its fresh normals.
        static Mesh RockShape(int seed)
        {
            Mesh source = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            var mesh = Instantiate(source);
            mesh.name = "Dodge Rock " + seed;
            Vector3[] vertices = mesh.vertices;
            float offset = seed * 17.3f;
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 v = vertices[i];
                float lump = Mathf.PerlinNoise(v.x * 3f + offset, v.y * 3f + v.z * 2f + offset)
                    + 0.5f * Mathf.PerlinNoise(v.z * 7f + offset, v.x * 7f - v.y * 5f);
                vertices[i] = v * (0.65f + 0.5f * lump);
            }

            mesh.vertices = vertices;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // A unit quad facing -Z, white in its vertex colors, for the glows.
        static Mesh BuildQuad()
        {
            var mesh = new Mesh
            {
                name = "Dodge Glow",
                vertices = new[]
                {
                    new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                    new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f),
                },
                uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) },
                colors = new[] { Color.white, Color.white, Color.white, Color.white },
                triangles = new[] { 0, 2, 1, 2, 3, 1 },
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
