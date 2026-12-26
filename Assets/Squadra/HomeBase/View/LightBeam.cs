using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// A beam of light standing in the air, such as the two that mark the Evasion Field's lane: an open cone along its
    /// own up axis, drawn by <c>HoloBeam.shader</c> and brighter while its place is highlighted.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class LightBeam : MonoBehaviour, IPlaceLoop
    {
        const int Sides = 40;
        static readonly int BoostId = Shader.PropertyToID("_Boost");

        [Min(0f)]
        [SerializeField] float footRadius = 0.1f;
        [Min(0f)]
        [SerializeField] float endRadius = 0.6f;
        [Min(0.01f)]
        [SerializeField] float length = 2.5f;
        [Min(0f)]
        [SerializeField] float brightness = 0.6f;
        [Min(0f)]
        [SerializeField] float brightnessHighlighted = 1.6f;

        MeshRenderer beam;
        MaterialPropertyBlock block;
        Mesh cone;

        public void SetHighlight(float level)
        {
            if (block == null) return;

            block.SetFloat(BoostId, Mathf.Lerp(brightness, brightnessHighlighted, level));
            beam.SetPropertyBlock(block);
        }

        /// <summary>Lets it grow out of its foot, from 0 to 1 of its size.</summary>
        public void Rise(float share)
        {
            transform.localScale = Vector3.one * share;
        }

        void Awake()
        {
            beam = GetComponent<MeshRenderer>();
            block = new MaterialPropertyBlock();
            cone = MakeCone();
            GetComponent<MeshFilter>().sharedMesh = cone;
            SetHighlight(0f);
        }

        void OnDestroy()
        {
            Destroy(cone);
        }

        Mesh MakeCone()
        {
            var points = new Vector3[(Sides + 1) * 2];
            var normals = new Vector3[points.Length];
            var uvs = new Vector2[points.Length];
            var triangles = new int[Sides * 6];
            for (int i = 0; i <= Sides; i++)
            {
                float angle = 2f * Mathf.PI * i / Sides;
                var out2 = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 normal = new Vector3(out2.x, (footRadius - endRadius) / length, out2.z).normalized;
                points[2 * i] = out2 * footRadius;
                points[2 * i + 1] = out2 * endRadius + Vector3.up * length;
                normals[2 * i] = normals[2 * i + 1] = normal;
                uvs[2 * i] = new Vector2((float)i / Sides, 0f);
                uvs[2 * i + 1] = new Vector2((float)i / Sides, 1f);
                if (i == Sides) break;

                int at = 6 * i;
                triangles[at] = 2 * i;
                triangles[at + 1] = triangles[at + 3] = 2 * i + 1;
                triangles[at + 2] = triangles[at + 5] = 2 * i + 2;
                triangles[at + 4] = 2 * i + 3;
            }

            var mesh = new Mesh { name = "Light Beam", vertices = points, normals = normals, uv = uvs, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
