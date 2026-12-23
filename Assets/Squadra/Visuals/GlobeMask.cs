using System.Collections.Generic;
using UnityEngine;

namespace Squadra
{
    /// <summary>The invisible discs that hide Darts behind the globes. Made again only when a globe changes.</summary>
    sealed class GlobeMask
    {
        // The straight edges stay within a quarter of a pixel of a planet's limb in the closest view at 4K.
        const int Sides = 128;

        readonly Mesh mesh;
        readonly MeshRenderer renderer;
        readonly List<Vector3> shown = new List<Vector3>(); // center and radius
        int count;
        bool changed;

        public GlobeMask(MeshFilter filter, MeshRenderer target)
        {
            mesh = new Mesh { name = "Globe mask", hideFlags = HideFlags.DontSave, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            filter.sharedMesh = mesh;
            renderer = target;
        }

        public void Begin(Material material)
        {
            if (renderer.sharedMaterial != material) renderer.sharedMaterial = material;
            count = 0;
        }

        public void Add(Vector2 center, float radius)
        {
            var globe = new Vector3(center.x, center.y, radius);
            if (count == shown.Count)
            {
                shown.Add(globe);
                changed = true;
            }
            else if (shown[count] != globe)
            {
                shown[count] = globe;
                changed = true;
            }
            count++;
        }

        public void End()
        {
            if (count < shown.Count)
            {
                shown.RemoveRange(count, shown.Count - count);
                changed = true;
            }
            if (!changed) return;

            changed = false;
            var points = new Vector3[count * Sides];
            var triangles = new int[count * (Sides - 2) * 3];
            for (int i = 0, t = 0; i < count; i++)
            {
                int first = i * Sides;
                for (int k = 0; k < Sides; k++)
                {
                    float angle = k * 2f * Mathf.PI / Sides;
                    points[first + k] = new Vector3(shown[i].x + Mathf.Cos(angle) * shown[i].z,
                        shown[i].y + Mathf.Sin(angle) * shown[i].z);
                    if (k < 2) continue;
                    triangles[t++] = first;
                    triangles[t++] = first + k - 1;
                    triangles[t++] = first + k;
                }
            }
            mesh.Clear();
            mesh.vertices = points;
            mesh.triangles = triangles;
        }

        public void Clear()
        {
            count = 0;
            End();
        }

        public void Dispose()
        {
            if (Application.isPlaying) Object.Destroy(mesh);
            else Object.DestroyImmediate(mesh);
        }
    }
}
