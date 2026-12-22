using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// The main engine's flame of a Dart's close-up model: the volume its look's flame material fills with glowing gas
    /// (<c>Squadra/DartFlame</c>), standing in the nozzle and rolling with the body. Made with the model rather than
    /// exported, as the exhaust's particles are, and kept unlit and without a size until it is first drawn, as the
    /// model's plumes are: a scene that measures the model as it comes in measures the Dart alone.
    /// </summary>
    public sealed class EngineFlame
    {
        static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        static readonly int LengthId = Shader.PropertyToID("_Length");
        static readonly int WidthId = Shader.PropertyToID("_Width");
        static readonly int PowerId = Shader.PropertyToID("_Power");
        static readonly int FlickerId = Shader.PropertyToID("_Flicker");
        static readonly int EdgeColorId = Shader.PropertyToID("_EdgeColor");
        static readonly int BendId = Shader.PropertyToID("_Bend");
        static readonly int WaveId = Shader.PropertyToID("_Wave");
        static readonly int SeedId = Shader.PropertyToID("_Seed");
        static readonly int OwnClockId = Shader.PropertyToID("_OwnClock");
        static readonly int ClockId = Shader.PropertyToID("_Clock");

        // The throat, where the flame starts, this far behind the engine's mount point (Art/Darts/build_dart.py).
        const float ThroatBehindMount = 0.016f;

        const int Rings = 40;
        const int Sides = 24;

        // The flame leans no further than this for each length it reaches.
        const float LargestBend = 0.6f;

        readonly GameObject root;
        readonly MeshRenderer renderer;
        readonly Mesh mesh;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly float seed;
        Vector2 bend;

        /// <summary>
        /// The flame out of <paramref name="nozzle"/>, the engine's mount point, which streams along its -X, turning
        /// with <paramref name="body"/> and drawn in <paramref name="material"/>.
        /// </summary>
        public EngineFlame(Transform body, Transform nozzle, Material material, float seed)
        {
            this.seed = seed;
            root = new GameObject("Engine Flame") { layer = body.gameObject.layer, hideFlags = HideFlags.DontSave };
            root.transform.SetParent(body, false);
            root.transform.SetPositionAndRotation(
                nozzle.position - nozzle.right * (ThroatBehindMount * body.lossyScale.x),
                Quaternion.LookRotation(nozzle.forward, nozzle.up) * Quaternion.Euler(0f, 180f, 0f));
            mesh = Volume();
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.enabled = false;
            // Switched off is not enough: the Showcase measures the parts that are not drawn too.
            renderer.localBounds = new Bounds(Vector3.zero, Vector3.zero);
        }

        /// <summary>
        /// Leans the flame away from <paramref name="motion"/>, how fast the Dart moves in the world in units a
        /// second, as gas leaving at <paramref name="gasSpeed"/> Dart lengths a second falls behind it. It follows a
        /// change within about <paramref name="seconds"/>.
        /// </summary>
        public void Lean(Vector3 motion, float gasSpeed, float seconds, float deltaTime)
        {
            Vector3 across = root.transform.InverseTransformVector(motion);
            Vector2 wanted = Vector2.ClampMagnitude(new Vector2(-across.y, -across.z) / Mathf.Max(gasSpeed, 0.01f), LargestBend);
            bend = Vector2.Lerp(bend, wanted, 1f - Mathf.Exp(-deltaTime / Mathf.Max(seconds, 0.0001f)));
        }

        /// <summary>Stands the flame straight again, as when the Dart was put somewhere without flying there.</summary>
        public void Straighten()
        {
            bend = Vector2.zero;
        }

        /// <summary>
        /// Draws the flame <paramref name="length"/> Dart lengths long, or not at all when it is too short or dark:
        /// <paramref name="power"/> is how hard it burns, from 0 to 1, and the ignition wave stands
        /// <paramref name="waveAt"/> down it, as strong as <paramref name="wave"/>. It runs on
        /// <paramref name="clock"/> when <paramref name="ownClock"/> says so, or on the shader's time.
        /// </summary>
        public void Draw(float length, float width, float brightness, float power, float flicker, Vector4 owner,
            float waveAt, float wave, bool ownClock, float clock)
        {
            bool shown = length > 0.02f && brightness > 0.001f;
            if (renderer.enabled != shown) renderer.enabled = shown;
            if (!shown) return;

            int layer = root.transform.parent.gameObject.layer;
            if (root.layer != layer) root.layer = layer;

            block.SetFloat(IntensityId, brightness);
            block.SetFloat(LengthId, length);
            block.SetFloat(WidthId, width);
            block.SetFloat(PowerId, power);
            block.SetFloat(FlickerId, flicker);
            block.SetVector(EdgeColorId, owner);
            block.SetVector(BendId, bend);
            block.SetVector(WaveId, new Vector4(waveAt, wave, 0f, 0f));
            block.SetFloat(SeedId, seed);
            block.SetFloat(OwnClockId, ownClock ? 1f : 0f);
            block.SetFloat(ClockId, clock);
            renderer.SetPropertyBlock(block);

            // The shader places the mesh, so what it covers is said here.
            float reach = 0.1f + length * (0.2f + bend.magnitude);
            renderer.localBounds = new Bounds(new Vector3(length * 0.5f, 0f, 0f), new Vector3(length, 2f * reach, 2f * reach));
        }

        /// <summary>Destroys the flame and its mesh.</summary>
        public void Destroy()
        {
            if (Application.isPlaying)
            {
                Object.Destroy(root);
                Object.Destroy(mesh);
            }
            else
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(mesh);
            }
        }

        // Rings along x from 0 to 1, closer together near the throat, of radius 1, closed at both ends. The faces turn
        // outward; the shader draws the far ones.
        static Mesh Volume()
        {
            var vertices = new Vector3[(Rings + 1) * Sides + 2];
            var triangles = new int[Rings * Sides * 6 + Sides * 6];
            for (int r = 0; r <= Rings; r++)
            {
                float along = Mathf.Pow(r / (float)Rings, 1.8f);
                for (int s = 0; s < Sides; s++)
                {
                    float angle = 2f * Mathf.PI * s / Sides;
                    vertices[r * Sides + s] = new Vector3(along, Mathf.Cos(angle), Mathf.Sin(angle));
                }
            }

            int throat = vertices.Length - 2;
            int tail = vertices.Length - 1;
            vertices[throat] = Vector3.zero;
            vertices[tail] = Vector3.right;
            int t = 0;
            for (int s = 0; s < Sides; s++)
            {
                int next = (s + 1) % Sides;
                for (int r = 0; r < Rings; r++)
                {
                    int a = r * Sides + s;
                    int b = r * Sides + next;
                    int c = a + Sides;
                    int d = b + Sides;
                    triangles[t++] = a;
                    triangles[t++] = b;
                    triangles[t++] = c;
                    triangles[t++] = b;
                    triangles[t++] = d;
                    triangles[t++] = c;
                }

                triangles[t++] = throat;
                triangles[t++] = next;
                triangles[t++] = s;
                triangles[t++] = tail;
                triangles[t++] = Rings * Sides + s;
                triangles[t++] = Rings * Sides + next;
            }

            return new Mesh
            {
                name = "Engine Flame Volume",
                hideFlags = HideFlags.DontSave,
                vertices = vertices,
                triangles = triangles,
            };
        }
    }
}
