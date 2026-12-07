using UnityEngine;

namespace MonsterRush.Presentation.UI
{
    /// <summary>
    /// Tiny CPU rasteriser: a float RGBA canvas with anti-aliased signed-distance shapes composited with "over".
    /// Used to paint ship sprites at startup (and the app icon in the editor). Coordinates are pixels, y up.
    /// </summary>
    public sealed class Raster
    {
        private readonly Color[] _pixels;

        public Raster(int width, int height)
        {
            Width = width;
            Height = height;
            _pixels = new Color[width * height];
        }

        public int Width { get; }
        public int Height { get; }

        public Color Get(int x, int y) => _pixels[y * Width + x];

        public void Set(int x, int y, Color color) => _pixels[y * Width + x] = color;

        public void Fill(Color color)
        {
            for (int i = 0; i < _pixels.Length; i++)
            {
                _pixels[i] = color;
            }
        }

        /// <summary>Composites <paramref name="color"/> (alpha scaled by <paramref name="coverage"/>) over the pixel.</summary>
        public void Over(int x, int y, Color color, float coverage)
        {
            float a = color.a * Mathf.Clamp01(coverage);
            if (a <= 0f)
            {
                return;
            }

            ref Color dst = ref _pixels[y * Width + x];
            float outA = a + dst.a * (1f - a);
            if (outA <= 0f)
            {
                return;
            }

            dst.r = (color.r * a + dst.r * dst.a * (1f - a)) / outA;
            dst.g = (color.g * a + dst.g * dst.a * (1f - a)) / outA;
            dst.b = (color.b * a + dst.b * dst.a * (1f - a)) / outA;
            dst.a = outA;
        }

        /// <summary>Paints every pixel for which <paramref name="shade"/> returns a colour with alpha &gt; 0.</summary>
        public void Paint(System.Func<float, float, Color> shade)
        {
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    Color c = shade(x + 0.5f, y + 0.5f);
                    if (c.a > 0f)
                    {
                        Over(x, y, c, 1f);
                    }
                }
            }
        }

        /// <summary>Fills where the signed distance <paramref name="sdf"/> is negative (inside), anti-aliased.</summary>
        public void Shape(System.Func<float, float, float> sdf, Color color)
        {
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    float d = sdf(x + 0.5f, y + 0.5f);
                    if (d < 0.5f)
                    {
                        Over(x, y, color, 0.5f - d);
                    }
                }
            }
        }

        /// <summary>Like <see cref="Shape"/> but the colour varies by position.</summary>
        public void Shape(System.Func<float, float, float> sdf, System.Func<float, float, Color> shade)
        {
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    float d = sdf(x + 0.5f, y + 0.5f);
                    if (d < 0.5f)
                    {
                        Over(x, y, shade(x + 0.5f, y + 0.5f), 0.5f - d);
                    }
                }
            }
        }

        public Texture2D ToTexture(string name, bool mipmaps = false)
        {
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, mipmaps)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var colors = new Color32[_pixels.Length];
            for (int i = 0; i < colors.Length; i++)
            {
                colors[i] = _pixels[i];
            }

            texture.SetPixels32(colors);
            texture.Apply(mipmaps, false);
            return texture;
        }

        // ----- signed distance helpers (negative inside) -----

        public static float Circle(float x, float y, float cx, float cy, float r)
        {
            float dx = x - cx, dy = y - cy;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }

        public static float RoundBox(float x, float y, float cx, float cy, float halfW, float halfH, float radius)
        {
            float qx = Mathf.Abs(x - cx) - halfW + radius;
            float qy = Mathf.Abs(y - cy) - halfH + radius;
            float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
        }

        public static float Ellipse(float x, float y, float cx, float cy, float rx, float ry)
        {
            float nx = (x - cx) / rx, ny = (y - cy) / ry;
            float k = Mathf.Sqrt(nx * nx + ny * ny);
            return (k - 1f) * Mathf.Min(rx, ry);
        }

        /// <summary>Signed distance to a simple polygon (negative inside).</summary>
        public static float Polygon(float x, float y, Vector2[] points)
        {
            float best = float.MaxValue;
            bool inside = false;
            int n = points.Length;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                Vector2 a = points[i], b = points[j];
                float bax = b.x - a.x, bay = b.y - a.y;
                float pax = x - a.x, pay = y - a.y;
                float h = Mathf.Clamp01((pax * bax + pay * bay) / (bax * bax + bay * bay));
                float dx = pax - bax * h, dy = pay - bay * h;
                best = Mathf.Min(best, dx * dx + dy * dy);
                if ((a.y > y) != (b.y > y) && x < (b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x)
                {
                    inside = !inside;
                }
            }

            float d = Mathf.Sqrt(best);
            return inside ? -d : d;
        }

        /// <summary>Distance to a segment, minus half the thickness.</summary>
        public static float Segment(float x, float y, float ax, float ay, float bx, float by, float thickness)
        {
            float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay;
            float h = Mathf.Clamp01((pax * bax + pay * bay) / (bax * bax + bay * bay));
            float dx = pax - bax * h, dy = pay - bay * h;
            return Mathf.Sqrt(dx * dx + dy * dy) - thickness * 0.5f;
        }
    }
}
