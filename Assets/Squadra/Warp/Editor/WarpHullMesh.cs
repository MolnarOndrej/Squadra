using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra.EditorTools
{
    /// <summary>The Dart's hull for its warp: light, and cut finely enough along its length to be drawn out into a line.</summary>
    static class WarpHullMesh
    {
        // Enough for the outline of a Dart that fills half the screen.
        const int MostTriangles = 9000;
        // No edge is longer than this along the Dart, so that its tip can be drawn out by itself.
        const float LongestEdge = 0.035f;

        internal static Mesh Build(GameObject dart, Material hull)
        {
            Mesh whole = DartHullMesh.Build(dart, hull, MostTriangles);
            Mesh cut = Cut(whole);
            Object.DestroyImmediate(whole);
            return cut;
        }

        // Halves every edge that is too long along Z, again and again. Whether an edge is halved depends on it alone, so the
        // triangles on both its sides stay joined.
        static Mesh Cut(Mesh whole)
        {
            var points = new List<Vector3>(whole.vertices);
            var normals = new List<Vector3>(whole.normals);
            var triangles = new List<int>(whole.triangles);
            var halves = new Dictionary<(int, int), int>();
            bool cut = true;
            while (cut)
            {
                cut = false;
                halves.Clear();
                var next = new List<int>(triangles.Count * 2);
                for (int t = 0; t < triangles.Count; t += 3)
                {
                    int a = triangles[t], b = triangles[t + 1], c = triangles[t + 2];
                    int ab = Half(a, b), bc = Half(b, c), ca = Half(c, a);
                    int found = (ab >= 0 ? 1 : 0) + (bc >= 0 ? 1 : 0) + (ca >= 0 ? 1 : 0);
                    cut |= found > 0;
                    if (found == 3)
                    {
                        Add(next, a, ab, ca);
                        Add(next, ab, b, bc);
                        Add(next, ca, bc, c);
                        Add(next, ab, bc, ca);
                        continue;
                    }

                    // Turned so that the whole edge, or the only halved one, comes first.
                    while (found == 2 ? ab >= 0 : found == 1 && ab < 0)
                    {
                        (a, b, c) = (b, c, a);
                        (ab, bc, ca) = (bc, ca, ab);
                    }

                    if (found == 0)
                    {
                        Add(next, a, b, c);
                    }
                    else if (found == 1)
                    {
                        Add(next, a, ab, c);
                        Add(next, ab, b, c);
                    }
                    else
                    {
                        Add(next, a, b, bc);
                        Add(next, a, bc, ca);
                        Add(next, ca, bc, c);
                    }
                }

                triangles = next;
            }

            var mesh = new Mesh();
            if (points.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.Optimize();
            return mesh;

            int Half(int a, int b)
            {
                if (Mathf.Abs(points[a].z - points[b].z) <= LongestEdge) return -1;
                (int, int) edge = a < b ? (a, b) : (b, a);
                if (halves.TryGetValue(edge, out int half)) return half;

                half = points.Count;
                points.Add(0.5f * (points[a] + points[b]));
                normals.Add((normals[a] + normals[b]).normalized);
                halves.Add(edge, half);
                return half;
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
