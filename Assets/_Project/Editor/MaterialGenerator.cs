using System.IO;
using UnityEditor;
using UnityEngine;

namespace MonsterRush.Editor
{
    /// <summary>Creates the unlit sprite material in Resources so the shader is included in builds (no Shader.Find at runtime).</summary>
    public static class MaterialGenerator
    {
        private const string Folder = "Assets/_Project/Resources/Materials";
        public const string SpriteUnlitPath = Folder + "/SpriteUnlit.mat";

        [MenuItem("Tools/MonsterRush/Generate Materials")]
        public static void Generate()
        {
            Directory.CreateDirectory(Folder);
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null)
            {
                Debug.LogError("[Materials] URP 2D Sprite-Unlit-Default shader not found.");
                return;
            }

            AssetDatabase.DeleteAsset(SpriteUnlitPath);
            AssetDatabase.CreateAsset(new Material(shader) { name = "SpriteUnlit" }, SpriteUnlitPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Materials] Generated " + SpriteUnlitPath);
        }
    }
}
