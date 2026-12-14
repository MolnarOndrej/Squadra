using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// What Dodge Practice's Dart flies past, around the stage: a large distant planet and a bright
    /// star, and rocks tumbling by below the lanes. It sets the scene and decides nothing.
    ///
    /// The planet is one of the game's own worlds, its globe drawn on a quad turned to the eye, large in the top-right
    /// corner and running a little past the frame's edges, clear of the lanes and the hints; the pause button may
    /// stand over it, drawn on top as the display is. It keeps its material's own light from the upper
    /// left, as it looks in the game, which the star up and to its left accounts for. The star is a glowing dot
    /// the bloom spreads, with a lens flare of its own: a warm glow round it, and no ghosts, which would cross the
    /// middle of the view where the Dart flies and pass for something there. Only the star flares, so no bright
    /// bolt casts a flare that could be taken for a threat. The rocks keep to a band below the Dart, clear of the lanes, so nothing
    /// they do reads as a threat; each comes back ahead once it has passed the camera. A few large dark rocks sweep
    /// past round the frame's edges, above and below the lanes, where the stage leaves room, so none crosses a
    /// lane's line or a hint; they carry no warm color and give off no light, so none can pass for a threat or an Orb.
    ///
    /// The world flies past at its pace: 1 at the drill's base speed, more as the drill speeds up. It follows the
    /// speed new threats are launched at, easing toward it, so after a hit it slows over about a second rather than
    /// stopping short. The distant layer, the backdrop with the planet and the star, shifts very slightly with the
    /// Dart's moves and widens with the view's kicks as one, so nothing distant slides against anything else, and
    /// the Dart is seen to move against something distant. Everything is made when the run starts; moving the rocks
    /// allocates nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DodgeScenery : MonoBehaviour
    {
        const int RockShapes = 3;
        static readonly int BodyRadiusId = Shader.PropertyToID("_BodyRadius");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("Lends its glowing dot to the star.")]
        [SerializeField] DodgeEffects effects;
        [Tooltip("A world's surface material, drawing its globe on a quad: the planet.")]
        [SerializeField] Material planetMaterial;
        [Tooltip("A lit material for the rocks.")]
        [SerializeField] Material rockMaterial;

        [Tooltip("The backdrop's camera, drifted with the Dart's moves for parallax.")]
        [SerializeField] CameraRig backdrop;

        [Header("Pace")]
        [Tooltip("Seconds the world's pace takes to catch up with the drill's: about three times this to settle.")]
        [SerializeField] float paceEaseSeconds = 0.3f;
        [Tooltip("How far the backdrop drifts, in its own units, for each unit the Dart moves.")]
        [SerializeField] float backdropDrift = 0.25f;

        [Header("Planet")]
        [Tooltip("Where the planet stands, from the Dart: filling the top-right corner of the view, clear of the lanes "
            + "and the hints; the pause button may stand over it.")]
        [SerializeField] Vector3 planetPosition = new Vector3(32f, 0.17f, 45.8f);
        [SerializeField] float planetRadius = 7f;

        [Header("Star")]
        [SerializeField] Vector3 starPosition = new Vector3(-12f, 1.1f, 51.5f);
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

        [Header("Large rocks")]
        [SerializeField] int largeRockCount = 5;
        [SerializeField] Vector2 largeRockSize = new Vector2(0.3f, 0.8f);
        [Tooltip("How much darker than the small rocks the large ones are, so they stay in the background.")]
        [SerializeField, Range(0f, 1f)] float largeRockShade = 0.55f;
        [Tooltip("Where the large rocks come from ahead, and where they go behind the camera.")]
        [SerializeField] Vector2 largeRockRange = new Vector2(24f, -6f);

        DodgeStage stage;
        Transform planet;
        Transform star;
        Transform[] rocks;
        Vector3[] spins;
        Transform[] largeRocks;
        Vector3[] largeSpins;
        float pace = 1f;
        float paceSpeed;
        float restTan;

        /// <summary>The world's pace now: 1 at the drill's base speed.</summary>
        public float Pace => pace;

        /// <summary>
        /// Makes the planet, the star and the rocks round <paramref name="room"/>, the glows turned to its view,
        /// the large rocks where it leaves room.
        /// </summary>
        public void Build(DodgeStage room)
        {
            stage = room;
            Camera view = room != null ? room.View : null;
            if (view != null) restTan = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad);
            if (effects == null || planetMaterial == null || rockMaterial == null)
            {
                Debug.LogError("Squadra: Dodge Practice's scenery is missing its effects or materials. "
                    + "Run Squadra > Build Dodge Practice Scene.", this);
                enabled = false;
                return;
            }

            Vector3 eye = view != null ? transform.InverseTransformPoint(view.transform.position) : Vector3.zero;
            Mesh quad = BuildQuad();
            planet = BuildPlanet(quad, eye);
            GameObject glow = Glow("Star", quad, starPosition, starSize, starColor, eye);
            AddFlare(glow);
            star = glow.transform;
            BuildRocks();
            BuildLargeRocks();
        }

        /// <summary>
        /// Moves the world on by <paramref name="deltaTime"/> seconds of the drill, its pace easing toward
        /// <paramref name="drillPace"/>, the drill's speed over its base, and drifts the backdrop with the Dart.
        /// </summary>
        public void Advance(float deltaTime, float drillPace)
        {
            if (rocks == null) return;

            if (deltaTime > 0f)
                pace = Mathf.SmoothDamp(pace, drillPace, ref paceSpeed, paceEaseSeconds, Mathf.Infinity, deltaTime);
            float travel = flightSpeed * pace * deltaTime;
            for (int i = 0; i < rocks.Length; i++)
            {
                Transform rock = rocks[i];
                Vector3 position = rock.localPosition;
                position.z -= travel;
                if (position.z < rockRange.y) position = RockPlace(rockRange.x);
                rock.localPosition = position;
                rock.localRotation *= Quaternion.Euler(spins[i] * deltaTime);
            }

            for (int i = 0; i < largeRocks.Length; i++)
            {
                Transform rock = largeRocks[i];
                Vector3 position = rock.localPosition;
                position.z -= travel;
                if (position.z < largeRockRange.y) position = LargeRockPlace(rock.localScale.x, largeRockRange.x);
                rock.localPosition = position;
                rock.localRotation *= Quaternion.Euler(largeSpins[i] * deltaTime);
            }

            if (backdrop != null && stage != null)
            {
                Vector3 dart = stage.DartOffset;
                Vector2 drift = new Vector2(dart.x, dart.y) * backdropDrift;
                backdrop.Drift = drift;

                // The backdrop widens as the drill's view does with each kick, as one lens would.
                Camera view = stage.View;
                float zoom = view != null && restTan > 0f ? Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) / restTan : 1f;
                backdrop.Zoom = zoom;

                // The backdrop slides by the drift's share of what it shows; the planet and the star slide as far
                // on screen, so the distant layer moves as one.
                float height = backdrop.View.height * zoom;
                Vector2 share = height > 0f ? drift / height : Vector2.zero;
                ShiftFar(planet, planetPosition, share);
                ShiftFar(star, starPosition, share);
            }
        }

        // Puts something distant at <paramref name="home"/>, slid the other way to the backdrop's drift by
        // <paramref name="share"/> of the view's height, as far as the backdrop slides on screen.
        void ShiftFar(Transform far, Vector3 home, Vector2 share)
        {
            Camera view = stage.View;
            if (far == null || view == null) return;

            Transform eye = view.transform;
            Vector3 at = transform.TransformPoint(home);
            float depth = Vector3.Dot(at - eye.position, eye.forward);
            float height = 2f * depth * Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad);
            far.position = at - (eye.right * share.x + eye.up * share.y) * height;
        }

        void OnDisable()
        {
            if (backdrop == null) return;

            backdrop.Drift = Vector2.zero;
            backdrop.Zoom = 1f;
        }

        // ------------------------------------------------------------------ building

        // The globe fills the material's body radius of its quad, so the quad is sized to give it the planet's.
        Transform BuildPlanet(Mesh quad, Vector3 eye)
        {
            var globe = new GameObject("Planet");
            globe.transform.SetParent(transform, false);
            globe.transform.SetLocalPositionAndRotation(planetPosition, Quaternion.LookRotation(planetPosition - eye, Vector3.up));
            float body = planetMaterial.HasProperty(BodyRadiusId) ? Mathf.Max(0.1f, planetMaterial.GetFloat(BodyRadiusId)) : 1f;
            globe.transform.localScale = Vector3.one * (planetRadius * 2f / body);

            globe.AddComponent<MeshFilter>().sharedMesh = quad;
            var renderer = globe.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = planetMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return globe.transform;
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

        // Large, dark and slow to turn, spread along their range, each its own shape and size.
        void BuildLargeRocks()
        {
            var shapes = new Mesh[RockShapes];
            for (int i = 0; i < shapes.Length; i++)
                shapes[i] = RockShape(i + RockShapes);

            var block = new MaterialPropertyBlock();
            Color shade = rockMaterial.HasProperty(BaseColorId) ? rockMaterial.GetColor(BaseColorId) : Color.gray;
            block.SetColor(BaseColorId, shade * largeRockShade);

            largeRocks = new Transform[Mathf.Max(0, largeRockCount)];
            largeSpins = new Vector3[largeRocks.Length];
            for (int i = 0; i < largeRocks.Length; i++)
            {
                var go = new GameObject("Large Rock " + i);
                go.transform.SetParent(transform, false);
                float size = Random.Range(largeRockSize.x, largeRockSize.y);
                go.transform.localScale = Vector3.one * size;
                go.transform.localPosition = LargeRockPlace(size,
                    Mathf.Lerp(largeRockRange.x, largeRockRange.y, (i + 0.5f) / largeRocks.Length));
                go.transform.localRotation = Random.rotationUniform;
                go.AddComponent<MeshFilter>().sharedMesh = shapes[i % shapes.Length];
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = rockMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.SetPropertyBlock(block);
                largeRocks[i] = go.transform;
                largeSpins[i] = Random.onUnitSphere * Random.Range(6f, 20f);
            }
        }

        // Where the stage leaves room for a rock <paramref name="size"/> across, at <paramref name="ahead"/>.
        Vector3 LargeRockPlace(float size, float ahead)
        {
            Vector2 across = stage != null ? stage.ClearPoint(size * 0.6f) : new Vector2(rockSpread, 0f);
            return new Vector3(across.x, across.y, ahead);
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
