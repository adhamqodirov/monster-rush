using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MonsterRush.Editor
{
    /// <summary>Import settings for the third-party models and textures: no materials/cameras, mesh compression, read/write off,
    /// two bone weights, looping locomotion clips and ASTC textures on Android.</summary>
    public sealed class QuaterniusPostprocessor : AssetPostprocessor
    {
        public override uint GetVersion() => 5;

        private bool Ours => assetPath.StartsWith(QuaterniusImporter.Root, StringComparison.Ordinal);

        private bool IsCharacter => assetPath.StartsWith(QuaterniusImporter.Heroes, StringComparison.Ordinal) ||
                                    assetPath.StartsWith(QuaterniusImporter.Monsters, StringComparison.Ordinal);

        private void OnPreprocessModel()
        {
            if (!Ours)
            {
                return;
            }

            var importer = (ModelImporter)assetImporter;
            // Props and nature keep their (embedded) material names so the builder can pick the right texture per submesh.
            // Characters use one texture each and need none. Embedded materials never reach the build.
            importer.materialImportMode = IsCharacter
                ? ModelImporterMaterialImportMode.None
                : ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.importVisibility = false;
            importer.isReadable = false;
            importer.importTangents = ModelImporterTangents.None;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            if (IsCharacter)
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = true;
                importer.animationCompression = ModelImporterAnimationCompression.Optimal;
                importer.skinWeights = ModelImporterSkinWeights.Custom;
                importer.maxBonesPerVertex = 2;
            }
            else
            {
                importer.animationType = ModelImporterAnimationType.None;
                importer.importAnimation = false;
            }
        }

        private void OnPreprocessAnimation()
        {
            if (!Ours || !IsCharacter)
            {
                return;
            }

            var importer = (ModelImporter)assetImporter;
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            string[] looping = { "Idle", "Walk", "Run", "Flying_Idle", "Fast_Flying", "Idle_Weapon", "Run_Weapon", "Run_Holding" };
            foreach (ModelImporterClipAnimation clip in clips)
            {
                string shortName = clip.name.Substring(clip.name.LastIndexOf('|') + 1);
                clip.loopTime = looping.Contains(shortName);
            }

            importer.clipAnimations = clips;
        }

        private void OnPreprocessTexture()
        {
            if (!Ours)
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            bool foliage = assetPath.Contains("Lea") || assetPath.Contains("Flowers");
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = true;
            importer.isReadable = false;
            importer.alphaIsTransparency = foliage;
            importer.mipMapsPreserveCoverage = foliage;
            importer.alphaTestReferenceValue = 0.4f;
            int size = assetPath.Contains("Atlas_Monsters") || assetPath.StartsWith(QuaterniusImporter.Heroes, StringComparison.Ordinal) ? 1024 : 512;
            importer.maxTextureSize = size;
            var android = new TextureImporterPlatformSettings
            {
                name = "Android",
                overridden = true,
                maxTextureSize = size,
                format = TextureImporterFormat.ASTC_6x6
            };
            importer.SetPlatformTextureSettings(android);
        }
    }
}
