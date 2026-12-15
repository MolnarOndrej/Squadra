using System.Collections.Generic;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The placeholder shape of Dodge Practice's training drones, until a model is made for them: a compact faceted
    /// hull, a hexagon round with a flat top and belly tapering to a blunt nose, two short swept fins at its sides,
    /// and a gun under the nose whose muzzle stands at <see cref="Muzzle"/>. One unit long along +Z, its nose forward
    /// and its top along +Y; flat shaded, every face its own, so the facets catch the light. Made when a run starts,
    /// never per frame.
    /// </summary>
    public static class DroneShape
    {
        /// <summary>The gun's muzzle, where the drone's shots leave it, in the shape's own space.</summary>
        public static readonly Vector3 Muzzle = new Vector3(0f, -0.09f, 0.66f);

        /// <summary>The middle of the round lens over the gun, in the shape's own space.</summary>
        public static readonly Vector3 Lens = new Vector3(0f, 0.03f, 0.47f);

        /// <summary>The lens's radius, in the shape's own units.</summary>
        public const float LensRadius = 0.045f;

        // The hull's cross-sections from nose to tail: how far along, how wide and how tall.
        static readonly Vector3[] Stations =
        {
            new Vector3(0.5f, 0.14f, 0.09f),
            new Vector3(0.28f, 0.4f, 0.2f),
            new Vector3(-0.12f, 0.44f, 0.22f),
            new Vector3(-0.5f, 0.3f, 0.15f),
        };

        public static Mesh Make()
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();

            // The hull: a hexagon round from station to station, capped at both ends.
            for (int s = 0; s + 1 < Stations.Length; s++)
            {
                var axis = new Vector3(0f, 0f, (Stations[s].x + Stations[s + 1].x) * 0.5f);
                for (int k = 0; k < 6; k++)
                    Quad(vertices, triangles, Ring(Stations[s], k), Ring(Stations[s], k + 1), Ring(Stations[s + 1], k + 1),
                        Ring(Stations[s + 1], k), axis);
            }

            Cap(vertices, triangles, Stations[0], 0.04f);
            Cap(vertices, triangles, Stations[Stations.Length - 1], -0.02f);

            // Two short fins swept back from the hull's sides.
            for (int side = -1; side <= 1; side += 2)
                Slab(vertices, triangles, new Vector3(side * 0.19f, -0.01f, 0.06f), new Vector3(side * 0.5f, -0.05f, -0.36f),
                    new Vector3(side * 0.17f, -0.01f, -0.4f), 0.035f);

            // The gun under the nose, a square barrel with its muzzle at the front, in a housing where it meets the hull.
            Box(vertices, triangles, new Vector3(0f, -0.09f, 0.36f), new Vector3(0.07f, 0.07f, 0.6f));
            Box(vertices, triangles, new Vector3(0f, -0.08f, 0.14f), new Vector3(0.13f, 0.1f, 0.18f));

            var mesh = new Mesh { name = "Training Drone" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // The k-th corner of a station's hexagon, going round from the right: flat along the top and the belly.
        static Vector3 Ring(Vector3 station, int k)
        {
            float angle = 60f * (k % 6) * Mathf.Deg2Rad;
            float sin60 = Mathf.Sin(60f * Mathf.Deg2Rad);
            return new Vector3(Mathf.Cos(angle) * station.y * 0.5f, Mathf.Sin(angle) * station.z * 0.5f / sin60, station.x);
        }

        // An end of the hull, its middle drawn out by <paramref name="bulge"/> along the hull.
        static void Cap(List<Vector3> vertices, List<int> triangles, Vector3 station, float bulge)
        {
            var middle = new Vector3(0f, 0f, station.x + bulge);
            for (int k = 0; k < 6; k++)
                Triangle(vertices, triangles, Ring(station, k), Ring(station, k + 1), middle, Vector3.zero);
        }

        // A thin flat slab of the given thickness over the triangle root, tip, back.
        static void Slab(List<Vector3> vertices, List<int> triangles, Vector3 root, Vector3 tip, Vector3 back, float thickness)
        {
            Vector3 up = Vector3.up * (thickness * 0.5f);
            Vector3 inside = (root + tip + back) / 3f;
            Triangle(vertices, triangles, root + up, tip + up, back + up, inside);
            Triangle(vertices, triangles, root - up, tip - up, back - up, inside);
            Vector3[] corners = { root, tip, back };
            for (int e = 0; e < 3; e++)
            {
                Vector3 a = corners[e];
                Vector3 b = corners[(e + 1) % 3];
                Quad(vertices, triangles, a + up, b + up, b - up, a - up, inside);
            }
        }

        static void Box(List<Vector3> vertices, List<int> triangles, Vector3 middle, Vector3 size)
        {
            Vector3 h = size * 0.5f;
            for (int axis = 0; axis < 3; axis++)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    // The face across this axis on this side, its four corners going round it.
                    var corners = new Vector3[4];
                    for (int c = 0; c < 4; c++)
                    {
                        float u = c == 0 || c == 3 ? -1f : 1f;
                        float v = c < 2 ? -1f : 1f;
                        var p = new Vector3();
                        p[axis] = sign;
                        p[(axis + 1) % 3] = u;
                        p[(axis + 2) % 3] = v;
                        corners[c] = middle + Vector3.Scale(p, h);
                    }

                    Quad(vertices, triangles, corners[0], corners[1], corners[2], corners[3], middle);
                }
            }
        }

        static void Quad(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside)
        {
            Triangle(vertices, triangles, a, b, c, inside);
            Triangle(vertices, triangles, a, c, d, inside);
        }

        // A triangle of its own three corners, wound to face away from <paramref name="inside"/>.
        static void Triangle(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(normal, (a + b + c) / 3f - inside) < 0f)
            {
                Vector3 swap = b;
                b = c;
                c = swap;
            }

            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
        }
    }
}
