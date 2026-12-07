using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MonsterRush.Editor
{
    /// <summary>One-click Android APK build into Builds/MonsterRush.apk (Builds/ is git-ignored).</summary>
    public static class AndroidBuilder
    {
        public const string OutputPath = "Builds/MonsterRush.apk";

        [MenuItem("Tools/MonsterRush/Build Android APK")]
        public static void BuildApk()
        {
            ProjectConfigurator.Apply();
            if (!File.Exists(SceneBuilder.BootScenePath))
            {
                SceneBuilder.RebuildScenes();
            }

            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                Debug.LogError("[MonsterRush] No enabled scenes in Build Settings. Run Tools/MonsterRush/Rebuild Scenes.");
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            EditorUserBuildSettings.buildAppBundle = false;

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                long bytes = new FileInfo(OutputPath).Length;
                Debug.Log($"[MonsterRush] APK built: {Path.GetFullPath(OutputPath)} ({bytes / (1024f * 1024f):0.0} MB) " +
                          $"in {summary.totalTime.TotalSeconds:0}s.");
            }
            else
            {
                Debug.LogError($"[MonsterRush] Android build {summary.result}: {summary.totalErrors} error(s). See the console above.");
            }
        }
    }
}
