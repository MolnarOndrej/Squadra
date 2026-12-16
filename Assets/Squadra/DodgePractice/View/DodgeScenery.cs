using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// What Dodge Practice's Dart flies past, around the stage: a large distant planet, a small moon and a bright
    /// star, and rocks tumbling by below the lanes. It sets the scene and decides nothing.
    ///
    /// The planet is one of the game's own worlds, its globe drawn on a quad turned to the eye, large in the top-right
    /// corner and running a little past the frame's edges, clear of the lanes and the hints; the pause button may
    /// stand over it, drawn on top as the display is. It keeps its material's own light from the upper
    /// left, as it looks in the game, which the star up and to its left accounts for. The star is a glowing dot
    /// the bloom spreads, with a lens flare of its own: a warm glow round it, and no ghosts, which would cross the
    /// middle of the view where the Dart flies and pass for something there. Only the star flares, so no bright
    /// bolt casts a flare that could be taken for a threat. Six thin diffraction spikes and a faint corona stand
    /// round the star, none of them level, so no spike lies along a side lane's line, and it twinkles softly. A small
    /// moon, one of the game's own moon looks, hangs far off on the left, below the display's card, for depth; as the
    /// star sets, its night side takes a faint glow, the planet's light on it, so it reads as a moon in shadow.
    /// The rocks are broken stones (<see cref="RockShape"/>), cratered and cold gray, that grow out of the distance
    /// rather than appearing at once. The rocks keep to a band below the Dart, clear of the lanes, so nothing
    /// they do reads as a threat; each comes back ahead once it has passed the camera. A few large dark rocks sweep
    /// past round the frame's edges, above and below the lanes, where the stage leaves room, so none crosses a
    /// lane's line or a hint; they carry no warm color and give off no light, so none can pass for a threat or an Orb.
    ///
    /// The world flies past at its pace: 1 at the drill's base speed, more as the drill speeds up. It follows the
    /// speed new threats are launched at, easing toward it, so after a hit it slows over about a second rather than
    /// stopping short. The distant layer, the backdrop with the planet and the star, shifts very slightly with the
    /// Dart's moves and widens with the view's kicks as one, so nothing distant slides against anything else, and
    /// the Dart is seen to move against something distant. How the star's light falls on the planet and the moon,
    /// and how much of the star is up, is the orbit's (<see cref="DodgeOrbit"/>), which sets them through
    /// <see cref="Daylight"/> on these globes only, leaving the worlds' materials alone. Everything is made when the
    /// run starts; moving the rocks allocates nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DodgeScenery : MonoBehaviour
    {
        const int RockShapes = 6;
        const int LargeRockShapes = 4;
        const int SpikeTextureSize = 256;
        static readonly int BodyRadiusId = Shader.PropertyToID("_BodyRadius");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int LightDirId = Shader.PropertyToID("_LightDir");
        static readonly int AmbientId = Shader.PropertyToID("_Ambient");

        [Tooltip("Lends its glowing dot to the star.")]
        [SerializeField] DodgeEffects effects;
        [Tooltip("A world's surface material, drawing its globe on a quad: the planet.")]
        [SerializeField] Material planetMaterial;
        [Tooltip("A moon's surface material, drawing its globe on a quad: the small moon far off.")]
        [SerializeField] Material moonMaterial;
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

        [Header("Moon")]
        [Tooltip("Where the moon stands, from the Dart: far off on the left, below the display's card and above the "
            + "lanes.")]
        [SerializeField] Vector3 moonPosition = new Vector3(-30f, -11f, 48f);
        [SerializeField] float moonRadius = 1.3f;
        [Tooltip("How bright the moon's night side glows in the planet's light once the star has set: its material's "
            + "own night-side light by day, this at night.")]
        [SerializeField, Range(0f, 0.5f)] float planetshine = 0.14f;

        [Header("Star")]
        [SerializeField] Vector3 starPosition = new Vector3(-12f, 1.1f, 51.5f);
        [SerializeField] float starSize = 2.6f;
        [SerializeField, ColorUsage(false, true)] Color starColor = new Color(9f, 7f, 5f);
        [SerializeField, Range(0f, 2f)] float flareIntensity = 0.8f;
        [Tooltip("How far across the star's diffraction spikes reach.")]
        [SerializeField] float spikeSize = 10f;
        [SerializeField, ColorUsage(false, true)] Color spikeColor = new Color(1.4f, 1.2f, 1f);
        [Tooltip("How far across the star's faint corona reaches.")]
        [SerializeField] float coronaSize = 9f;
        [SerializeField, ColorUsage(false, true)] Color coronaColor = new Color(0.22f, 0.17f, 0.12f);
        [Tooltip("How much the star's spikes swell and shrink as it twinkles, from 0 for not at all.")]
        [SerializeField, Range(0f, 0.5f)] float twinkle = 0.08f;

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
        [Tooltip("How far a rock comes on from where it appears before it has grown to its full size.")]
        [SerializeField] float growDistance = 5f;

        [Header("Large rocks")]
        [SerializeField] int largeRockCount = 5;
        [SerializeField] Vector2 largeRockSize = new Vector2(0.3f, 0.8f);
        [Tooltip("How much darker than the small rocks the large ones are, so they stay in the background.")]
        [SerializeField, Range(0f, 1f)] float largeRockShade = 0.55f;
        [Tooltip("Where the large rocks come from ahead, and where they go behind the camera.")]
        [SerializeField] Vector2 largeRockRange = new Vector2(24f, -6f);

        DodgeStage stage;
        Transform planet;
        Transform moon;
        MeshRenderer planetRenderer;
        MeshRenderer moonRenderer;
        MaterialPropertyBlock light;
        MaterialPropertyBlock moonLight;
        float moonAmbient;
        LensFlareComponentSRP flare;
        Transform star;
        Transform spikes;
        Transform[] rocks;
        Vector3[] spins;
        Vector3[] sizes;
        Transform[] largeRocks;
        Vector3[] largeSpins;
        float[] largeSizes;
        double clock;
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
            planet = BuildGlobe("Planet", planetMaterial, quad, planetPosition, planetRadius, eye);
            if (moonMaterial != null) moon = BuildGlobe("Moon", moonMaterial, quad, moonPosition, moonRadius, eye);
            planetRenderer = planet.GetComponent<MeshRenderer>();
            moonRenderer = moon != null ? moon.GetComponent<MeshRenderer>() : null;
            light = new MaterialPropertyBlock();
            moonLight = new MaterialPropertyBlock();
            moonAmbient = moonMaterial != null && moonMaterial.HasProperty(AmbientId) ? moonMaterial.GetFloat(AmbientId) : 0f;
            GameObject glow = Glow("Star", quad, starPosition, starSize, starColor, eye);
            AddFlare(glow);
            star = glow.transform;
            BuildStarGlint(quad);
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
            clock += deltaTime;
            float travel = flightSpeed * pace * deltaTime;
            for (int i = 0; i < rocks.Length; i++)
            {
                Transform rock = rocks[i];
                Vector3 position = rock.localPosition;
                position.z -= travel;
                if (position.z < rockRange.y) position = RockPlace(rockRange.x);
                rock.localPosition = position;
                rock.localScale = sizes[i] * Grown(rockRange.x - position.z);
                rock.localRotation *= Quaternion.Euler(spins[i] * deltaTime);
            }

            for (int i = 0; i < largeRocks.Length; i++)
            {
                Transform rock = largeRocks[i];
                Vector3 position = rock.localPosition;
                position.z -= travel;
                if (position.z < largeRockRange.y) position = LargeRockPlace(largeSizes[i], largeRockRange.x);
                rock.localPosition = position;
                rock.localScale = Vector3.one * (largeSizes[i] * Grown(largeRockRange.x - position.z));
                rock.localRotation *= Quaternion.Euler(largeSpins[i] * deltaTime);
            }

            // The star twinkles: its spikes swell and shrink a little, on the drill's time.
            if (spikes != null)
            {
                float swell = 1f + twinkle * (0.6f * Mathf.Sin((float)(clock * 2.3d)) + 0.4f * Mathf.Sin((float)(clock * 5.1d + 1.7d)));
                spikes.localScale = Vector3.one * (spikeSize / Mathf.Max(0.01f, starSize) * swell);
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
                ShiftFar(moon, moonPosition, share);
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

        // How much of its full size a rock has grown to, <paramref name="come"/> on from where it appeared.
        float Grown(float come)
        {
            if (growDistance <= 0f) return 1f;
            float t = Mathf.Clamp01(come / growDistance);
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// Lights the planet and the moon from <paramref name="direction"/>, in their globes' own terms (right, up and
        /// toward the eye), and shows <paramref name="starUp"/> of the star, from 0, set and hidden, to 1, full: its
        /// glow, glint and flare shrink and dim with it.
        /// </summary>
        public void Daylight(Vector3 direction, float starUp)
        {
            if (planetRenderer == null) return;

            float up = Mathf.Clamp01(starUp);
            light.SetVector(LightDirId, direction);
            planetRenderer.SetPropertyBlock(light);
            if (moonRenderer != null)
            {
                // Planetshine: as the star sets, the planet's light shows on the moon's night side.
                moonLight.SetVector(LightDirId, direction);
                moonLight.SetFloat(AmbientId, Mathf.Lerp(moonAmbient, Mathf.Max(moonAmbient, planetshine), 1f - up));
                moonRenderer.SetPropertyBlock(moonLight);
            }

            if (star != null)
            {
                star.gameObject.SetActive(up > 0.01f);
                star.localScale = Vector3.one * (starSize * Mathf.Lerp(0.35f, 1f, up));
            }

            if (flare != null) flare.intensity = flareIntensity * up;
        }

        // The globe fills the material's body radius of its quad, so the quad is sized to give it the world's radius.
        Transform BuildGlobe(string name, Material material, Mesh quad, Vector3 position, float radius, Vector3 eye)
        {
            var globe = new GameObject(name);
            globe.transform.SetParent(transform, false);
            globe.transform.SetLocalPositionAndRotation(position, Quaternion.LookRotation(position - eye, Vector3.up));
            float body = material.HasProperty(BodyRadiusId) ? Mathf.Max(0.1f, material.GetFloat(BodyRadiusId)) : 1f;
            globe.transform.localScale = Vector3.one * (radius * 2f / body);

            globe.AddComponent<MeshFilter>().sharedMesh = quad;
            var renderer = globe.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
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

            flare = star.AddComponent<LensFlareComponentSRP>();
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
            GameObject go = Quad(name, quad, effects.Glow(color), transform);
            go.transform.SetLocalPositionAndRotation(position, Quaternion.LookRotation(position - eye, Vector3.up));
            go.transform.localScale = Vector3.one * size;
            return go;
        }

        // A quad drawn with <paramref name="material"/> under <paramref name="parent"/>, turned as it is.
        static GameObject Quad(string name, Mesh quad, Material material, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = quad;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }

        // The star's glint, riding with it: thin diffraction spikes and a faint corona. The spikes stand at 30, 90
        // and 150 degrees, so none lies level, where it could be read as a side lane's laser.
        void BuildStarGlint(Mesh quad)
        {
            float size = Mathf.Max(0.01f, starSize);
            GameObject corona = Quad("Corona", quad, effects.Glow(coronaColor), star);
            corona.transform.localScale = Vector3.one * (coronaSize / size);
            GameObject glint = Quad("Spikes", quad, effects.Glow(spikeColor, SpikeTexture()), star);
            spikes = glint.transform;
            spikes.localScale = Vector3.one * (spikeSize / size);
        }

        // Six thin rays from the middle, each fading along its length, on a soft core.
        static Texture2D SpikeTexture()
        {
            var texture = new Texture2D(SpikeTextureSize, SpikeTextureSize, TextureFormat.RGBA32, false)
            {
                name = "Dodge Star Spikes",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };

            var pixels = new Color32[SpikeTextureSize * SpikeTextureSize];
            float half = (SpikeTextureSize - 1) * 0.5f;
            var rays = new Vector2[3];
            for (int r = 0; r < rays.Length; r++)
            {
                float angle = (30f + r * 60f) * Mathf.Deg2Rad;
                rays[r] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }

            for (int y = 0; y < SpikeTextureSize; y++)
                for (int x = 0; x < SpikeTextureSize; x++)
                {
                    var p = new Vector2((x - half) / half, (y - half) / half);
                    float along = p.magnitude;
                    float light = 0f;
                    foreach (Vector2 ray in rays)
                    {
                        float across = Mathf.Abs(p.x * ray.y - p.y * ray.x);
                        float width = 0.006f + 0.01f * (1f - along);
                        light += Mathf.Exp(-(across / width) * (across / width)) * Mathf.Pow(Mathf.Clamp01(1f - along), 2.2f);
                    }

                    light += 0.25f * Mathf.Exp(-along * along * 60f);
                    pixels[y * SpikeTextureSize + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(light)));
                }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        void BuildRocks()
        {
            var shapes = new Mesh[RockShapes];
            for (int i = 0; i < shapes.Length; i++)
                shapes[i] = RockShape.Make(i, 3);

            rocks = new Transform[Mathf.Max(0, rockCount)];
            spins = new Vector3[rocks.Length];
            sizes = new Vector3[rocks.Length];
            for (int i = 0; i < rocks.Length; i++)
            {
                var go = new GameObject("Rock " + i);
                go.transform.SetParent(transform, false);
                go.transform.localPosition = RockPlace(Mathf.Lerp(rockRange.x, rockRange.y, (i + 0.5f) / rocks.Length));
                go.transform.localRotation = Random.rotationUniform;
                sizes[i] = new Vector3(Random.Range(0.8f, 1.2f), Random.Range(0.8f, 1.1f), Random.Range(0.8f, 1.3f))
                    * Random.Range(rockSize.x, rockSize.y);
                go.transform.localScale = sizes[i] * Grown(rockRange.x - go.transform.localPosition.z);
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
            var shapes = new Mesh[LargeRockShapes];
            for (int i = 0; i < shapes.Length; i++)
                shapes[i] = RockShape.Make(i + RockShapes, 4);

            var block = new MaterialPropertyBlock();
            Color shade = rockMaterial.HasProperty(BaseColorId) ? rockMaterial.GetColor(BaseColorId) : Color.gray;
            block.SetColor(BaseColorId, shade * largeRockShade);

            largeRocks = new Transform[Mathf.Max(0, largeRockCount)];
            largeSpins = new Vector3[largeRocks.Length];
            largeSizes = new float[largeRocks.Length];
            for (int i = 0; i < largeRocks.Length; i++)
            {
                var go = new GameObject("Large Rock " + i);
                go.transform.SetParent(transform, false);
                float size = Random.Range(largeRockSize.x, largeRockSize.y);
                largeSizes[i] = size;
                go.transform.localPosition = LargeRockPlace(size,
                    Mathf.Lerp(largeRockRange.x, largeRockRange.y, (i + 0.5f) / largeRocks.Length));
                go.transform.localScale = Vector3.one * (size * Grown(largeRockRange.x - go.transform.localPosition.z));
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
