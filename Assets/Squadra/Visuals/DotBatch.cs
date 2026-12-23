using System.Collections.Generic;
using UnityEngine;

namespace Squadra
{
    /// <summary>A mesh of camera-facing quads rebuilt every frame: shots and sparks in one draw call.</summary>
    public sealed class DotBatch
    {
        readonly Mesh mesh;
        readonly List<Vector3> vertices;
        readonly List<Vector2> uvs;
        readonly List<Color> colors;
        readonly List<int> triangles;

        public DotBatch(MeshFilter filter, int quads)
        {
            vertices = new List<Vector3>(4 * quads);
            uvs = new List<Vector2>(4 * quads);
            colors = new List<Color>(4 * quads);
            triangles = new List<int>(6 * quads);
            mesh = new Mesh { name = "Fleet Dots", hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            filter.sharedMesh = mesh;
        }

        public void Begin()
        {
            vertices.Clear();
            uvs.Clear();
            colors.Clear();
        }

        /// <param name="color">Linear-space color; values above 1 bloom.</param>
        public void Add(Vector2 center, float halfSize, Vector4 color)
        {
            if (halfSize <= 0f || color.w <= 0f) return;

            Quad(center, new Vector2(halfSize, 0f), new Vector2(0f, halfSize), color);
        }

        // Separate UV ranges select the profile in Dot.shader. A bolt has its bright end
        // at the front. Sparks and flashes taper at both ends.
        public void Bolt(Vector2 tail, Vector2 head, float radius, Vector4 color)
        {
            Vector2 half = (head - tail) * 0.5f;
            Quad(tail + half, half, Vector2.Perpendicular(half.normalized) * radius, color, 2f);
        }

        public void Flare(Vector2 center, Vector2 direction, float length, float radius, Vector4 color)
        {
            Quad(center, direction * length, Vector2.Perpendicular(direction) * radius, color, 4f);
        }

        public void Spark(Vector2 center, Vector2 direction, float length, float radius, Vector4 color)
        {
            Quad(center, direction * length, Vector2.Perpendicular(direction) * radius, color, 6f);
        }

        void Quad(Vector2 center, Vector2 along, Vector2 across, Vector4 color, float profile = 0f)
        {
            Vector3 point = new Vector3(center.x, center.y, DartPlanes.EffectDepth);
            vertices.Add(point - (Vector3)along - (Vector3)across);
            vertices.Add(point - (Vector3)along + (Vector3)across);
            vertices.Add(point + (Vector3)along + (Vector3)across);
            vertices.Add(point + (Vector3)along - (Vector3)across);
            uvs.Add(new Vector2(profile, 0f));
            uvs.Add(new Vector2(profile, 1f));
            uvs.Add(new Vector2(profile + 1f, 1f));
            uvs.Add(new Vector2(profile + 1f, 0f));
            var c = new Color(color.x, color.y, color.z, color.w);
            colors.Add(c);
            colors.Add(c);
            colors.Add(c);
            colors.Add(c);
        }

        public void End()
        {
            int quads = vertices.Count / 4;
            int have = triangles.Count / 6;
            if (have > quads)
            {
                triangles.RemoveRange(quads * 6, (have - quads) * 6);
            }
            else
            {
                for (int q = have; q < quads; q++)
                {
                    int v = q * 4;
                    triangles.Add(v);
                    triangles.Add(v + 1);
                    triangles.Add(v + 2);
                    triangles.Add(v);
                    triangles.Add(v + 2);
                    triangles.Add(v + 3);
                }
            }

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(1000f, 1000f, 10f));
        }

        public void Dispose()
        {
            if (Application.isPlaying) Object.Destroy(mesh);
            else Object.DestroyImmediate(mesh);
        }
    }
}
