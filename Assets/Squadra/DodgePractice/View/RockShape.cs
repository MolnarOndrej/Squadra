using System.Collections.Generic;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The shapes of the rocks Dodge Practice's Dart flies past: a subdivided icosphere roughened by layered 3D
    /// noise, stretched out of round, and pitted with craters whose rims stand a little proud, so each reads as a
    /// broken stone rather than a lump. Each shape is one seed's.
    ///
    /// Its first UVs carry what the rock's surface (<c>Squadra/DodgeRock</c>) shades by: u how deep a point lies in
    /// a crater or a hollow, v how exposed it is on a rim or a ridge. Made when a run starts, never per frame.
    /// </summary>
    public static class RockShape
    {
        /// <summary>
        /// A new rock about one unit across, from <paramref name="seed"/>, its sphere split
        /// <paramref name="detail"/> times (3 for small rocks, 4 for large ones up close).
        /// </summary>
        public static Mesh Make(int seed, int detail)
        {
            var random = new System.Random(seed * 7919 + 17);
            List<Vector3> points = Icosphere(Mathf.Clamp(detail, 1, 5), out List<int> triangles);

            Vector3 offset = new Vector3(Range(random, -50f, 50f), Range(random, -50f, 50f), Range(random, -50f, 50f));
            var stretch = new Vector3(1f, Range(random, 0.7f, 0.92f), Range(random, 0.55f, 0.85f));
            float roughness = Range(random, 0.22f, 0.32f);

            int craterCount = random.Next(3, 7);
            var craters = new Vector3[craterCount];
            var craterSizes = new float[craterCount];
            var craterDepths = new float[craterCount];
            for (int i = 0; i < craterCount; i++)
            {
                craters[i] = new Vector3(Range(random, -1f, 1f), Range(random, -1f, 1f), Range(random, -1f, 1f)).normalized;
                craterSizes[i] = Range(random, 0.18f, 0.55f);
                craterDepths[i] = Range(random, 0.05f, 0.12f) * Mathf.Sqrt(craterSizes[i] / 0.55f);
            }

            var vertices = new Vector3[points.Count];
            var shading = new Vector2[points.Count];
            for (int v = 0; v < points.Count; v++)
            {
                Vector3 direction = points[v];

                // Broad lumps, then sharper ridges where the noise folds over.
                float lumps = Fbm(direction * 1.3f + offset, 4) - 0.5f;
                float ridges = 1f - Mathf.Abs(Fbm(direction * 2.6f - offset, 3) * 2f - 1f);
                float radius = 1f + roughness * lumps * 2f + 0.06f * (ridges - 0.5f);

                float hollow = Mathf.Clamp01(-lumps * 2.2f);
                float exposed = Mathf.Clamp01(ridges * 1.4f - 0.7f);
                for (int c = 0; c < craterCount; c++)
                {
                    float angle = Mathf.Acos(Mathf.Clamp(Vector3.Dot(direction, craters[c]), -1f, 1f));
                    float t = angle / craterSizes[c];
                    if (t < 1f)
                    {
                        float bowl = 1f - t * t;
                        radius -= craterDepths[c] * bowl;
                        hollow = Mathf.Max(hollow, bowl);
                    }

                    float rim = Mathf.Exp(-((t - 1.05f) / 0.22f) * ((t - 1.05f) / 0.22f));
                    radius += craterDepths[c] * 0.35f * rim;
                    exposed = Mathf.Max(exposed, rim * 0.9f);
                }

                vertices[v] = Vector3.Scale(direction * (radius * 0.5f), stretch);
                shading[v] = new Vector2(hollow, exposed);
            }

            var mesh = new Mesh { name = "Dodge Rock " + seed };
            mesh.vertices = vertices;
            mesh.uv = shading;
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static float Range(System.Random random, float min, float max)
        {
            return min + (float)random.NextDouble() * (max - min);
        }

        // ------------------------------------------------------------------ the sphere

        // A unit icosphere: the twenty faces of an icosahedron, each split into four <paramref name="splits"/> times.
        static List<Vector3> Icosphere(int splits, out List<int> triangles)
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var points = new List<Vector3>
            {
                new Vector3(-1f, t, 0f), new Vector3(1f, t, 0f), new Vector3(-1f, -t, 0f), new Vector3(1f, -t, 0f),
                new Vector3(0f, -1f, t), new Vector3(0f, 1f, t), new Vector3(0f, -1f, -t), new Vector3(0f, 1f, -t),
                new Vector3(t, 0f, -1f), new Vector3(t, 0f, 1f), new Vector3(-t, 0f, -1f), new Vector3(-t, 0f, 1f),
            };
            for (int i = 0; i < points.Count; i++) points[i] = points[i].normalized;

            triangles = new List<int>
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
                1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
                4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };

            var middles = new Dictionary<long, int>();
            for (int split = 0; split < splits; split++)
            {
                var finer = new List<int>(triangles.Count * 4);
                for (int i = 0; i < triangles.Count; i += 3)
                {
                    int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                    int ab = Middle(points, middles, a, b);
                    int bc = Middle(points, middles, b, c);
                    int ca = Middle(points, middles, c, a);
                    finer.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }

                triangles = finer;
            }

            return points;
        }

        static int Middle(List<Vector3> points, Dictionary<long, int> middles, int a, int b)
        {
            long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
            if (middles.TryGetValue(key, out int index)) return index;

            index = points.Count;
            points.Add(((points[a] + points[b]) * 0.5f).normalized);
            middles.Add(key, index);
            return index;
        }

        // ------------------------------------------------------------------ noise

        // Layered value noise, from 0 to 1.
        static float Fbm(Vector3 p, int octaves)
        {
            float sum = 0f;
            float amplitude = 0.5f;
            float total = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += amplitude * ValueNoise(p);
                total += amplitude;
                p = p * 2.03f + new Vector3(13.1f, 7.7f, 21.3f);
                amplitude *= 0.5f;
            }

            return sum / total;
        }

        static float ValueNoise(Vector3 p)
        {
            int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y), z = Mathf.FloorToInt(p.z);
            float fx = Smooth(p.x - x), fy = Smooth(p.y - y), fz = Smooth(p.z - z);
            float x00 = Mathf.Lerp(Hash(x, y, z), Hash(x + 1, y, z), fx);
            float x10 = Mathf.Lerp(Hash(x, y + 1, z), Hash(x + 1, y + 1, z), fx);
            float x01 = Mathf.Lerp(Hash(x, y, z + 1), Hash(x + 1, y, z + 1), fx);
            float x11 = Mathf.Lerp(Hash(x, y + 1, z + 1), Hash(x + 1, y + 1, z + 1), fx);
            return Mathf.Lerp(Mathf.Lerp(x00, x10, fy), Mathf.Lerp(x01, x11, fy), fz);
        }

        static float Smooth(float f) => f * f * (3f - 2f * f);

        static float Hash(int x, int y, int z)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }
    }
}
