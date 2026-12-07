using System;
using MonsterRush.Presentation.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MonsterRush.Presentation.World
{
    /// <summary>
    /// The 3D world shared by the menu and the run: camera, sun, fog, post-processing, ground, nature props, ambient fireflies
    /// and the quality preset. Gameplay positions are 2D (x, y) and appear on the ground plane as (x, 0, y).
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class Stage : MonoBehaviour
    {
        private const int Fireflies = 36;

        private readonly Vector3[] _flies = new Vector3[Fireflies];
        private Light _sun;
        private Volume _volume;
        private Transform _ground;
        private PropField _props;
        private Transform _menuHero;
        private string _menuHeroId;

        public VisualLibrary Library { get; private set; }
        public WorldRenderer Renderer { get; } = new WorldRenderer();
        public Camera Camera { get; private set; }
        public bool Low { get; private set; }

        /// <summary>Ground point the environment is built around (the hero).</summary>
        public Vector2 Focus { get; set; }

        /// <summary>Adds the gameplay's instances for this frame; null in the menu.</summary>
        public Action<WorldRenderer> DrawGameplay;

        /// <summary>When true the camera slowly orbits the idle hero (main menu).</summary>
        public bool Diorama { get; private set; }

        public static Vector3 ToWorld(Vector2 p, float height = 0f) => new Vector3(p.x, height, p.y);

        public static Stage Create(Camera camera)
        {
            var stage = new GameObject("Stage").AddComponent<Stage>();
            stage.Init(camera);
            return stage;
        }

        private void Init(Camera camera)
        {
            Library = VisualLibrary.Load();
            Camera = camera;
            camera.orthographic = false;
            camera.fieldOfView = CameraRig.FieldOfView;
            camera.nearClipPlane = 1f;
            camera.farClipPlane = 140f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = RenderSettings.fogColor;
            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.None;

            _sun = RenderSettings.sun != null ? RenderSettings.sun : FindFirstObjectByType<Light>();
            Shader.SetGlobalColor("_MR_AmbientSky", new Color(0.50f, 0.58f, 0.78f).linear);
            Shader.SetGlobalColor("_MR_AmbientGround", new Color(0.36f, 0.30f, 0.24f).linear);

            _volume = new GameObject("PostProcessing").AddComponent<Volume>();
            _volume.transform.SetParent(transform, false);
            _volume.isGlobal = true;
            _volume.priority = 10f;

            var ground = new GameObject("Ground", typeof(MeshFilter), typeof(MeshRenderer));
            ground.transform.SetParent(transform, false);
            ground.GetComponent<MeshFilter>().sharedMesh = Library.GroundMesh;
            var renderer = ground.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Library.GroundMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            _ground = ground.transform;

            _props = new PropField(Library);
            var rng = new System.Random(7);
            for (int i = 0; i < Fireflies; i++)
            {
                _flies[i] = new Vector3((float)rng.NextDouble() * 20f - 10f, 0.3f + (float)rng.NextDouble() * 2.2f, (float)rng.NextDouble() * 28f - 10f);
            }
        }

        public void SetQuality(bool low)
        {
            Low = low;
            QualitySettings.renderPipeline = low ? Library.LowPipeline : Library.HighPipeline;
            _volume.sharedProfile = low ? Library.LowPost : Library.HighPost;
            if (_sun != null)
            {
                _sun.shadows = low ? LightShadows.None : LightShadows.Soft;
            }
        }

        // ----- menu diorama -----

        public void ShowDiorama(string heroId)
        {
            Diorama = true;
            DrawGameplay = null;
            Focus = Vector2.zero;
            if (_menuHero == null || _menuHeroId != heroId)
            {
                ClearMenuHero();
                _menuHeroId = heroId;
                _menuHero = Instantiate(Library.HeroPrefab(heroId), transform).transform;
                _menuHero.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));
            }
        }

        public void HideDiorama()
        {
            Diorama = false;
            ClearMenuHero();
        }

        private void ClearMenuHero()
        {
            if (_menuHero != null)
            {
                Destroy(_menuHero.gameObject);
                _menuHero = null;
            }
        }

        private void LateUpdate()
        {
            if (Diorama)
            {
                UpdateDioramaCamera();
            }

            Draw();
        }

        /// <summary>Queues everything for this frame (also used by the screenshot tool to redraw outside the player loop).</summary>
        public void Draw()
        {
            _ground.position = new Vector3(Focus.x, 0f, Focus.y + 10f);
            Renderer.Clear();
            _props.Draw(Renderer, Focus, Low);
            DrawFireflies();
            DrawGameplay?.Invoke(Renderer);
            Renderer.Submit();
            UpdateOccluderFade();
        }

        private void UpdateDioramaCamera()
        {
            float t = Time.unscaledTime;
            float yaw = Mathf.Sin(t * 0.11f) * 38f;
            Quaternion rotation = Quaternion.Euler(13f, yaw, 0f);
            // The hero stands in the middle band of the screen, between the title and the buttons.
            var target = new Vector3(0f, 0.35f, 0f);
            float aspect = Mathf.Max(0.3f, Camera.aspect);
            float distance = Mathf.Clamp(5.6f / aspect, 9f, 15f);
            Camera.transform.SetPositionAndRotation(target - rotation * Vector3.forward * distance, rotation);
        }

        private void UpdateOccluderFade()
        {
            Vector4 value = Vector4.zero;
            if (!Diorama)
            {
                Vector3 hero = ToWorld(Focus, 1f);
                Vector3 screen = Camera.WorldToScreenPoint(hero);
                value = new Vector4(screen.x, screen.y, screen.z, Camera.pixelHeight * 0.085f);
            }

            Shader.SetGlobalVector("_MR_HeroScreen", value);
        }

        private void DrawFireflies()
        {
            float t = Time.unscaledTime;
            Quaternion face = Camera.transform.rotation;
            var color = new Color(2.2f, 1.9f, 0.7f, 1f);
            int step = Low ? 3 : 1;
            for (int i = 0; i < Fireflies; i += step)
            {
                Vector3 home = _flies[i];
                // Wrap around the focus so the swarm follows the hero without visibly moving with them.
                float x = Mathf.Repeat(home.x - Focus.x + 10f, 20f) - 10f + Focus.x;
                float z = Mathf.Repeat(home.z - Focus.y + 10f, 28f) - 10f + Focus.y;
                var p = new Vector3(x + Mathf.Sin(t * 0.6f + i) * 0.6f, home.y + Mathf.Sin(t * 1.3f + i * 2f) * 0.25f, z + Mathf.Cos(t * 0.5f + i) * 0.6f);
                float twinkle = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(t * 1.7f + i * 1.9f));
                Color c = color;
                c.a = twinkle * 0.8f;
                Renderer.AddFx(Library.Quad, Library.Glow, Matrix4x4.TRS(p, face, Vector3.one * 0.16f), c);
            }
        }

        private void OnDestroy()
        {
#if UNITY_EDITOR
            // The assignment above persists in the project's quality settings; put the High pipeline back after Play mode.
            if (Library != null)
            {
                QualitySettings.renderPipeline = Library.HighPipeline;
            }
#endif
        }
    }
}
