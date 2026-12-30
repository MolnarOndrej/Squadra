using System.Collections.Generic;
using UnityEngine;

namespace Squadra.EditorTools
{
    /// <summary>
    /// The map of the Dart's lines that its warp draws in light (<c>WarpHull.shader</c>), seen from straight above with the
    /// nose to the right: in red how far inside the outline a point lies, in green the edges and seams of the upper side, in
    /// blue those of the lower.
    /// </summary>
    static class WarpHullMap
    {
        // The part of the plane it shows, in Dart lengths, as WarpHull.shader reads it.
        const float Wide = 1.04f;
        const float High = 0.715f;
        const int Columns = 1024;
        const int Rows = 704;
        // The distance from the outline that is full red.
        const float Deepest = 0.16f;

        internal static Texture2D Draw(GameObject dart, Material hull)
        {
            Mesh whole = DartHullMesh.Build(dart, hull, int.MaxValue);
            Vector3[] points = whole.vertices;
            Vector3[] normals = whole.normals;
            int[] triangles = whole.triangles;
            Object.DestroyImmediate(whole);

            float[] inside = null;
            var lines = new float[2][];
            for (int side = 0; side < 2; side++)
            {
                float up = side == 0 ? 1f : -1f;
                Look(points, normals, triangles, up, out float[] heights, out Vector3[] faces);
                inside ??= DistanceInside(Outside(heights));
                lines[side] = Soften(Edges(heights, faces));
            }

            var pixels = new Color32[Columns * Rows];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(Byte(inside[i] / Deepest), Byte(lines[0][i]), Byte(lines[1][i]), 255);
            var map = new Texture2D(Columns, Rows, TextureFormat.RGBA32, false, true);
            map.SetPixels32(pixels);
            map.Apply();
            return map;
        }

        static byte Byte(float share) => (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(share));

