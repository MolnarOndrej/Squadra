using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra.EditorTools
{
    /// <summary>
    /// The material that glowing particles share: URP's unlit particle shader, transparent and additive, so they
    /// glow under the bloom, tinted by their vertex color and the material's base color, both faces drawn.
    /// </summary>
    static class GlowParticleMaterial
    {
        const string ShaderName = "Universal Render Pipeline/Particles/Unlit";

        /// <summary>A new glow particle material named <paramref name="name"/>, not yet saved as an asset.</summary>
        internal static Material Make(string name)
        {
            var material = new Material(Shader.Find(ShaderName)) { name = name };
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Surface", 1f); // transparent
            material.SetFloat("_Blend", 2f); // additive
            material.SetFloat("_Cull", (float)CullMode.Off);
            BaseShaderGUI.SetupMaterialBlendMode(material);
            return material;
        }
    }
}
