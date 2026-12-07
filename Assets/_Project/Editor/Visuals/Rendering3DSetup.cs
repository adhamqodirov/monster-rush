using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MonsterRush.Editor
{
    /// <summary>
    /// Creates the 3D URP renderer, the High/Low pipeline assets and the two post-processing profiles, and makes High the
    /// project's pipeline. Everything is built through the API so no asset YAML is edited by hand.
    /// </summary>
    public static class Rendering3DSetup
    {
        public const string Folder = "Assets/_Project/Settings";
        public const string RendererPath = Folder + "/Renderer3D.asset";
        public const string HighPath = Folder + "/URP3D_High.asset";
        public const string LowPath = Folder + "/URP3D_Low.asset";
        public const string HighVolumePath = Folder + "/PostHigh.asset";
        public const string LowVolumePath = Folder + "/PostLow.asset";

        [MenuItem("Tools/MonsterRush/Setup 3D Rendering")]
        public static void Setup()
        {
            Directory.CreateDirectory(Folder);
            UniversalRendererData renderer = LoadOrCreateRenderer();
            UniversalRenderPipelineAsset high = LoadOrCreatePipeline(HighPath, renderer);
            UniversalRenderPipelineAsset low = LoadOrCreatePipeline(LowPath, renderer);
            Configure(high, shadows: true, msaa: 2, renderScale: 0.9f);
            Configure(low, shadows: false, msaa: 1, renderScale: 0.75f);

            CreateVolume(HighVolumePath, high: true);
            CreateVolume(LowVolumePath, high: false);

            GraphicsSettings.defaultRenderPipeline = high;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                // One level holds the Low asset so the build keeps the shader variants the Low preset needs at runtime.
                QualitySettings.renderPipeline = i == 0 ? low : high;
            }

            QualitySettings.SetQualityLevel(current, false);
            PlayerSettings.colorSpace = ColorSpace.Linear;
            AssetDatabase.SaveAssets();
            Debug.Log("[Rendering] 3D URP renderer, High/Low pipelines and post profiles are set up.");
        }

        private static UniversalRendererData LoadOrCreateRenderer()
        {
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(data, RendererPath);
                data.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                ResourceReloader.ReloadAllNullIn(data, UniversalRenderPipelineAsset.packagePath);
            }

            data.renderingMode = RenderingMode.Forward;
            EditorUtility.SetDirty(data);
            return data;
        }

        private static UniversalRenderPipelineAsset LoadOrCreatePipeline(string path, UniversalRendererData renderer)
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (asset == null)
            {
                asset = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(asset, path);
            }

            return asset;
        }

        private static void Configure(UniversalRenderPipelineAsset asset, bool shadows, int msaa, float renderScale)
        {
            var so = new SerializedObject(asset);
            Set(so, "m_SupportsHDR", shadows);
            Set(so, "m_MSAA", msaa);
            Set(so, "m_RenderScale", renderScale);
            Set(so, "m_RequireDepthTexture", false);
            Set(so, "m_RequireOpaqueTexture", false);
            Set(so, "m_MainLightShadowsSupported", shadows);
            Set(so, "m_MainLightShadowmapResolution", 2048);
            Set(so, "m_ShadowDistance", 52f);
            Set(so, "m_ShadowCascadeCount", 1);
            Set(so, "m_SoftShadowsSupported", shadows);
            Set(so, "m_SoftShadowQuality", 2);
            Set(so, "m_ShadowDepthBias", 1.2f);
            Set(so, "m_ShadowNormalBias", 0.8f);
            Set(so, "m_AdditionalLightsRenderingMode", 0);
            Set(so, "m_UseSRPBatcher", true);
            Set(so, "m_ColorGradingLutSize", 16);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        private static void Set(SerializedObject so, string name, object value)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p == null)
            {
                Debug.LogWarning("[Rendering] URP asset has no property " + name);
                return;
            }

            switch (value)
            {
                case bool b: p.boolValue = b; break;
                case int i: p.intValue = i; break;
                case float f: p.floatValue = f; break;
            }
        }

        private static void CreateVolume(string path, bool high)
        {
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var tone = Add<Tonemapping>(profile);
            tone.mode.Override(TonemappingMode.Neutral);

            var color = Add<ColorAdjustments>(profile);
            color.postExposure.Override(0.12f);
            color.contrast.Override(12f);
            color.saturation.Override(18f);
            color.colorFilter.Override(new Color(1f, 0.965f, 0.915f));

            if (high)
            {
                var bloom = Add<Bloom>(profile);
                bloom.threshold.Override(1.05f);
                bloom.intensity.Override(0.9f);
                bloom.scatter.Override(0.62f);
                bloom.highQualityFiltering.Override(false);
                bloom.maxIterations.Override(5);

                var vignette = Add<Vignette>(profile);
                vignette.intensity.Override(0.27f);
                vignette.smoothness.Override(0.5f);
                vignette.color.Override(new Color(0.08f, 0.04f, 0.1f));
            }

            EditorUtility.SetDirty(profile);
        }

        private static T Add<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T component = profile.Add<T>();
            component.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }
    }
}
