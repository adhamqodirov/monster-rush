using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace MonsterRush.Editor
{
    /// <summary>
    /// Builds the UI font: a dynamic TMP font asset from LiberationSans (which has Latin and Cyrillic glyphs),
    /// pre-populated with every character the UI can show so no glyphs are generated at runtime.
    /// </summary>
    public static class FontGenerator
    {
        private const string SourcePath = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";
        private const string OutputFolder = "Assets/_Project/Resources/Fonts";
        private const string OutputPath = OutputFolder + "/MonsterRushFont.asset";

        [MenuItem("Tools/MonsterRush/Generate Fonts")]
        public static void Generate()
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(SourcePath);
            if (font == null)
            {
                Debug.LogError("[Fonts] Source font not found: " + SourcePath);
                return;
            }

            if (!AssetDatabase.IsValidFolder("Assets/_Project/Resources"))
            {
                AssetDatabase.CreateFolder("Assets/_Project", "Resources");
            }

            if (!AssetDatabase.IsValidFolder(OutputFolder))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Resources", "Fonts");
            }

            AssetDatabase.DeleteAsset(OutputPath);

            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(
                font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            asset.name = "MonsterRushFont";
            AssetDatabase.CreateAsset(asset, OutputPath);
            asset.material.name = "MonsterRushFont Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            for (int i = 0; i < asset.atlasTextures.Length; i++)
            {
                asset.atlasTextures[i].name = "MonsterRushFont Atlas " + i;
                AssetDatabase.AddObjectToAsset(asset.atlasTextures[i], asset);
            }

            asset.TryAddCharacters(AllCharacters(), out string missing);
            if (!string.IsNullOrEmpty(missing))
            {
                Debug.LogWarning("[Fonts] Glyphs missing from the source font: " + missing);
            }

            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Fonts] Generated {OutputPath} with {asset.characterTable.Count} characters.");
        }

        private static string AllCharacters()
        {
            var builder = new System.Text.StringBuilder();
            for (char c = ' '; c <= '~'; c++)
            {
                builder.Append(c);
            }

            // Cyrillic block (А-я, Ё, ё and the Ukrainian/Belarusian/Kazakh extras).
            for (char c = 'Ѐ'; c <= 'ӿ'; c++)
            {
                builder.Append(c);
            }

            builder.Append("—–…«»“”‘’•·×✓°№");
            return builder.ToString();
        }
    }
}
