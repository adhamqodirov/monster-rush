using System.IO;
using MonsterRush.Core;
using MonsterRush.Presentation;
using UnityEditor;
using UnityEngine;

namespace MonsterRush.Editor
{
    /// <summary>Writes the default balance into Resources/Content/GameContent.asset, ready to be tuned in the Inspector.</summary>
    public static class ContentBuilder
    {
        private const string Folder = "Assets/_Project/Resources/Content";
        public const string Path = Folder + "/GameContent.asset";

        [MenuItem("Tools/MonsterRush/Build Content Asset")]
        public static void Build()
        {
            Directory.CreateDirectory(Folder);
            var asset = AssetDatabase.LoadAssetAtPath<ContentAsset>(Path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<ContentAsset>();
                AssetDatabase.CreateAsset(asset, Path);
            }

            asset.Content = DefaultContent.Create();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Debug.Log("[Content] Wrote " + Path + " from the default balance.");
        }
    }
}
