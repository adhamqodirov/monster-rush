using System;
using UnityEngine;

namespace MonsterRush.Presentation.UI
{
    /// <summary>
    /// The chunky cartoon slime monster used for the app icon and the main-menu hero image, painted in code so the
    /// icon and the in-game art always match. Design coordinates are in a 432×432 space (y up), like an adaptive icon layer.
    /// </summary>
    public static class HeroArt
    {
        private static readonly Color Outline = Palette.Hex(0x1A0F2B);
        private static readonly Color Slime = Palette.Hex(0x66E08A);
        private static readonly Color SlimeDark = Palette.Hex(0x1FA05A);
        private static readonly Color SlimeLight = Palette.Hex(0xB9FFC9);
        private static readonly Color Eye = Palette.Hex(0xFFF6E0);
        private static readonly Color Pupil = Palette.Hex(0x1A0F2B);

        private static Sprite _heroSprite;

        /// <summary>Menu hero: the monster on a transparent background.</summary>
        public static Sprite Hero
        {
            get
            {
                if (_heroSprite == null)
                {
                    const int size = 384;
                    var raster = new Raster(size, size);
                    DrawForeground(raster, size / 432f * 0.95f);
                    Texture2D texture = raster.ToTexture("hero");
                    _heroSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
                    _heroSprite.name = "hero";
                }

                return _heroSprite;
            }
        }

        /// <summary>Background + monster, masked to a rounded square (or a circle) like a store icon.</summary>
        public static Raster Composite(int size, float monsterScale, bool circle)
        {
            var raster = new Raster(size, size);
            DrawBackground(raster);
            var layer = new Raster(size, size);
            DrawForeground(layer, size / 432f * monsterScale);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    raster.Over(x, y, layer.Get(x, y), 1f);
                    float d = circle
                        ? Raster.Circle(x + 0.5f, y + 0.5f, half, half, half - 1f)
                        : Raster.RoundBox(x + 0.5f, y + 0.5f, half, half, half - 1f, half - 1f, size * 0.2f);
                    Color c = raster.Get(x, y);
                    c.a *= Mathf.Clamp01(0.5f - d);
                    raster.Set(x, y, c);
                }
            }

            return raster;
        }

        /// <summary>Moonlit purple night with a big pale moon.</summary>
        public static void DrawBackground(Raster r)
        {
            int w = r.Width, h = r.Height;
            Color top = Palette.Hex(0x5B2E91), bottom = Palette.Hex(0x1A0F2B);
            for (int y = 0; y < h; y++)
            {
                float v = y / (h - 1f);
                for (int x = 0; x < w; x++)
                {
                    float u = x / (w - 1f);
                    Color c = Color.Lerp(bottom, top, Mathf.Pow(v, 0.9f));
                    float moon = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.55f)) * 1.7f);
                    c = Color.Lerp(c, Palette.Hex(0xE9C8FF), moon * moon * 0.5f);
                    c.a = 1f;
                    r.Set(x, y, c);
                }
            }
        }

        /// <summary>The slime monster. <paramref name="scale"/> maps design units to pixels (1 = canvas width equals 432 units).</summary>
        public static void DrawForeground(Raster r, float scale)
        {
            float cx = r.Width * 0.5f, cy = r.Height * 0.5f;
            Func<float, float> inX = px => (px - cx) / scale + 216f;
            Func<float, float> inY = py => (py - cy) / scale + 216f;

            void Draw(Func<float, float, float> sdf, Func<float, float, Color> fill, float outline)
            {
                if (outline > 0f)
                {
                    r.Shape((px, py) => (sdf(inX(px), inY(py)) - outline) * scale, Outline);
                }

                r.Shape((px, py) => sdf(inX(px), inY(py)) * scale, (px, py) => fill(inX(px), inY(py)));
            }

            void Solid(Func<float, float, float> sdf, Color color, float outline = 0f) => Draw(sdf, (x, y) => color, outline);

            const float O = 7f;

            // Ground shadow.
            Solid((x, y) => Raster.Ellipse(x, y, 216f, 104f, 130f, 22f), new Color(0f, 0f, 0f, 0.35f));

            // Body: a wide blob, flat at the bottom.
            Func<float, float, float> body = (x, y) => Mathf.Min(
                Raster.Ellipse(x, y, 216f, 190f, 128f, 104f),
                Raster.RoundBox(x, y, 216f, 138f, 128f, 36f, 30f));
            Draw(body, (x, y) => Color.Lerp(SlimeDark, Slime, Mathf.Clamp01((y - 110f) / 170f)), O);

            // Glossy highlight.
            Solid((x, y) => Raster.Ellipse(x, y, 150f, 250f, 34f, 18f), SlimeLight.WithAlpha(0.8f));

            // Eyes.
            foreach (float ex in new[] { 168f, 264f })
            {
                Solid((x, y) => Raster.Circle(x, y, ex, 196f, 34f), Eye, 5f);
                Solid((x, y) => Raster.Circle(x, y, ex + 4f, 192f, 15f), Pupil);
                Solid((x, y) => Raster.Circle(x, y, ex + 9f, 199f, 5f), Color.white);
            }

            // Grumpy brows.
            Solid((x, y) => Raster.Segment(x, y, 130f, 244f, 188f, 232f, 7f), Outline);
            Solid((x, y) => Raster.Segment(x, y, 302f, 244f, 244f, 232f, 7f), Outline);

            // Mouth with two fangs.
            Solid((x, y) => Raster.RoundBox(x, y, 216f, 134f, 54f, 17f, 14f), Pupil);
            Solid((x, y) => Raster.Polygon(x, y, new[] { new Vector2(186f, 148f), new Vector2(204f, 148f), new Vector2(195f, 124f) }), Eye);
            Solid((x, y) => Raster.Polygon(x, y, new[] { new Vector2(228f, 148f), new Vector2(246f, 148f), new Vector2(237f, 124f) }), Eye);
        }
    }
}
