using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>Many of one small model at the base, drawn together. Set where each stands in <see cref="Places"/>.</summary>
    sealed class TrafficBatch
    {
        readonly Mesh[] meshes;
        readonly RenderParams how;

        /// <param name="model">The imported model; its parts lie round its own origin.</param>
        /// <param name="material">It has to allow GPU instancing.</param>
        /// <param name="shadows">Off for what is too small for its shadow to be seen.</param>
        public TrafficBatch(GameObject model, Material material, int count, Bounds within, bool shadows)
        {
            var parts = new List<Mesh>();
            foreach (MeshFilter part in model.GetComponentsInChildren<MeshFilter>(true)) parts.Add(part.sharedMesh);
            meshes = parts.ToArray();
            Places = new Matrix4x4[count];
            how = new RenderParams(material)
            {
                worldBounds = within,
                shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
                receiveShadows = true,
            };
        }

        /// <summary>Where each one stands, in the scene.</summary>
        public Matrix4x4[] Places { get; }

        public void Draw()
        {
            if (Places.Length == 0) return;

            foreach (Mesh mesh in meshes) Graphics.RenderMeshInstanced(how, mesh, 0, Places);
        }
    }
}
