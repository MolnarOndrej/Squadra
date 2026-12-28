using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// The line drawn round a highlighted place, in its color. It first marks where the place's parts and plans can be
    /// seen, then draws them again shifted a few pixels to every side, leaving the marked part out
    /// (<c>PlaceMask.shader</c>, <c>PlaceOutline.shader</c>). Draws nothing at rest.
    /// </summary>
    sealed class PlaceOutline
    {
        static readonly int PlaceToWorldId = Shader.PropertyToID("_PlaceToWorld");
        static readonly int PlaceColorId = Shader.PropertyToID("_PlaceColor");
        static readonly int CopiesId = Shader.PropertyToID("_Copies");

        readonly struct Part
        {
            public readonly Mesh Mesh;
            public readonly Transform Transform;

            public Part(Mesh mesh, Transform transform)
            {
                Mesh = mesh;
                Transform = transform;
            }
        }

        readonly List<Part> parts = new List<Part>();
        // Too small to be drawn round, but marked with the rest, or a line would show round every lamp on the place.
        readonly List<Part> details = new List<Part>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Material mask;
        readonly Material line;
        readonly int copies;

        public PlaceOutline(IReadOnlyList<MeshCollider> solids, IReadOnlyList<MeshCollider> plans, IReadOnlyList<MeshFilter> small,
            Material mask, Material line)
        {
            Add(solids);
            Add(plans);
            foreach (MeshFilter part in small) details.Add(new Part(part.sharedMesh, part.transform));
            this.mask = mask;
            this.line = line;
            copies = Mathf.Max(1, Mathf.RoundToInt(line.GetFloat(CopiesId)));
        }

        void Add(IReadOnlyList<MeshCollider> meshes)
        {
            foreach (MeshCollider mesh in meshes)
                if (mesh.sharedMesh != null) parts.Add(new Part(mesh.sharedMesh, mesh.transform));
        }

        /// <summary>Draws the outline for this frame, as opaque as <paramref name="color"/>'s alpha.</summary>
        public void Draw(Color color)
        {
            for (int i = 0; i < parts.Count; i++) Draw(parts[i], mask, 1, color);
            for (int i = 0; i < details.Count; i++) Draw(details[i], mask, 1, color);
            for (int i = 0; i < parts.Count; i++) Draw(parts[i], line, copies, color);
        }

        void Draw(Part part, Material material, int count, Color color)
        {
            block.SetMatrix(PlaceToWorldId, part.Transform.localToWorldMatrix);
            block.SetColor(PlaceColorId, color);
            var how = new RenderParams(material)
            {
                matProps = block,
                worldBounds = new Bounds(part.Transform.position, Vector3.one * 60f),
                shadowCastingMode = ShadowCastingMode.Off,
            };
            for (int submesh = 0; submesh < part.Mesh.subMeshCount; submesh++)
                Graphics.RenderMeshPrimitives(how, part.Mesh, submesh, count);
        }
    }
}
