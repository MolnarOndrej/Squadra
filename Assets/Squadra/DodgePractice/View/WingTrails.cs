using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// Thin vapor trails off Dodge Practice's Dart's wingtips, as a fighter draws them in a hard turn: each wingtip
    /// leaves a ribbon of pale blue light that streams back with the world flying past, tapering to nothing and
    /// fading within about a tenth of a second, so it never reaches the edge of the view. A trail is as bright as its
    /// wingtip was moving when it left it, so they flare through each move, a roll's above all, and are gone while
    /// the Dart hovers. It draws, and decides nothing.
    ///
    /// The wingtips are the hull's outermost points to either side, found once when the run starts, so a reshaped
    /// Dart keeps its trails at its tips. The trails run on the drill's time: still under the pause menu, slowed
    /// with the drill. Everything is made when the run starts; drawing them allocates nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WingTrails : MonoBehaviour
    {
        const int Sides = 2;

        [Tooltip("An additive material tinted by vertex color: the trails.")]
        [SerializeField] Material glowMaterial;
        [Tooltip("How many points each trail is drawn through.")]
        [SerializeField] int points = 24;
        [Tooltip("Seconds a trail lasts, from leaving its wingtip to fading out.")]
        [SerializeField] float seconds = 0.12f;
        [Tooltip("How fast the trails stream back at the drill's base pace, as the world flies past.")]
        [SerializeField] float flightSpeed = 6f;
        [Tooltip("How wide a trail starts, at its wingtip; it tapers to nothing as it fades.")]
        [SerializeField] float width = 0.01f;
        [Tooltip("How fast a wingtip moves, in Dart lengths a second, for its trail to show at its brightest.")]
        [SerializeField] float fullSpeed = 3.5f;
        [Tooltip("How bright a trail is while its wingtip hardly moves: 0 hides it.")]
        [SerializeField, Range(0f, 1f)] float atRest;
        [SerializeField, ColorUsage(false, true)] Color color = new Color(0.75f, 0.95f, 1.5f);

        readonly Vector3[] tips = new Vector3[Sides];
        readonly Vector3[] lastTips = new Vector3[Sides];
        Transform space;
        Transform dart;
        Camera eye;
        Mesh mesh;
        Vector3[] trail;
        float[] strength;
        float[] age;
        Vector3[] vertices;
        Color[] colors;
        int head;
        float sinceSample;
        bool started;

        /// <summary>
        /// Finds the wingtips of <paramref name="model"/>, flown by <paramref name="pivot"/> in the stage's
        /// <paramref name="stage"/> space, and makes the trails, turned to <paramref name="view"/>.
        /// </summary>
        public void Build(Transform stage, Transform pivot, Transform model, Camera view)
        {
            if (glowMaterial == null)
            {
                Debug.LogError("Squadra: Dodge Practice's wingtip trails have no material. Run Squadra > Build Dodge Practice Scene.", this);
                enabled = false;
                return;
            }

            space = stage;
            dart = pivot;
            eye = view;
            FindTips(pivot, model);

            int count = Mathf.Max(2, points);
            trail = new Vector3[Sides * count];
            strength = new float[trail.Length];
            age = new float[trail.Length];
            for (int i = 0; i < age.Length; i++) age[i] = float.PositiveInfinity;
            vertices = new Vector3[trail.Length * 2];
            colors = new Color[vertices.Length];

            var triangles = new int[Sides * (count - 1) * 6];
            int t = 0;
            for (int side = 0; side < Sides; side++)
                for (int k = 0; k < count - 1; k++)
                {
                    int a = (side * count + k) * 2;
                    int b = a + 2;
                    triangles[t++] = a;
                    triangles[t++] = b;
                    triangles[t++] = a + 1;
                    triangles[t++] = a + 1;
                    triangles[t++] = b;
                    triangles[t++] = b + 1;
                }

            mesh = new Mesh { name = "Dodge Wing Trails" };
            mesh.MarkDynamic();
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.triangles = triangles;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 40f);

            var go = new GameObject("Wing Trails");
            go.transform.SetParent(stage, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = glowMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        /// <summary>
        /// Moves the trails on by <paramref name="deltaTime"/> of the drill's time, streaming back at the world's
        /// <paramref name="pace"/>, and draws them from where the wingtips are now.
        /// </summary>
        public void Show(float deltaTime, float pace)
        {
            if (mesh == null) return;

            int count = trail.Length / Sides;
            float spacing = Mathf.Max(0.001f, seconds / (count - 1));
            Vector3 back = Vector3.back * (flightSpeed * pace * deltaTime);
            for (int i = 0; i < trail.Length; i++)
            {
                trail[i] += back;
                age[i] += deltaTime;
            }

            // A new point each sample; between samples the newest rides on the wingtip.
            sinceSample += deltaTime;
            bool sample = sinceSample >= spacing;
            if (sample)
            {
                sinceSample = 0f;
                head = (head + 1) % count;
            }

            for (int side = 0; side < Sides; side++)
            {
                Vector3 tip = space.InverseTransformPoint(dart.TransformPoint(tips[side]));
                float speed = started && deltaTime > 0f ? (tip - lastTips[side]).magnitude / deltaTime : 0f;
                lastTips[side] = tip;
                int newest = side * count + head;
                trail[newest] = tip;
                if (sample || !started)
                {
                    age[newest] = 0f;
                    strength[newest] = 0f;
                }

                // A point keeps the brightest its wingtip was while it rode on it.
                if (deltaTime > 0f)
                {
                    float fast = Mathf.Clamp01(speed / Mathf.Max(0.01f, fullSpeed));
                    strength[newest] = Mathf.Max(strength[newest], atRest + (1f - atRest) * fast * fast);
                }
            }

            started = true;
            Draw(count);
        }

        void Draw(int count)
        {
            Vector3 eyeAt = eye != null ? space.InverseTransformPoint(eye.transform.position) : Vector3.back * 5f;
            for (int side = 0; side < Sides; side++)
                for (int k = 0; k < count; k++)
                {
                    // Newest first.
                    int index = side * count + (head - k + count) % count;
                    int previous = side * count + (head - k + 1 + count) % count;
                    int next = side * count + (head - k - 1 + count) % count;
                    Vector3 at = trail[index];
                    Vector3 along = k == 0 ? at - trail[next] : trail[previous] - at;
                    Vector3 across = Vector3.Cross(along, eyeAt - at);
                    float length = across.magnitude;
                    across = length > 1e-6f ? across / length : Vector3.zero;

                    float life = Mathf.Clamp01(age[index] / Mathf.Max(0.001f, seconds));
                    float fade = 1f - life;
                    float shown = k == count - 1 ? 0f : strength[index] * fade * fade * fade;
                    float half = width * fade * 0.5f;
                    int v = (side * count + k) * 2;
                    vertices[v] = at - across * half;
                    vertices[v + 1] = at + across * half;
                    Color c = color * shown;
                    c.a = shown;
                    colors[v] = c;
                    colors[v + 1] = c;
                }

            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
        }

        // The hull's outermost points to either side: its largest mesh's farthest vertices left and right.
        void FindTips(Transform pivot, Transform model)
        {
            MeshFilter hull = null;
            float largest = 0f;
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;
                Vector3 size = filter.sharedMesh.bounds.size;
                float volume = size.x * size.y * size.z;
                if (volume <= largest) continue;
                largest = volume;
                hull = filter;
            }

            tips[0] = new Vector3(-0.3f, 0f, -0.4f);
            tips[1] = new Vector3(0.3f, 0f, -0.4f);
            if (hull == null) return;

            // Without its vertices at hand, the outer rear corners of the hull's box.
            if (!hull.sharedMesh.isReadable)
            {
                Bounds box = hull.GetComponent<Renderer>() != null ? hull.GetComponent<Renderer>().bounds : default;
                tips[0] = pivot.InverseTransformPoint(new Vector3(box.min.x, box.center.y, box.min.z));
                tips[1] = pivot.InverseTransformPoint(new Vector3(box.max.x, box.center.y, box.min.z));
                return;
            }

            float left = 0f;
            float right = 0f;
            foreach (Vector3 vertex in hull.sharedMesh.vertices)
            {
                Vector3 at = pivot.InverseTransformPoint(hull.transform.TransformPoint(vertex));
                if (at.x < left)
                {
                    left = at.x;
                    tips[0] = at;
                }

                if (at.x > right)
                {
                    right = at.x;
                    tips[1] = at;
                }
            }
        }
    }
}
