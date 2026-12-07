using System.IO;
using MonsterRush.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MonsterRush.Editor
{
    /// <summary>
    /// Creates the game's only scene from code, so no scene YAML is ever edited by hand. The Boot scene holds a
    /// camera and the <see cref="Bootstrapper"/>; all UI is built at runtime.
    /// </summary>
    public static class SceneBuilder
    {
        public const string ScenesFolder = "Assets/_Project/Scenes";
        public const string BootScenePath = ScenesFolder + "/Boot.unity";

        [MenuItem("Tools/MonsterRush/Rebuild Scenes")]
        public static void RebuildScenes()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Directory.CreateDirectory(ScenesFolder);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.024f, 0.075f, 0.157f);

            new GameObject("Bootstrapper").AddComponent<Bootstrapper>();

            EditorSceneManager.SaveScene(scene, BootScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(BootScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[MonsterRush] Rebuilt {BootScenePath} and set it as the only build scene.");
        }
    }
}
