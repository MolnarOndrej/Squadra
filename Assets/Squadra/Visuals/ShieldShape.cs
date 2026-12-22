using System.Collections.Generic;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The mesh an energy shield is drawn on: an ellipsoid tiled all over with hexagonal cells, twelve of them
    /// pentagons, as a ball cannot be tiled with hexagons alone. The cells lie on the surface itself, evened out over
    /// its real proportions, so they have no seams or poles and stay regular where the shield is flat or long.
    ///
    /// Every vertex carries what the shield's shader lights a cell by, so that a cell can light as one:
    /// <list type="bullet">
    /// <item>UV0: the middle of its cell, in the shield's space, and a random number from 0 to 1 the cell keeps.</item>
    /// <item>UV1: how far inside its cell it lies, 0 on the outline and 1 in the middle.</item>
    /// </list>
    /// Made at runtime; whoever makes one destroys it.
    /// </summary>
    public static class ShieldShape
    {
        // Each edge of the icosahedron the tiling starts from is cut into this many: 10 n² + 2 cells.
        const int Cuts = 8;

        // Rounds of moving every cell toward the middle of its neighbors: enough to even out a shield three times as
        // long as it is high.
        const int Evening = 60;

        // Each cell's six (or five) wedges are cut into this many rows, so the surface curves and can be dented.
        const int Rows = 3;

        /// <summary>A shield <paramref name="size"/> across, up and along.</summary>
        public static Mesh Make(Vector3 size)
        {
            Vector3 half = size * 0.5f;
            var middles = new List<Vector3>();
            var triangles = new List<int>();
            Icosphere(middles, triangles);
            for (int i = 0; i < middles.Count; i++) middles[i] = OnSurface(middles[i], half);
            List<int>[] around = TrianglesAround(middles.Count, triangles);
            Even(middles, triangles, around, half);
            return Tile(middles, triangles, around, half);
        }

        // The point of the surface along the way from the middle to a point.
        static Vector3 OnSurface(Vector3 point, Vector3 half)
        {
            return point / new Vector3(point.x / half.x, point.y / half.y, point.z / half.z).magnitude;
        }

        static Vector3 NormalAt(Vector3 point, Vector3 half)
        {
            return new Vector3(point.x / (half.x * half.x), point.y / (half.y * half.y), point.z / (half.z * half.z)).normalized;
        }

        // A ball of triangles, its points shared: every point becomes a cell and every triangle a corner of three.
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

        // The triangles round every point, by where they start in the list, each followed by the one past its far side.
        static List<int>[] TrianglesAround(int count, List<int> triangles)
        {
            var around = new List<int>[count];
            for (int i = 0; i < count; i++) around[i] = new List<int>(6);
            for (int t = 0; t < triangles.Count; t += 3)
                for (int k = 0; k < 3; k++)
                    around[triangles[t + k]].Add(t);

            for (int p = 0; p < count; p++)
            {
                List<int> ring = around[p];
                for (int i = 0; i + 1 < ring.Count; i++)
                {
                    int out0 = After(triangles, ring[i], p, 2);
                    for (int j = i + 1; j < ring.Count; j++)
                    {
                        if (After(triangles, ring[j], p, 1) != out0) continue;
                        (ring[i + 1], ring[j]) = (ring[j], ring[i + 1]);
                        break;
                    }
                }
            }

            return around;
        }

        // The point a number of steps after another round a triangle.
        static int After(List<int> triangles, int triangle, int point, int steps)
        {
            for (int k = 0; k < 3; k++)
                if (triangles[triangle + k] == point)
                    return triangles[triangle + (k + steps) % 3];
            return -1;
        }

        static void Even(List<Vector3> points, List<int> triangles, List<int>[] around, Vector3 half)
        {
            var next = new Vector3[points.Count];
            for (int round = 0; round < Evening; round++)
            {
                for (int p = 0; p < next.Length; p++)
                {
                    // Farther neighbors pull harder, so cells crowded together spread out.
                    Vector3 sum = Vector3.zero;
                    float weight = 0f;
                    foreach (int t in around[p])
                    {
                        Vector3 neighbor = points[After(triangles, t, p, 1)];
                        float pull = Vector3.Distance(neighbor, points[p]);
                        sum += neighbor * pull;
                        weight += pull;
                    }

                    next[p] = OnSurface(Vector3.Lerp(points[p], sum / weight, 0.7f), half);
                }

                for (int p = 0; p < next.Length; p++) points[p] = next[p];
            }
        }

        // A cell round every point, its corners in the middle of the triangles round it.
        static Mesh Tile(List<Vector3> middles, List<int> triangles, List<int>[] around, Vector3 half)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var cells = new List<Vector4>();
            var insides = new List<Vector2>();
            var indices = new List<int>();
            var random = new System.Random(20261222);
            for (int p = 0; p < middles.Count; p++)
            {
                Vector3 middle = middles[p];
                var cell = new Vector4(middle.x, middle.y, middle.z, (float)random.NextDouble());
                List<int> ring = around[p];
                for (int w = 0; w < ring.Count; w++)
                {
                    Vector3 a = Corner(middles, triangles, ring[w], half);
                    Vector3 b = Corner(middles, triangles, ring[(w + 1) % ring.Count], half);
                    int start = vertices.Count;
                    for (int row = 0; row <= Rows; row++)
                        for (int k = 0; k <= row; k++)
                        {
                            float outward = (float)row / Rows;
                            Vector3 rim = Vector3.Lerp(a, b, row == 0 ? 0f : (float)k / row);
                            Vector3 point = OnSurface(Vector3.Lerp(middle, rim, outward), half);
                            vertices.Add(point);
                            normals.Add(NormalAt(point, half));
                            cells.Add(cell);
                            insides.Add(new Vector2(1f - outward, 0f));
                        }

                    for (int row = 0; row < Rows; row++)
                        for (int k = 0; k <= row; k++)
                        {
                            int above = start + row * (row + 1) / 2 + k;
                            int below = above + row + 1;
                            Add(indices, above, below, below + 1);
                            if (k < row) Add(indices, above, below + 1, above + 1);
                        }
                }
            }

            // Wound to face outward, whichever way the tiling runs round its cells.
            Vector3 face = Vector3.Cross(vertices[indices[1]] - vertices[indices[0]], vertices[indices[2]] - vertices[indices[0]]);
            if (Vector3.Dot(face, vertices[indices[0]]) < 0f) indices.Reverse();

            var mesh = new Mesh { name = "Energy Shield" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, cells);
            mesh.SetUVs(1, insides);
            mesh.SetTriangles(indices, 0);
            // Room for the surface swelling a little as a shot is spread over it.
            mesh.bounds = new Bounds(Vector3.zero, half * 2.5f);
            return mesh;
        }

        static Vector3 Corner(List<Vector3> middles, List<int> triangles, int triangle, Vector3 half)
        {
            return OnSurface((middles[triangles[triangle]] + middles[triangles[triangle + 1]] + middles[triangles[triangle + 2]]) / 3f, half);
        }
    }
}
