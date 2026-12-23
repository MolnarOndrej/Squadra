using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>Retain the latest poses until the next tick, including when a camera renders a paused frame.</summary>
    sealed class DartInstances
    {
        // Keep each transform and paint array inside the shader's constant buffer.
        const int ChunkSize = 250;

        sealed class Chunk
        {
            public readonly Matrix4x4[] Poses = new Matrix4x4[ChunkSize];
            public readonly Vector4[] Paint = new Vector4[ChunkSize];
            public readonly Vector4[] Weapon = new Vector4[ChunkSize];
            public readonly MaterialPropertyBlock Properties = new MaterialPropertyBlock();
        }

        readonly List<Chunk> chunks = new List<Chunk>();
        readonly MeshRenderer renderer;
        readonly int owner = Shader.PropertyToID("_Owner");
        readonly int weapon = Shader.PropertyToID("_Weapon");
        readonly Quaternion level = Quaternion.AngleAxis(180f, Vector3.up);
        Matrix4x4 plane;
        Mesh shape;
        Material material;
        int count;

        public DartInstances(MeshRenderer renderer)
        {
            this.renderer = renderer;
            RenderPipelineManager.beginCameraRendering += Draw;
        }

        public void Reserve(int bodies)
        {
            while (chunks.Count * ChunkSize < bodies) chunks.Add(new Chunk());
        }

        public void Begin(Mesh model, Material hull)
        {
            shape = model;
            material = hull;
            plane = renderer.localToWorldMatrix;
        }

        public void Add(int index, Vector2 center, Quaternion rotation, float size, bool mirror, Color paint, Vector4 lighting)
        {
            int group = index / ChunkSize;
            if (group == chunks.Count) chunks.Add(new Chunk());
            Chunk chunk = chunks[group];
            int slot = index % ChunkSize;
            var scale = new Vector3(size, size, mirror ? -size : size);
            chunk.Poses[slot] = plane * Matrix4x4.TRS(center, rotation * level, scale);
            chunk.Paint[slot] = paint;
            chunk.Weapon[slot] = lighting;
        }

        public void End(int drawn)
        {
            count = drawn;
            for (int i = 0; i * ChunkSize < count; i++)
            {
                chunks[i].Properties.SetVectorArray(owner, chunks[i].Paint);
                chunks[i].Properties.SetVectorArray(weapon, chunks[i].Weapon);
            }
        }

        void Draw(ScriptableRenderContext context, Camera camera)
        {
            if (count == 0 || !renderer || !renderer.enabled || !renderer.gameObject.activeInHierarchy) return;
            int layer = renderer.gameObject.layer;
            if ((camera.cullingMask & (1 << layer)) == 0) return;
            var parameters = new RenderParams(material)
            {
                camera = camera,
                layer = layer,
                worldBounds = new Bounds(Vector3.zero, new Vector3(1000f, 1000f, 10f)),
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
                lightProbeUsage = LightProbeUsage.Off
            };
            for (int i = 0; i * ChunkSize < count; i++)
            {
                Chunk chunk = chunks[i];
                parameters.matProps = chunk.Properties;
                Graphics.RenderMeshInstanced(parameters, shape, 0, chunk.Poses, Mathf.Min(ChunkSize, count - i * ChunkSize));
            }
        }

        public void Clear() => count = 0;

        public void Dispose() => RenderPipelineManager.beginCameraRendering -= Draw;
    }
}
