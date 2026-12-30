using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// The meshes the parts of a warp are drawn with. They hold no shape, only numbers for the shaders to place each vertex by:
    /// which side, how far along and which one it is.
    /// </summary>
    static class WarpMeshes
    {
        /// <summary>
        /// Ribbons, <paramref name="count"/> of them bent from <paramref name="segments"/> pieces each: x is the side, -1 or 1,
        /// y how far along, from 0 to 1, and z the ribbon's number.
        /// </summary>
        public static Mesh Ribbons(int count, int segments)
        {
            int row = (segments + 1) * 2;
            var numbers = new Vector3[count * row];
            var triangles = new int[count * segments * 6];
            for (int i = 0, t = 0; i < count; i++)
            {
                for (int s = 0; s <= segments; s++)
                {
                    int v = i * row + s * 2;
                    numbers[v] = new Vector3(-1f, s / (float)segments, i);
                    numbers[v + 1] = new Vector3(1f, s / (float)segments, i);
                    if (s == segments) continue;

                    triangles[t++] = v;
                    triangles[t++] = v + 2;
                    triangles[t++] = v + 1;
                    triangles[t++] = v + 1;
                    triangles[t++] = v + 2;
                    triangles[t++] = v + 3;
                }
            }

            return Make("Warp Ribbons", numbers, triangles);
        }

        /// <summary>Quads, <paramref name="count"/> of them: x and y are the corner, -1 or 1 each way, and z the quad's number.</summary>
        public static Mesh Quads(int count)
        {
            var numbers = new Vector3[count * 4];
            var triangles = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                int v = i * 4;
                numbers[v] = new Vector3(-1f, -1f, i);
                numbers[v + 1] = new Vector3(-1f, 1f, i);
                numbers[v + 2] = new Vector3(1f, 1f, i);
                numbers[v + 3] = new Vector3(1f, -1f, i);
                int t = i * 6;
                triangles[t] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = v + 2;
                triangles[t + 3] = v;
                triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;
            }

            return Make("Warp Quads", numbers, triangles);
        }

        /// <summary>A sheet that closes round on itself: x is how far round, y how far from its point to its rim, from 0 to 1.</summary>
        public static Mesh Shell(int sides, int rings)
        {
            var numbers = new Vector3[(sides + 1) * (rings + 1)];
            var triangles = new int[sides * rings * 6];
            for (int r = 0, t = 0; r <= rings; r++)
            {
                for (int s = 0; s <= sides; s++)
                {
                    int v = r * (sides + 1) + s;
                    // Closer together near the point, where it bends most.
                    float down = r / (float)rings;
                    numbers[v] = new Vector3(s / (float)sides, down * down, 0f);
                    if (r == rings || s == sides) continue;

                    triangles[t++] = v;
                    triangles[t++] = v + 1;
                    triangles[t++] = v + sides + 1;
                    triangles[t++] = v + 1;
                    triangles[t++] = v + sides + 2;
                    triangles[t++] = v + sides + 1;
                }
            }

            return Make("Warp Shell", numbers, triangles);
        }

        static Mesh Make(string name, Vector3[] numbers, int[] triangles)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            if (numbers.Length > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = new Vector3[numbers.Length];
            mesh.SetUVs(0, numbers);
            mesh.SetTriangles(triangles, 0, false);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
