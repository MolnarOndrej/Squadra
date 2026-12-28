using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// What Dodge Practice's Dart flies past: the meteor shower of the base it practices by, and rocks of that shower
    /// tumbling by close to it. It sets the scene and decides nothing. The sky, the base in the distance and the light are
    /// the scene's own.
    ///
    /// The rocks close by are broken stones (<see cref="RockShape"/>), cratered and cold gray, that grow out of the
    /// distance rather than appearing at once. The small ones keep to a band below the Dart, clear of the lanes, so
    /// nothing they do reads as a threat; each comes back ahead once it has passed the camera. A few large dark rocks
    /// sweep past round the frame's edges, above and below the lanes, where the stage leaves room, so none crosses a
    /// lane's line or a hint; they carry no warm color and give off no light, so none can pass for a threat or an Orb.
    ///
    /// The world flies past at its pace: 1 at the drill's base speed, more as the drill speeds up. It follows the
    /// speed new threats are launched at, easing toward it, so after a hit it slows over about a second rather than
    /// stopping short. The shower passes at the same speed and in the drill's time too. Everything is made when the run
    /// starts; moving the rocks allocates nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DodgeScenery : MonoBehaviour
    {
        const int RockShapes = 6;
        const int LargeRockShapes = 4;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("The shower that passes the base, which the Dart practices beside.")]
        [SerializeField] MeteorShower shower;
        [Tooltip("A lit material for the rocks.")]
        [SerializeField] Material rockMaterial;

        [Header("Pace")]
        [Tooltip("Seconds the world's pace takes to catch up with the drill's: about three times this to settle.")]
        [SerializeField] float paceEaseSeconds = 0.3f;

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
        Transform[] rocks;
        Vector3[] spins;
        Vector3[] sizes;
        Transform[] largeRocks;
        Vector3[] largeSpins;
        float[] largeSizes;
        float pace = 1f;
        float paceSpeed;

        /// <summary>The world's pace now: 1 at the drill's base speed.</summary>
        public float Pace => pace;

        /// <summary>Makes the rocks round <paramref name="room"/>, the large ones where it leaves room.</summary>
        public void Build(DodgeStage room)
        {
            stage = room;
            if (shower == null || rockMaterial == null)
            {
                Debug.LogError("Squadra: Dodge Practice's scenery is missing its shower or its rocks' material. "
                    + "Run Squadra > Build Dodge Practice Scene.", this);
                enabled = false;
                return;
            }

            shower.TakeClock();
            BuildRocks();
            BuildLargeRocks();
        }

        /// <summary>
        /// Moves the world on by <paramref name="deltaTime"/> seconds of the drill, its pace easing toward
        /// <paramref name="drillPace"/>, the drill's speed over its base.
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

            shower.Pass(travel, deltaTime);
        }

        // ------------------------------------------------------------------ building

        // How much of its full size a rock has grown to, <paramref name="come"/> on from where it appeared.
        float Grown(float come)
        {
            if (growDistance <= 0f) return 1f;
            float t = Mathf.Clamp01(come / growDistance);
            return t * t * (3f - 2f * t);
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
    }
}
