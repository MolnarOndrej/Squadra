using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// Colors one renderer at a time of those that share a beam or glow material (<c>Squadra/DodgeBeam</c>), through a
    /// property block it reuses, so tinting every frame allocates nothing. Make it once the run starts: Unity allows no
    /// property block in a component's field initializer.
    /// </summary>
    public sealed class BeamTint
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int PulseStrengthId = Shader.PropertyToID("_PulseStrength");
        static readonly int PulseOffsetId = Shader.PropertyToID("_PulseOffset");
        static readonly int LengthId = Shader.PropertyToID("_Length");

        // Only the pulses go by the length, and a glow has none: the shader's own default.
        const float GlowLength = 2f;

        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        /// <summary>
        /// A beam <paramref name="length"/> long in <paramref name="color"/>, with pulses <paramref name="pulse"/>
        /// bright that have run <paramref name="offset"/> along it.
        /// </summary>
        public void ShowBeam(Renderer renderer, Color color, float pulse, float offset, float length)
        {
            block.SetColor(BaseColorId, color);
            block.SetFloat(PulseStrengthId, pulse);
            block.SetFloat(PulseOffsetId, offset);
            block.SetFloat(LengthId, length);
            renderer.SetPropertyBlock(block);
        }

        /// <summary>A soft glow in <paramref name="color"/>, without pulses.</summary>
        public void ShowGlow(Renderer renderer, Color color)
        {
            ShowBeam(renderer, color, 0f, 0f, GlowLength);
        }
    }
}
