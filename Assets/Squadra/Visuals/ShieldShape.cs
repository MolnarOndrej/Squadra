using System.Collections.Generic;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The mesh an energy shield is drawn on: a smooth ellipsoid, its points spread evenly enough to dent anywhere,
    /// without the poles or seams a globe of rings would have. Made at runtime; whoever makes one destroys it.
    /// </summary>
    public static class ShieldShape
    {
        // Each edge of the icosahedron it starts from is cut into this many: 10 n² + 2 points, close enough for a
        // smooth outline up close and for the smallest dents.
        const int Cuts = 24;

        /// <summary>A shield <paramref name="size"/> across, up and along.</summary>
        public static Mesh Make(Vector3 size)
        {
            Vector3 half = size * 0.5f;
            var points = new List<Vector3>();
            var triangles = new List<int>();
            Icosphere(points, triangles);
            var normals = new List<Vector3>(points.Count);
            for (int i = 0; i < points.Count; i++)
            {
                Vector3 p = points[i];
                normals.Add(new Vector3(p.x / half.x, p.y / half.y, p.z / half.z).normalized);
                points[i] = Vector3.Scale(p, half);
            }

            var mesh = new Mesh { name = "Energy Shield" };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            // Room for the surface swelling a little as a shot is spread over it.
            mesh.bounds = new Bounds(Vector3.zero, half * 2.5f);
            return mesh;
        }

        // A ball of triangles facing outward, its points shared.
        static void Icosphere(List<Vector3> points, List<int> triangles)
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            Vector3[] corners =
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            int[] faces =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };

            var known = new Dictionary<Vector3Int, int>();
            var grid = new int[Cuts + 1, Cuts + 1];
            for (int f = 0; f < faces.Length; f += 3)
            {
                Vector3 a = corners[faces[f]], b = corners[faces[f + 1]], c = corners[faces[f + 2]];
                for (int i = 0; i <= Cuts; i++)
                    for (int j = 0; j <= Cuts - i; j++)
                    {
                        Vector3 p = ((a * (Cuts - i - j) + b * i + c * j) / Cuts).normalized;
                        Vector3Int key = Vector3Int.RoundToInt(p * 10000f);
                        if (!known.TryGetValue(key, out int index))
                        {
                            index = points.Count;
                            points.Add(p);
                            known.Add(key, index);
                        }

                        grid[i, j] = index;
                    }

                for (int i = 0; i < Cuts; i++)
                    for (int j = 0; j < Cuts - i; j++)
                    {
                        Add(triangles, grid[i, j], grid[i + 1, j], grid[i, j + 1]);
                        if (i + j < Cuts - 1) Add(triangles, grid[i + 1, j], grid[i + 1, j + 1], grid[i, j + 1]);
                    }
            }
        }

        static void Add(List<int> triangles, int a, int b, int c)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
        }
    }
}
