using Squadra.HomeBase;
using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// A seam a builder drone has welded: it glows behind the torch and cools from white over orange until it is part of the
    /// building (<c>WeldSeam.shader</c>). It stays where it is as the drone goes on.
    /// </summary>
    sealed class WeldSeam
    {
        // The points of its heat, as many as the shader takes.
        const int Points = 8;
        // How wide its glow is, and how far it lies before the plates.
        const float Width = 0.10f;
        const float Before = 0.006f;

        static readonly int FirstHeatId = Shader.PropertyToID("_FirstHeat");
        static readonly int LastHeatId = Shader.PropertyToID("_LastHeat");
        static readonly int LengthId = Shader.PropertyToID("_Length");

        readonly SeamHeat heat = new SeamHeat(Points);
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly RenderParams how;
        readonly Mesh square;
        Matrix4x4 place;

        public WeldSeam(Material material)
        {
            square = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            how = new RenderParams(material) { matProps = block, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
        }

        /// <summary>Starts a new one.</summary>
        /// <param name="plate">The plate's middle, in the scene, its Z out of the building.</param>
        /// <param name="from">The seam's beginning, on the plate.</param>
        /// <param name="to">Its end.</param>
        public void Begin(Matrix4x4 plate, Vector2 from, Vector2 to)
        {
            heat.Begin();
            Vector2 way = to - from;
            float length = way.magnitude + Width;
            place = plate * Matrix4x4.TRS((Vector3)((from + to) * 0.5f) + Vector3.forward * Before,
                Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg), new Vector3(length, Width, 1f));
            block.SetVector(LengthId, new Vector4(length, Width));
        }

        /// <summary>Call once a frame, until it is cold and after.</summary>
        /// <param name="arc">How brightly the torch burns, 0 once it has left.</param>
        /// <param name="along">Where it is on the seam, from 0 to 1.</param>
        public void Advance(float deltaTime, float arc, float along)
        {
            if (arc <= 0f && !heat.Glows) return;

            heat.Advance(deltaTime, arc, along);
            if (!heat.Glows) return;

            block.SetVector(FirstHeatId, new Vector4(heat[0], heat[1], heat[2], heat[3]));
            block.SetVector(LastHeatId, new Vector4(heat[4], heat[5], heat[6], heat[7]));
            Graphics.RenderMesh(how, square, 0, place);
        }
    }
}
