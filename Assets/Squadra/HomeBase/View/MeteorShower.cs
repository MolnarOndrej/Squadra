using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

namespace Squadra
{
    /// <summary>
    /// The meteor shower behind the Evasion Field: a broad river of tumbling rocks, in the shapes Dodge Practice's
    /// Dart flies past, streaming along this object's forward axis and starting over at its head. Most are small, a few
    /// are large, and none has any fire. Runs on real time and allocates nothing as it flies.
    /// </summary>
    public sealed class MeteorShower : MonoBehaviour
    {
        const int Shapes = 6;
        const int ShapeDetail = 3;

        struct Rock
        {
            public Vector3 Offset;
            public float Along;
            public float Speed;
            public float Size;
            public Vector3 Axis;
            public float Spin;
            public float Turned;
        }

        [Tooltip("The rocks' material; it has to allow GPU instancing.")]
        [SerializeField] Material rockMaterial;
        [Range(1, 600)]
        [SerializeField] int rocks = 170;
        [Tooltip("How far the shower runs.")]
        [Min(1f)]
        [SerializeField] float length = 90f;
        [Tooltip("Half its width and half its height at the head.")]
        [SerializeField] Vector2 spread = new Vector2(7f, 3.2f);
        [Tooltip("Its width at the tail as a share of that at the head.")]
        [Range(0f, 1f)]
        [SerializeField] float taper = 0.55f;
        [Tooltip("The clear lane through its middle, where a Dart practices.")]
        [Min(0f)]
        [SerializeField] float clearRadius = 1.6f;
        [Tooltip("Units a second.")]
        [Min(0f)]
        [SerializeField] float speed = 1.1f;
        [SerializeField] Vector2 sizes = new Vector2(0.12f, 2.1f);
        [Tooltip("How rare large rocks are: 1 as many as small ones, higher fewer.")]
        [Min(1f)]
        [SerializeField] float smallness = 5f;
        [SerializeField] int seed = 7;

        Mesh[] shapes;
        Rock[][] flying;
        Matrix4x4[][] places;

        void Start()
        {
            if (rockMaterial == null)
            {
                Debug.LogError("Squadra: the meteor shower has no rock material. Run Squadra > Build Base of Operations Scene.", this);
                enabled = false;
                return;
            }

            var random = new Random(seed);
            shapes = new Mesh[Shapes];
            flying = new Rock[Shapes][];
            places = new Matrix4x4[Shapes][];
            for (int s = 0; s < Shapes; s++)
            {
                shapes[s] = RockShape.Make(seed + s, ShapeDetail);
                int count = Mathf.Max(1, rocks / Shapes);
                flying[s] = new Rock[count];
                places[s] = new Matrix4x4[count];
                for (int i = 0; i < count; i++) flying[s][i] = NewRock(random);
            }
        }

        Rock NewRock(Random random)
        {
            float size = Mathf.Lerp(sizes.x, sizes.y, Mathf.Pow((float)random.NextDouble(), smallness));
            float angle = Range(random, 0f, 2f * Mathf.PI);
            float out2 = Mathf.Sqrt((float)random.NextDouble());
            var offset = new Vector3(Mathf.Cos(angle) * out2 * spread.x, Mathf.Sin(angle) * out2 * spread.y);
            float clear = clearRadius + size * 0.6f;
            if (offset.magnitude < clear) offset = (offset.sqrMagnitude > 0.0001f ? offset.normalized : Vector3.up) * clear;
            return new Rock
            {
                Offset = offset,
                Along = Range(random, 0f, 1f),
                Speed = speed * Range(random, 0.75f, 1.3f),
                Size = size,
                Axis = new Vector3(Range(random, -1f, 1f), Range(random, -1f, 1f), Range(random, -1f, 1f)).normalized,
                Spin = Range(random, 6f, 30f) / Mathf.Max(0.5f, size),
                Turned = Range(random, 0f, 360f),
            };
        }

        static float Range(Random random, float from, float to) => from + (to - from) * (float)random.NextDouble();

        void Update()
        {
            if (shapes == null) return;

            float step = Time.unscaledDeltaTime;
            Matrix4x4 head = transform.localToWorldMatrix;
            var how = new RenderParams(rockMaterial)
            {
                worldBounds = new Bounds(transform.position, Vector3.one * length * 4f),
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
            };
            for (int s = 0; s < shapes.Length; s++)
            {
                Rock[] group = flying[s];
                Matrix4x4[] at = places[s];
                for (int i = 0; i < group.Length; i++)
                {
                    ref Rock rock = ref group[i];
                    rock.Along = Mathf.Repeat(rock.Along + rock.Speed * step / length, 1f);
                    rock.Turned = Mathf.Repeat(rock.Turned + rock.Spin * step, 360f);
                    // Grows out of nothing at the head and shrinks away at the tail, so none pops in or out.
                    float shown = Mathf.Clamp01(Mathf.Min(rock.Along, 1f - rock.Along) * 14f);
                    at[i] = head * Matrix4x4.TRS(rock.Offset * Mathf.Lerp(1f, taper, rock.Along) + Vector3.forward * (rock.Along * length),
                        Quaternion.AngleAxis(rock.Turned, rock.Axis), Vector3.one * (rock.Size * shown + 0.0001f));
                }

                Graphics.RenderMeshInstanced(how, shapes[s], 0, at);
            }
        }

        void OnDestroy()
        {
            if (shapes == null) return;
            foreach (Mesh shape in shapes) Destroy(shape);
        }
    }
}
