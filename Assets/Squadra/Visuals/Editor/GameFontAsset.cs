using TMPro;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Squadra.EditorTools
{
    /// <summary>
    /// The game's typeface on the battlefield: Sora (SIL Open Font License, <c>Fonts/Sora-OFL.txt</c>) as
    /// TextMeshPro font assets for the HUD, the worlds' Dart counts, the fleet labels and the floating text.
    /// Interface text in UI Toolkit reads the font files directly (<c>Menus/UI/MenuLook.uss</c>). The assets hold
    /// a fixed set of glyphs, so text drawn in play never rewrites them; a character outside the set falls back
    /// to TextMeshPro's default font. What is missing is made here; what exists is left as it is.
    /// </summary>
    // Nothing here changes after the editor loads it, so there is nothing to reset between play sessions.
    [NoAutoStaticsCleanup]
    static class GameFontAsset
    {
        const string Folder = ProjectFolders.Root + "/Visuals/Fonts";
        const string RegularSource = Folder + "/Sora-Regular.ttf";
        const string BoldSource = Folder + "/Sora-Bold.ttf";
        internal const string RegularPath = Folder + "/Sora SDF.asset";
        const string BoldPath = Folder + "/Sora Bold SDF.asset";

        // Sampled large enough to stay crisp at the HUD's largest size; both weights fit one 1024 atlas.
        const int SamplingSize = 64;
        const int Padding = 6;
        const int AtlasSize = 1024;

        // Every character the game's battlefield text uses, and the rest of printable ASCII for mission names.
        const string Characters =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~"
            + "·×–—…";

        // The bold weight in TextMeshPro's weight table, which a bold style draws from instead of thickening.
        const int BoldWeight = 7;

        /// <summary>
        /// The regular weight with the bold one in its weight table, made when missing. Call it after any new
        /// scene has been opened: a reference taken before goes stale.
        /// </summary>
        public static TMP_FontAsset Ensure()
        {
            var regular = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RegularPath);
            if (regular != null) return regular;

            TMP_FontAsset bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BoldPath) ?? Create(BoldSource, BoldPath);
            regular = Create(RegularSource, RegularPath);
            if (regular == null || bold == null) return null;

            // The table is the asset's own array: setting its entry is enough.
            regular.fontWeightTable[BoldWeight].regularTypeface = bold;
            EditorUtility.SetDirty(regular);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RegularPath);
        }

        /// <summary>Sets every TextMeshPro text of the open scenes, inactive templates included, to the game's font.</summary>
        public static void Apply(TMP_FontAsset font)
        {
            if (font == null) return;

            foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
            {
                if (text.font == font) continue;

                text.font = font;
                text.fontSharedMaterial = font.material;
                EditorUtility.SetDirty(text);
            }
        }

        static TMP_FontAsset Create(string sourcePath, string assetPath)
        {
            var source = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
            if (source == null)
            {
                Debug.LogError("Squadra: the game's font file " + sourcePath + " is missing.");
                return null;
            }

            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(source, SamplingSize, Padding, GlyphRenderMode.SDFAA,
                AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic, false);
            if (!font.TryAddCharacters(Characters, out string missing) || !string.IsNullOrEmpty(missing))
                Debug.LogWarning("Squadra: " + source.name + " has no glyphs for \"" + missing + "\" in its atlas.");

            // From now on the atlas is fixed: nothing drawn in play adds to it or rewrites the asset.
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            font.name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            font.atlasTexture.name = font.name + " Atlas";
            font.material.name = font.name + " Material";

            AssetDatabase.CreateAsset(font, assetPath);
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            AssetDatabase.AddObjectToAsset(font.material, font);
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        }
    }
}
