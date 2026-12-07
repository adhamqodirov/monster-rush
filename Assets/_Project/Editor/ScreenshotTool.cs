using System.IO;
using MonsterRush.Presentation;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MonsterRush.Editor
{
    /// <summary>
    /// Portrait screenshots (world + UI) independent of the Game view's size, for the README (called through MCP execute_code).
    /// <see cref="Begin"/> redirects the main camera into an offscreen texture and moves the canvas onto an overlay camera, so
    /// the game keeps running at 1080×2400; <see cref="Save"/> writes the latest frame; <see cref="End"/> restores everything.
    /// </summary>
    public static class ScreenshotTool
    {
        private static RenderTexture _target;
        private static Camera _uiCamera;
        private static Canvas _canvas;

        public static string Begin(int width = 1080, int height = 2400)
        {
            End();
            Camera camera = Camera.main;
            var app = Object.FindFirstObjectByType<App>();
            if (camera == null || app == null)
            {
                return "not in play mode";
            }

            _canvas = app.Canvas;
            _target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = _target;

            _uiCamera = new GameObject("ScreenshotUiCamera").AddComponent<Camera>();
            // Runtime-built UI objects sit on mixed layers; the camera is far below the world, so it only sees the canvas.
            _uiCamera.cullingMask = ~0;
            _uiCamera.orthographic = true;
            _uiCamera.targetTexture = _target; // the canvas sizes itself from its camera's pixel rect
            _uiCamera.transform.position = new Vector3(0f, -500f, 0f);
            UniversalAdditionalCameraData ui = _uiCamera.GetUniversalAdditionalCameraData();
            ui.renderType = CameraRenderType.Overlay;
            ui.renderPostProcessing = false;
            camera.GetUniversalAdditionalCameraData().cameraStack.Add(_uiCamera);

            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = _uiCamera;
            _canvas.planeDistance = 5f;
            return "ready";
        }

        public static string Save(string path)
        {
            if (_target == null)
            {
                return "call Begin first";
            }

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = _target;
            var texture = new Texture2D(_target.width, _target.height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, _target.width, _target.height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            return "saved " + path;
        }

        public static void End()
        {
            if (_target == null)
            {
                return;
            }

            Camera camera = Camera.main;
            if (camera != null)
            {
                camera.targetTexture = null;
                camera.GetUniversalAdditionalCameraData().cameraStack.Remove(_uiCamera);
            }

            if (_canvas != null)
            {
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }

            if (_uiCamera != null)
            {
                Object.DestroyImmediate(_uiCamera.gameObject);
            }

            _target.Release();
            Object.DestroyImmediate(_target);
            _target = null;
        }
    }
}
