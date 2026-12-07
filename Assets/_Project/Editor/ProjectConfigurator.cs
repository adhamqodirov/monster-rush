using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace MonsterRush.Editor
{
    /// <summary>Applies the Android player settings from AUTOPILOT.md A5 through the API (no hand-edited asset YAML).</summary>
    public static class ProjectConfigurator
    {
        public const string CompanyName = "AdhamQodirov";
        public const string ProductName = "Monster Rush";
        public const string PackageId = "com.adhamqodirov.monsterrush";
        public const string Version = "1.0.0";
        public const int VersionCode = 2;

        [MenuItem("Tools/MonsterRush/Apply Player Settings")]
        public static void Apply()
        {
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);
            PlayerSettings.Android.bundleVersionCode = VersionCode;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.useCustomKeystore = false;

            IconGenerator.GenerateAndApply();

            AssetDatabase.SaveAssets();
            Debug.Log($"[MonsterRush] Player settings applied: {ProductName} {Version} ({PackageId}), IL2CPP ARM64, portrait, " +
                      $"min SDK {PlayerSettings.Android.minSdkVersion}.");
        }
    }
}
