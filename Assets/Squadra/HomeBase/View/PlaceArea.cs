using System.Collections.Generic;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The unseen area round a place in which pointing still counts as pointing at the place: one smooth hull over its
    /// platform, its building and the plan of what is still to come, a little wider than they are. It lets a slender
    /// frame be pointed at without hitting a strut, and keeps a neighbour that reaches behind or before the place, as
    /// Command's horns do, from taking the highlight there.
    /// </summary>
    sealed class PlaceArea
    {
        const int Sides = 12;

        // What hangs under a platform, below this, is left out, or the area would hide what lies in front of the place.
        const float Foot = -0.6f;

        // The layer Physics.Raycast leaves out by default: the area must not stand in the way of the solid parts.
        const int IgnoreRaycastLayer = 2;

        readonly MeshCollider hull;

        /// <param name="parts">What the area goes round.</param>
        /// <param name="margin">How much further out than the parts it reaches.</param>
        public PlaceArea(Transform place, IReadOnlyList<Renderer> parts, float margin)
        {
            var points = new Vector3[parts.Count * Sides * 2];
            for (int i = 0; i < parts.Count; i++) Surround(parts[i], place, margin, points, i * Sides * 2);

            // A convex collider makes the hull of the points itself; the triangles only have to name each of them.
            var triangles = new int[points.Length / 3 * 3];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = i;
            var mesh = new Mesh { name = "Place Area", vertices = points, triangles = triangles };

            var area = new GameObject("Area") { layer = IgnoreRaycastLayer };
            area.transform.SetParent(place, false);
            hull = area.AddComponent<MeshCollider>();
            hull.convex = true;
            hull.sharedMesh = mesh;
        }

        /// <summary>True when the ray meets the area, <paramref name="distance"/> along it.</summary>
        public bool Meets(Ray ray, float reach, out float distance)
        {
            bool met = hull.Raycast(ray, out RaycastHit hit, reach);
            distance = hit.distance;
            return met;
        }

        /// <summary>Call with the place it belongs to.</summary>
        public void Destroy()
        {
            Object.Destroy(hull.sharedMesh);
        }

        // An upright round of points at the part's foot and another at its top. Worked from its bounds, which a built game
        // knows without keeping the mesh readable.
        static void Surround(Renderer part, Transform place, float margin, Vector3[] points, int start)
        {
            Bounds bounds = part.bounds;
            Vector3 middle = place.InverseTransformPoint(bounds.center);
            Vector3 half = bounds.extents + Vector3.one * margin;
            for (int i = 0; i < Sides; i++)
            {
                float angle = 2f * Mathf.PI * i / Sides;
                Vector3 round = middle + new Vector3(Mathf.Cos(angle) * half.x, 0f, Mathf.Sin(angle) * half.z);
                points[start + 2 * i] = round + Vector3.up * half.y;
                points[start + 2 * i + 1] = new Vector3(round.x, Mathf.Max(middle.y - half.y, Foot), round.z);
            }
        }
    }
}
