using MonsterRush.Presentation.World;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MonsterRush.Presentation.UI
{
    /// <summary>
    /// Photographs a hero model into a render texture, far away from the play area: the rotating previews on the hero select
    /// screen and the portrait on the HUD.
    /// </summary>
    public sealed class PortraitStudio : MonoBehaviour
    {
        private static int _slots;

        private Transform _model;
        private Camera _camera;
        private float _spin;
        private float _baseYaw;

        public RenderTexture Texture { get; private set; }

        /// <param name="bust">Head-and-shoulders framing (portrait) instead of the whole body (preview card).</param>
        public static PortraitStudio Create(VisualLibrary library, string heroId, int width, int height, bool bust, float spinDegreesPerSecond, Color background)
        {
            var studio = new GameObject("PortraitStudio").AddComponent<PortraitStudio>();
            studio.transform.position = new Vector3(2000f + 40f * (_slots++ % 16), 0f, -2000f);
            studio.Build(library, heroId, width, height, bust, spinDegreesPerSecond, background);
            return studio;
        }

        private void Build(VisualLibrary library, string heroId, int width, int height, bool bust, float spin, Color background)
        {
            _spin = spin;
            _baseYaw = 160f;
            _model = Instantiate(library.HeroPrefab(heroId), transform).transform;
            _model.localPosition = Vector3.zero;
            _model.localRotation = Quaternion.Euler(0f, _baseYaw, 0f);

            Texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { name = "Portrait " + heroId, antiAliasing = 2 };

            var cameraObject = new GameObject("Camera");
            cameraObject.transform.SetParent(transform, false);
            _camera = cameraObject.AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = background;
            _camera.fieldOfView = 24f;
            _camera.nearClipPlane = 0.5f;
            _camera.farClipPlane = 30f;
            _camera.allowHDR = false;
            _camera.targetTexture = Texture;
            _camera.depth = -10f;
            UniversalAdditionalCameraData data = _camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.renderShadows = false;

            float lookAt = bust ? 1.62f : 1.12f;
            float distance = bust ? 3.1f : 6.3f;
            cameraObject.transform.localPosition = new Vector3(0f, lookAt + distance * 0.1f, -distance);
            cameraObject.transform.localRotation = Quaternion.Euler(5.7f, 0f, 0f);
        }

        private void Update()
        {
            if (_spin != 0f)
            {
                _model.localRotation = Quaternion.Euler(0f, _baseYaw + Time.unscaledTime * _spin, 0f);
            }
        }

        private void OnDestroy()
        {
            if (Texture != null)
            {
                _camera.targetTexture = null;
                Texture.Release();
                Destroy(Texture);
            }
        }
    }
}
