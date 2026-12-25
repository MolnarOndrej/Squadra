using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// A mesh of quads whose shader places them: every quad lies on the origin, and its texture coordinates hold which
    /// corner a vertex is (-1 or 1 across and up) and the quad's number.
    /// </summary>
    static class NumberedQuads
    {
        /// <param name="within">What the shader's quads cover, in the object's space: nothing of the mesh itself says so.</param>
        public static Mesh Make(string name, int count, Bounds within)
        {
            var points = new Vector3[count * 4];
            var corners = new Vector3[count * 4];
            var triangles = new int[count * 6];
            for (int i = 0; i < count; i++)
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

            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave, vertices = points };
            mesh.SetUVs(0, corners);
            mesh.SetTriangles(triangles, 0, false);
            mesh.bounds = within;
            return mesh;
        }
    }
}
