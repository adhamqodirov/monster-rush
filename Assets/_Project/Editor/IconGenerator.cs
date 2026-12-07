using System.IO;
using MonsterRush.Presentation.UI;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace MonsterRush.Editor
{
    /// <summary>
    /// Paints the app icon with the same code as the in-game hero art (<see cref="HeroArt"/>): a moonlit purple night and a chunky cartoon slime monster. Produces adaptive layers plus legacy/round icons.
    /// </summary>
    public static class IconGenerator
    {
        private const string Folder = "Assets/_Project/Art";
        public const string LegacyPath = Folder + "/AppIcon.png";
        public const string RoundPath = Folder + "/AppIcon_Round.png";
        public const string BackgroundPath = Folder + "/AppIcon_Background.png";
        public const string ForegroundPath = Folder + "/AppIcon_Foreground.png";

        [MenuItem("Tools/MonsterRush/Generate App Icon")]
        public static void GenerateAndApply()
        {
            Directory.CreateDirectory(Folder);

            // Adaptive layers: 432 px = 108 dp at xxxhdpi. Content stays inside the central 66% safe zone.
            var background = new Raster(432, 432);
            HeroArt.DrawBackground(background);
            var foreground = new Raster(432, 432);
            HeroArt.DrawForeground(foreground, 0.74f);

            // Legacy and round icons: composite both layers with the ship larger, then mask.
            Raster legacy = HeroArt.Composite(512, 0.92f, circle: false);
            Raster round = HeroArt.Composite(512, 0.92f, circle: true);

            Texture2D bg = Save(background, BackgroundPath, transparent: false);
            Texture2D fg = Save(foreground, ForegroundPath, transparent: true);
            Texture2D legacyTexture = Save(legacy, LegacyPath, transparent: true);
            Save(round, RoundPath, transparent: true);

            Apply(bg, fg, legacyTexture);
            Debug.Log("[Icon] Generated adaptive, legacy and round app icons.");
        }

        private static Texture2D Save(Raster raster, string path, bool transparent)
        {
            Texture2D texture = raster.ToTexture(Path.GetFileNameWithoutExtension(path));
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = transparent;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void Apply(Texture2D background, Texture2D foreground, Texture2D legacy)
        {
            NamedBuildTarget target = NamedBuildTarget.Android;

            var adaptive = PlayerSettings.GetPlatformIcons(target, UnityEditor.Android.AndroidPlatformIconKind.Adaptive);
            foreach (PlatformIcon icon in adaptive)
            {
                icon.SetTextures(background, foreground);
            }

            PlayerSettings.SetPlatformIcons(target, UnityEditor.Android.AndroidPlatformIconKind.Adaptive, adaptive);

            // Round and legacy icons are derived by Unity from the adaptive layers (their own kinds are deprecated).
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { legacy }, IconKind.Any);
        }
    }
}
