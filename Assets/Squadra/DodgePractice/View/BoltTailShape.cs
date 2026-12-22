using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The shape of a bolt's tail in Dodge Practice: a cone from a unit circle round Z at its base to a point at -Z 1,
    /// white at the base and fading to nothing at the point through its vertex colors, which the additive glow material
    /// multiplies in. Made when a run starts, never per frame.
    /// </summary>
    public static class BoltTailShape
    {
        /// <summary>Makes the cone.</summary>
        public static Mesh Make()
        {
            const int sides = 12;
            var vertices = new Vector3[sides + 2];
            var colors = new Color[vertices.Length];
            var triangles = new int[sides * 6];
            for (int s = 0; s < sides; s++)
            {
                float a = s * Mathf.PI * 2f / sides;
                vertices[s] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                colors[s] = Color.white;
            }

            int tip = sides;
            int cap = sides + 1;
            vertices[tip] = new Vector3(0f, 0f, -1f);
            colors[tip] = new Color(1f, 1f, 1f, 0f);
            vertices[cap] = Vector3.zero;
            colors[cap] = Color.white;
            int t = 0;
            for (int s = 0; s < sides; s++)
            {
                int next = (s + 1) % sides;
                triangles[t++] = s;
                triangles[t++] = next;
                triangles[t++] = tip;
                triangles[t++] = next;
                triangles[t++] = s;
                triangles[t++] = cap;
            }

            var mesh = new Mesh { name = "Dodge Bolt Tail", vertices = vertices, colors = colors, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
