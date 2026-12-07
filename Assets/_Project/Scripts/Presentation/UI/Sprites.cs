using UnityEngine;

namespace MonsterRush.Presentation.UI
{
    /// <summary>
    /// Procedurally generated, anti-aliased UI sprites (created once and cached), so the game needs no art assets.
    /// </summary>
    public static class Sprites
    {
        private static Sprite _white;
        private static Sprite _rounded;
        private static Sprite _circle;
        private static Sprite _ring;
        private static Sprite _softCircle;
        private static Sprite _cross;
        private static Sprite _background;
        private static Sprite _fade;
        private static Sprite _flame;
        private static readonly System.Collections.Generic.Dictionary<int, Sprite> GridLineSprites = new System.Collections.Generic.Dictionary<int, Sprite>();

        public static Sprite White => _white ? _white : _white = Build("white", 4, 4, (x, y) => 1f, 0);

        /// <summary>Rounded rectangle, 9-sliced with a 24 px corner radius.</summary>
        public static Sprite Rounded => _rounded ? _rounded : _rounded = Build("rounded", 64, 64, (x, y) => RoundedRect(x, y, 64, 64, 24), 24);

        /// <summary>Circle, 9-sliced so it also works as a pill (see <see cref="Ui.MakePill"/>).</summary>
        public static Sprite Circle => _circle ? _circle : _circle = Build("circle", 128, 128, (x, y) => Disc(x, y, 64, 64, 63), 63);

        public static Sprite Ring => _ring ? _ring : _ring = Build("ring", 128, 128, (x, y) =>
        {
            float d = Distance(x, y, 64, 64);
            return Mathf.Clamp01(Mathf.Min(63.5f - d, d - 51.5f) + 0.5f);
        }, 0);

        /// <summary>Opaque at the bottom, clear at the top (screen shading).</summary>
        public static Sprite Fade => _fade ? _fade : _fade = Build("fade", 4, 64, (x, y) =>
        {
            float t = 1f - y / 63f;
            return t * t * (3f - 2f * t);
        }, 0);

        /// <summary>Radial glow used for particles, flashes and fire.</summary>
        public static Sprite SoftCircle => _softCircle ? _softCircle : _softCircle = Build("soft", 64, 64, (x, y) =>
        {
            float t = Mathf.Clamp01(1f - Distance(x, y, 32, 32) / 32f);
            return t * t;
        }, 0);

        public static Sprite Cross => _cross ? _cross : _cross = Build("cross", 96, 96, (x, y) =>
        {
            float cx = x - 48f, cy = y - 48f;
            float d1 = Mathf.Abs(cx - cy) / 1.41421f;
            float d2 = Mathf.Abs(cx + cy) / 1.41421f;
            float along = Mathf.Max(Mathf.Abs(cx), Mathf.Abs(cy));
            float line = Mathf.Min(d1, d2);
            float a = Mathf.Clamp01(9f - line + 0.5f);
            return a * Mathf.Clamp01(40f - along + 0.5f);
        }, 0);

        /// <summary>Teardrop flame (white; tint it). Pointed at the top.</summary>
        public static Sprite Flame => _flame ? _flame : _flame = Build("flame", 64, 96, (x, y) =>
        {
            float t = y / 95f; // 0 = bottom
            float half = 30f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.62f)) * Mathf.Pow(1f - t, 0.45f) * 1.25f;
            float sway = Mathf.Sin(t * 5f) * 2.5f * t;
            float d = Mathf.Abs(x + 0.5f - 32f - sway) - half;
            return Mathf.Clamp01(0.5f - d * 0.8f) * Mathf.Clamp01(t * 14f);
        }, 0);

        /// <summary>Thin grid lines for an n×n board (white; tint it). Stretched over the board's grid rect.</summary>
        public static Sprite GridLines(int cells)
        {
            if (GridLineSprites.TryGetValue(cells, out Sprite cached) && cached != null)
            {
                return cached;
            }

            int cell = 40;
            int size = cells * cell;
            Sprite sprite = Build("grid" + cells, size, size, (x, y) =>
            {
                float fx = (x + 0.5f) % cell, fy = (y + 0.5f) % cell;
                float dx = Mathf.Min(fx, cell - fx), dy = Mathf.Min(fy, cell - fy);
                float d = Mathf.Min(dx, dy);
                return Mathf.Clamp01(1.5f - d);
            }, 0);
            GridLineSprites[cells] = sprite;
            return sprite;
        }

        /// <summary>Vertical navy gradient with a faint light spot near the top.</summary>
        public static Sprite Background
        {
            get
            {
                if (_background)
                {
                    return _background;
                }

                const int w = 64, h = 256;
                var texture = NewTexture("background", w, h);
                var pixels = new Color32[w * h];
                for (int y = 0; y < h; y++)
                {
                    float t = y / (h - 1f);
                    for (int x = 0; x < w; x++)
                    {
                        float spot = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x / (w - 1f), t), new Vector2(0.5f, 0.85f)) * 1.6f);
                        Color c = Color.Lerp(Palette.BackgroundBottom, Palette.BackgroundTop, t * t) + new Color(0.05f, 0.09f, 0.12f) * spot * spot;
                        c.a = 1f;
                        pixels[y * w + x] = c;
                    }
                }

                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                _background = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
                _background.name = "background";
                return _background;
            }
        }

        private static float Distance(float x, float y, float cx, float cy)
        {
            float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static float Disc(float x, float y, float cx, float cy, float r) => Mathf.Clamp01(r - Distance(x, y, cx, cy) + 0.5f);

        private static float RoundedRect(int x, int y, int w, int h, float r)
        {
            float px = x + 0.5f, py = y + 0.5f;
            float qx = Mathf.Max(Mathf.Abs(px - w / 2f) - (w / 2f - r), 0f);
            float qy = Mathf.Max(Mathf.Abs(py - h / 2f) - (h / 2f - r), 0f);
            float d = Mathf.Sqrt(qx * qx + qy * qy) - r;
            return Mathf.Clamp01(0.5f - d);
        }

        private static Texture2D NewTexture(string name, int w, int h) =>
            new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

        private static Sprite Build(string name, int w, int h, System.Func<int, int, float> alpha, int border)
        {
            Texture2D texture = NewTexture(name, w, h);
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha(x, y)) * 255f);
                    pixels[y * w + x] = new Color32(255, 255, 255, a);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            sprite.name = name;
            return sprite;
        }
    }
}
