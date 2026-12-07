using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// One Orb as Dodge Practice draws it, after the crystal of its concept
    /// (<c>Art/DodgePractice/reference/concept-orb.png</c>): a small cut amber gem glowing from inside, turning slowly
    /// and pulsing, alive and precious, and unlike the threats' plain fiery shots or the star's soft dot. Its glow
    /// stays on the crystal, so it never blooms into a sun.
    ///
    /// <see cref="Root"/> stays at scale 1 for the stage to shrink or fade it; the crystal under it has the Orb's
    /// size. It turns and pulses by the time it is given, the drill's, so it stands still under the pause menu and
    /// slows with the drill. Showing it allocates nothing.
    /// </summary>
    public sealed class OrbModel
    {
        static readonly int PulseId = Shader.PropertyToID("_Pulse");

        // Leaning toward the camera, which looks down on it from behind, so its top facets catch the eye as it turns.
        static readonly Quaternion Tilt = Quaternion.Euler(-20f, 0f, 0f);
        const float Spin = 70f;
        const float PulseRate = 1.4f;

        readonly Transform crystal;
        readonly Renderer crystalRenderer;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        /// <summary>
        /// Builds an Orb under <paramref name="parent"/>, <paramref name="radius"/> round its girdle, from the shared
        /// <paramref name="crystalMesh"/> (<see cref="BuildCrystal"/>) in <paramref name="material"/>.
        /// </summary>
        public OrbModel(Transform parent, Mesh crystalMesh, Material material, float radius)
        {
            Root = new GameObject("Orb").transform;
            Root.SetParent(parent, false);

            var go = new GameObject("Crystal");
            go.transform.SetParent(Root, false);
            go.transform.localScale = Vector3.one * (radius * 2f);
            go.AddComponent<MeshFilter>().sharedMesh = crystalMesh;
            crystalRenderer = go.AddComponent<MeshRenderer>();
            crystalRenderer.sharedMaterial = material;
            crystalRenderer.shadowCastingMode = ShadowCastingMode.Off;
            crystalRenderer.receiveShadows = false;
            crystal = go.transform;
        }

        /// <summary>The Orb's pivot, at scale 1 for the stage to shrink or fade it.</summary>
        public Transform Root { get; }

        /// <summary>
        /// Turns the Orb to the moment <paramref name="time"/>, in seconds of the drill, upright in the stage's frame,
        /// <paramref name="stage"/>, whatever way its lane faces.
        /// </summary>
        public void Show(double time, Quaternion stage)
        {
            crystal.rotation = stage * Tilt * Quaternion.Euler(0f, (float)(time * Spin % 360d), 0f);

            float pulse = 0.5f + 0.5f * Mathf.Sin((float)(time * PulseRate % 1d) * Mathf.PI * 2f);
            crystalRenderer.GetPropertyBlock(block);
            block.SetFloat(PulseId, pulse);
            crystalRenderer.SetPropertyBlock(block);
        }

        /// <summary>
        /// The crystal, made once for every Orb: a cut gem round the middle, half a unit across its girdle and a little
        /// taller, its axis along Y. It is an icosahedron drawn out along its axis, flat shaded; every face has its own
        /// three corners and carries them in its UVs, so the shader can draw the edges of the cut.
        /// </summary>
        public static Mesh BuildCrystal()
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var corners = new[]
            {
                new Vector3(-1f, t, 0f), new Vector3(1f, t, 0f), new Vector3(-1f, -t, 0f), new Vector3(1f, -t, 0f),
                new Vector3(0f, -1f, t), new Vector3(0f, 1f, t), new Vector3(0f, -1f, -t), new Vector3(0f, 1f, -t),
                new Vector3(t, 0f, -1f), new Vector3(t, 0f, 1f), new Vector3(-t, 0f, -1f), new Vector3(-t, 0f, 1f),
            };
            int[] faces =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
                1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
                4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };

            // Turned so a vertex points up its axis, then drawn out a little along it, like a cut gem.
            Quaternion upright = Quaternion.FromToRotation(corners[0].normalized, Vector3.up);
            var shape = new Vector3(0.5f, 0.62f, 0.5f);
            for (int i = 0; i < corners.Length; i++)
                corners[i] = Vector3.Scale(upright * corners[i].normalized, shape);

            var vertices = new Vector3[faces.Length];
            var normals = new Vector3[faces.Length];
            var uvs = new Vector2[faces.Length];
            var triangles = new int[faces.Length];
            for (int f = 0; f < faces.Length; f += 3)
            {
                Vector3 a = corners[faces[f]], b = corners[faces[f + 1]], c = corners[faces[f + 2]];
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                if (Vector3.Dot(normal, a + b + c) < 0f) normal = -normal;

                // Wound so each face looks out along its normal.
                bool facing = Vector3.Dot(Vector3.Cross(b - a, c - a), normal) > 0f;
                vertices[f] = a;
                vertices[f + 1] = facing ? b : c;
                vertices[f + 2] = facing ? c : b;
                normals[f] = normals[f + 1] = normals[f + 2] = normal;
                uvs[f] = new Vector2(1f, 0f);
                uvs[f + 1] = new Vector2(0f, 1f);
                uvs[f + 2] = new Vector2(0f, 0f);
                triangles[f] = f;
                triangles[f + 1] = f + 1;
                triangles[f + 2] = f + 2;
            }

            var mesh = new Mesh { name = "Orb Crystal", vertices = vertices, normals = normals, uv = uvs, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
