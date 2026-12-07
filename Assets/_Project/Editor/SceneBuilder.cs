using System.IO;
using MonsterRush.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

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

        private static readonly Color FogColor = new Color(0.74f, 0.76f, 0.55f);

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
            cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 8f, -14f), Quaternion.Euler(25f, 0f, 0f));
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 32f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = FogColor;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            // Warm late-afternoon sun with soft shadows.
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.87f, 0.66f);
            sun.intensity = 1.45f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.72f;
            sun.transform.rotation = Quaternion.Euler(44f, -42f, 0f);

            // Gradient ambient and light fog for depth. Set in the scene so the fog shader variants are not stripped.
            RenderSettings.sun = sun;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.50f, 0.58f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.50f, 0.38f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.25f, 0.18f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogStartDistance = 41f;
            RenderSettings.fogEndDistance = 82f;

            new GameObject("Bootstrapper").AddComponent<Bootstrapper>();

            EditorSceneManager.SaveScene(scene, BootScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(BootScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[MonsterRush] Rebuilt {BootScenePath} and set it as the only build scene.");
        }
    }
}
