using System.IO;
using UnityEngine;

namespace MonsterRush.Editor
{
    /// <summary>
    /// Captures the whole game (world + UI) into a portrait PNG without depending on the Game view's size or focus:
    /// the overlay canvas is temporarily rendered by the main camera into an offscreen RenderTexture.
    /// Used for the README screenshots (called through MCP execute_code).
    /// </summary>
    public static class ScreenshotTool
    {
        public static string Capture(string path, int width = 1080, int height = 2400)
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                return "no camera";
            }

            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            RenderMode oldMode = canvas.renderMode;
            Camera oldCamera = canvas.worldCamera;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
                canvas.sortingOrder = 5000;
                camera.targetTexture = rt;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = rt;
                var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                return "saved " + path;
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                canvas.renderMode = oldMode;
                canvas.worldCamera = oldCamera;
                rt.Release();
                Object.DestroyImmediate(rt);
            }
        }
    }
}