        // What is seen of the hull from above, or from below: how high each point lies, and which way it faces.
        static void Look(Vector3[] points, Vector3[] normals, int[] triangles, float up, out float[] heights, out Vector3[] faces)
        {
            heights = new float[Columns * Rows];
            faces = new Vector3[Columns * Rows];
            System.Array.Fill(heights, float.NegativeInfinity);
            for (int t = 0; t < triangles.Length; t += 3)
            {
                int a = triangles[t], b = triangles[t + 1], c = triangles[t + 2];
                Vector2 pa = Pixel(points[a]), pb = Pixel(points[b]), pc = Pixel(points[c]);
                float area = Cross(pb - pa, pc - pa);
                if (Mathf.Abs(area) < 1e-9f) continue;

                int left = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(pa.x, Mathf.Min(pb.x, pc.x))));
                int right = Mathf.Min(Columns - 1, Mathf.CeilToInt(Mathf.Max(pa.x, Mathf.Max(pb.x, pc.x))));
                int low = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(pa.y, Mathf.Min(pb.y, pc.y))));
                int high = Mathf.Min(Rows - 1, Mathf.CeilToInt(Mathf.Max(pa.y, Mathf.Max(pb.y, pc.y))));
                for (int y = low; y <= high; y++)
                {
                    for (int x = left; x <= right; x++)
                    {
                        var at = new Vector2(x + 0.5f, y + 0.5f);
                        float wa = Cross(pb - at, pc - at) / area;
                        float wb = Cross(pc - at, pa - at) / area;
                        float wc = 1f - wa - wb;
                        if (wa < 0f || wb < 0f || wc < 0f) continue;

                        float height = up * (wa * points[a].y + wb * points[b].y + wc * points[c].y);
                        int i = y * Columns + x;
                        if (height <= heights[i]) continue;

                        heights[i] = height;
                        faces[i] = (wa * normals[a] + wb * normals[b] + wc * normals[c]).normalized;
                    }
                }
            }
        }

        // The mesh has its nose along +Z and its right wing along +X.
        static Vector2 Pixel(Vector3 point) =>
            new Vector2((point.z / Wide + 0.5f) * Columns, (point.x / High + 0.5f) * Rows);

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        // What lies outside the outline: what can be reached from the picture's corner. A thruster set into the hull, which
        // wears another material, is a hole in it but not outside.
        static bool[] Outside(float[] heights)
        {
            var outside = new bool[heights.Length];
            var open = new Stack<int>();
            Visit(0, 0);
            while (open.Count > 0)
            {
                int i = open.Pop();
                int x = i % Columns, y = i / Columns;
                Visit(x - 1, y);
                Visit(x + 1, y);
                Visit(x, y - 1);
                Visit(x, y + 1);
            }

            return outside;

            void Visit(int x, int y)
            {
                if (x < 0 || y < 0 || x >= Columns || y >= Rows) return;

                int i = y * Columns + x;
                if (outside[i] || !float.IsNegativeInfinity(heights[i])) return;

                outside[i] = true;
                open.Push(i);
            }
        }

        // How far each point lies from the nearest one outside, near enough: across the picture and back, step by step.
        static float[] DistanceInside(bool[] outside)
        {
            const float Step = Wide / Columns;
            const float Slant = 1.41421356f * Step;
            var far = new float[outside.Length];
            for (int i = 0; i < far.Length; i++) far[i] = outside[i] ? 0f : 10f;
            for (int y = 1; y < Rows - 1; y++)
            {
                for (int x = 1; x < Columns - 1; x++)
                {
                    int i = y * Columns + x;
                    far[i] = Mathf.Min(far[i], Mathf.Min(Mathf.Min(far[i - 1], far[i - Columns]) + Step,
                        Mathf.Min(far[i - Columns - 1], far[i - Columns + 1]) + Slant));
                }
            }

            for (int y = Rows - 2; y > 0; y--)
            {
                for (int x = Columns - 2; x > 0; x--)
                {
                    int i = y * Columns + x;
                    far[i] = Mathf.Min(far[i], Mathf.Min(Mathf.Min(far[i + 1], far[i + Columns]) + Step,
                        Mathf.Min(far[i + Columns + 1], far[i + Columns - 1]) + Slant));
                }
            }

            return far;
        }

        // Bright where the surface breaks: where it faces another way next door, or lies much lower.
        static float[] Edges(float[] heights, Vector3[] faces)
        {
            var edges = new float[heights.Length];
            for (int y = 1; y < Rows - 1; y++)
            {
                for (int x = 1; x < Columns - 1; x++)
                {
                    int i = y * Columns + x;
                    if (float.IsNegativeInfinity(heights[i])) continue;
                    // Across two points, not one, or a bevel would leave a dashed line.
                    edges[i] = Mathf.Max(Mathf.Max(Break(i - 1, i + 1), Break(i - Columns, i + Columns)),
                        Mathf.Max(Break(i - Columns - 1, i + Columns + 1), Break(i - Columns + 1, i + Columns - 1)));
                }
            }

            return edges;

            float Break(int before, int after)
            {
                // The outline is the first channel's.
                if (float.IsNegativeInfinity(heights[before]) || float.IsNegativeInfinity(heights[after])) return 0f;
                float turn = Mathf.InverseLerp(0.03f, 0.30f, 1f - Vector3.Dot(faces[before], faces[after]));
                float drop = Mathf.InverseLerp(0.005f, 0.016f, Mathf.Abs(heights[before] - heights[after]));
                return Mathf.Max(turn, drop);
            }
        }

        // One point wide, they would flicker.
        static float[] Soften(float[] sharp)
        {
            var soft = new float[sharp.Length];
            for (int y = 1; y < Rows - 1; y++)
            {
                for (int x = 1; x < Columns - 1; x++)
                {
                    int i = y * Columns + x;
                    float beside = sharp[i - 1] + sharp[i + 1] + sharp[i - Columns] + sharp[i + Columns];
                    float slant = sharp[i - Columns - 1] + sharp[i - Columns + 1] + sharp[i + Columns - 1] + sharp[i + Columns + 1];
                    soft[i] = Mathf.Clamp01(0.40f * sharp[i] + 0.11f * beside + 0.04f * slant);
                }
            }

            return soft;
        }
    }
}
