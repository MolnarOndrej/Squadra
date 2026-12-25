using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// The arc of a builder drone's weld: a small bright point, sparks that fly off it and the light it throws on what is
    /// near. <c>WeldSpark.shader</c> moves the sparks; this only says where the arc is and how brightly it burns.
    /// </summary>
    [NoAutoStaticsCleanup]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class WeldSpark : MonoBehaviour
    {
        static readonly int ArcId = Shader.PropertyToID("_Arc");
        static readonly int SeedId = Shader.PropertyToID("_Seed");

        // The arc's own point and the sparks round it.
        const int Quads = 15;
        // How far a spark can get from the arc, in units.
        const float Reach = 0.4f;

        [Tooltip("The light it throws round it.")]
        [ColorUsage(false)]
        [SerializeField] Color lightColor = new Color(0.72f, 0.86f, 1f);
        [Min(0f)]
        [SerializeField] float lightStrength = 0.9f;
        [Min(0.1f)]
        [SerializeField] float lightRange = 1.1f;

        // The same for all of them, made with the first and kept for good.
        static Mesh quads;

        MeshRenderer drawn;
        Light thrown;
        MaterialPropertyBlock block;
        float shown = -1f;

        void Awake()
        {
            if (quads == null) quads = Make();
            GetComponent<MeshFilter>().sharedMesh = quads;
            drawn = GetComponent<MeshRenderer>();
            drawn.shadowCastingMode = ShadowCastingMode.Off;
            drawn.receiveShadows = false;
            transform.localScale = Vector3.one;

            thrown = gameObject.AddComponent<Light>();
            thrown.type = LightType.Point;
            thrown.color = lightColor;
            thrown.range = lightRange;
            thrown.shadows = LightShadows.None;

            block = new MaterialPropertyBlock();
            block.SetFloat(SeedId, Random.Range(1f, 100f));
            Burn(0f);
        }

        /// <param name="arc">How brightly it burns, from 0, when it is out, to 1.</param>
        public void Burn(float arc)
        {
            if (Mathf.Approximately(arc, shown)) return;

            shown = arc;
            bool burns = arc > 0f;
            if (drawn.enabled != burns) drawn.enabled = burns;
            if (thrown.enabled != burns) thrown.enabled = burns;
            if (!burns) return;

            thrown.intensity = lightStrength * arc;
            block.SetFloat(ArcId, arc);
            drawn.SetPropertyBlock(block);
        }

        // Every quad lies on its point; its corners and its number are in the texture coordinates.
        static Mesh Make()
        {
            var points = new Vector3[Quads * 4];
            var corners = new Vector3[Quads * 4];
            var triangles = new int[Quads * 6];
            for (int i = 0; i < Quads; i++)
            {
                int v = i * 4;
                corners[v] = new Vector3(-1f, -1f, i);
                corners[v + 1] = new Vector3(-1f, 1f, i);
                corners[v + 2] = new Vector3(1f, 1f, i);
                corners[v + 3] = new Vector3(1f, -1f, i);
                int t = i * 6;
                triangles[t] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = v + 2;
                triangles[t + 3] = v;
                triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;
            }

            var mesh = new Mesh { name = "Weld Spark", hideFlags = HideFlags.DontSave, vertices = points };
            mesh.SetUVs(0, corners);
            mesh.SetTriangles(triangles, 0, false);
            // The shader places the corners, so what they cover is said here.
            mesh.bounds = new Bounds(Vector3.zero, 2f * Reach * Vector3.one);
            return mesh;
        }
    }
}
