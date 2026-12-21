using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The shape of a last-call dodge's ring in Dodge Practice: radius 1 round Z, white through its vertex colors for
    /// the additive glow material to tint. Made when a run starts, never per frame.
    /// </summary>
    public static class RingShape
    {
        const int Segments = 64;
        const int Sides = 8;

        /// <summary>Makes the ring, its tube <paramref name="tube"/> thick.</summary>
        public static Mesh Make(float tube)
        {
            var vertices = new Vector3[(Segments + 1) * (Sides + 1)];
            var normals = new Vector3[vertices.Length];
            var colors = new Color[vertices.Length];
            var triangles = new int[Segments * Sides * 6];
            for (int s = 0; s <= Segments; s++)
            {
                float a = s * Mathf.PI * 2f / Segments;
                var center = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                for (int k = 0; k <= Sides; k++)
                {
                    float b = k * Mathf.PI * 2f / Sides;
                    Vector3 normal = center * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
                    int v = s * (Sides + 1) + k;
                    vertices[v] = center + normal * tube;
                    normals[v] = normal;
                    colors[v] = Color.white;
                }
            }

            int t = 0;
            for (int s = 0; s < Segments; s++)
                for (int k = 0; k < Sides; k++)
                {
                    int a = s * (Sides + 1) + k;
                    int b = a + Sides + 1;
                    triangles[t++] = a;
                    triangles[t++] = a + 1;
                    triangles[t++] = b;
                    triangles[t++] = b;
                    triangles[t++] = a + 1;
                    triangles[t++] = b + 1;
                }

            var mesh = new Mesh { name = "Dodge Ring", vertices = vertices, normals = normals, colors = colors, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
