using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The soft round dot that glowing particles are drawn with: white, its alpha falling off smoothly from the
    /// middle to nothing at the edge, so dots melt into each other without a rim. Made at runtime; whoever makes one
    /// destroys it.
    /// </summary>
    public static class GlowDot
    {
        const int Size = 64;

        /// <summary>A new dot texture named <paramref name="name"/>.</summary>
        public static Texture2D Make(string name)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };

            var pixels = new Color32[Size * Size];
            float half = (Size - 1) * 0.5f;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float r = Mathf.Clamp01(new Vector2(x - half, y - half).magnitude / half);
                    float a = 1f - r;
                    pixels[y * Size + x] = new Color32(255, 255, 255, (byte)(255f * a * a * a));
                }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
