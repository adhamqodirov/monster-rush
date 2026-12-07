using System;
using System.Collections.Generic;
using UnityEngine;

namespace MonsterRush.Presentation.UI
{
    /// <summary>Painted icons for weapons, passives, currency and map markers (generated once, no image files).</summary>
    public static class Icons
    {
        private const int S = 128;

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static readonly Color Ink = Palette.Hex(0x140C06);

        public static Sprite Coin => Get("coin");
        public static Sprite Skull => Get("skull");
        public static Sprite Crown => Get("crown");
        public static Sprite Arrowhead => Get("arrowhead");
        public static Sprite Dot => Get("dot");

        /// <summary>Icon for a weapon, passive or card id (see the content definitions).</summary>
        public static Sprite Get(string id)
        {
            if (!Cache.TryGetValue(id, out Sprite sprite) || sprite == null)
            {
                var r = new Raster(S, S);
                Paint(r, id);
                Texture2D texture = r.ToTexture(id, mipmaps: true);
                texture.filterMode = FilterMode.Trilinear;
                Cache[id] = sprite = Sprite.Create(texture, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
                sprite.name = id;
            }

            return sprite;
        }

        private static void Draw(Raster r, Func<float, float, float> sdf, Color color, float outline = 6f)
        {
            if (outline > 0f)
            {
                r.Shape((x, y) => sdf(x, y) - outline, Ink);
            }

            r.Shape(sdf, color);
        }

        private static Func<float, float, float> Poly(params float[] xy)
        {
            var points = new Vector2[xy.Length / 2];
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
            }

            return (x, y) => Raster.Polygon(x, y, points);
        }

        private static Func<float, float, float> Disc(float cx, float cy, float radius) => (x, y) => Raster.Circle(x, y, cx, cy, radius);

        private static Func<float, float, float> Line(float ax, float ay, float bx, float by, float width) =>
            (x, y) => Raster.Segment(x, y, ax, ay, bx, by, width);

        private static Func<float, float, float> Box(float cx, float cy, float hw, float hh, float radius) =>
            (x, y) => Raster.RoundBox(x, y, cx, cy, hw, hh, radius);

        private static void Paint(Raster r, string id)
        {
            Color C(int rgb) => Palette.Hex(rgb);
            switch (id)
            {
                case "magic_bolt":
                    Draw(r, Line(22, 22, 70, 70, 20), C(0x2E6FD8));
                    Draw(r, Disc(80, 80, 28), C(0x6CC3FF));
                    Draw(r, Disc(86, 87, 11), C(0xEAFBFF), 0f);
                    break;
                case "axes":
                    Draw(r, Line(28, 18, 88, 100, 14), C(0x8A5A2B));
                    Draw(r, Poly(66, 108, 34, 110, 26, 78, 48, 62, 78, 90), C(0xC9D2DC));
                    Draw(r, Poly(90, 106, 112, 100, 116, 70, 96, 60, 80, 90), C(0xAAB6C4));
                    break;
                case "lightning":
                    Draw(r, Poly(78, 120, 28, 60, 58, 62, 44, 8, 102, 76, 68, 74), C(0x7FD4FF));
                    Draw(r, Poly(73, 105, 48, 70, 68, 70, 58, 34, 88, 76, 66, 76), C(0xF2FDFF), 0f);
                    break;
                case "aura":
                    Draw(r, (x, y) => Mathf.Abs(Raster.Circle(x, y, 64, 64, 44)) - 8f, C(0xFFD35C));
                    Draw(r, Disc(64, 64, 20), C(0xFFF4C2));
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4f;
                        Draw(r, Disc(64 + Mathf.Cos(a) * 44, 64 + Mathf.Sin(a) * 44, 7), C(0xFFF4C2), 3f);
                    }

                    break;
                case "piercing_arrow":
                    Draw(r, Line(26, 26, 92, 92, 11), C(0xC48A4B));
                    Draw(r, Poly(112, 112, 70, 100, 100, 70), C(0xDDE5EE));
                    Draw(r, Poly(14, 40, 30, 30, 46, 46, 30, 54), C(0x78C24A), 4f);
                    Draw(r, Poly(40, 14, 54, 30, 46, 46, 30, 30), C(0x78C24A), 4f);
                    break;
                case "max_hp":
                case "heal_heart":
                    Draw(r, (x, y) => Mathf.Min(Mathf.Min(Raster.Circle(x, y, 44, 78, 28), Raster.Circle(x, y, 84, 78, 28)),
                        Raster.Polygon(x, y, new[] { new Vector2(20, 66), new Vector2(64, 14), new Vector2(108, 66), new Vector2(64, 82) })), C(0xE8453C));
                    Draw(r, Disc(40, 86, 9), C(0xFFB4A8), 0f);
                    break;
                case "move_speed":
                    Draw(r, Poly(44, 112, 76, 112, 74, 56, 108, 42, 108, 20, 40, 20), C(0x9A6334));
                    Draw(r, Box(74, 22, 36, 7, 4), C(0x4C2F18));
                    Draw(r, Line(10, 84, 32, 84, 8), C(0xF6E8C6), 3f);
                    Draw(r, Line(14, 62, 30, 62, 8), C(0xF6E8C6), 3f);
                    break;
                case "magnet":
                    Draw(r, (x, y) => Mathf.Max(Mathf.Max(Raster.Circle(x, y, 64, 60, 46), -Raster.Circle(x, y, 64, 60, 20)), y - 60f), C(0xE8453C));
                    Draw(r, Box(31, 80, 13, 20, 2), C(0xE8453C));
                    Draw(r, Box(97, 80, 13, 20, 2), C(0xE8453C));
                    Draw(r, Box(31, 104, 13, 10, 2), C(0xDDE5EE), 4f);
                    Draw(r, Box(97, 104, 13, 10, 2), C(0xDDE5EE), 4f);
                    break;
                case "might":
                    Draw(r, Line(52, 52, 100, 100, 22), C(0xDDE5EE));
                    Draw(r, Poly(112, 112, 86, 108, 108, 86), C(0xDDE5EE), 4f);
                    Draw(r, Line(30, 70, 70, 30, 15), C(0xD9922B));
                    Draw(r, Line(46, 46, 24, 24, 14), C(0x7A4A24));
                    Draw(r, Disc(20, 20, 11), C(0xFFCB52), 4f);
                    break;
                case "haste":
                    Draw(r, Poly(30, 108, 98, 108, 70, 64, 98, 20, 30, 20, 58, 64), C(0xBFEAFF));
                    Draw(r, Poly(42, 28, 86, 28, 64, 56), C(0xFFCB52), 0f);
                    Draw(r, Poly(50, 90, 78, 90, 64, 70), C(0xFFCB52), 0f);
                    Draw(r, Box(64, 112, 42, 8, 4), C(0xB07C3E));
                    Draw(r, Box(64, 16, 42, 8, 4), C(0xB07C3E));
                    break;
                case "heal":
                    Draw(r, Disc(64, 48, 36), C(0xE8453C));
                    Draw(r, Box(64, 90, 14, 18, 3), C(0xDDE5EE));
                    Draw(r, Box(64, 110, 17, 8, 3), C(0x9A6334));
                    Draw(r, Disc(50, 58, 9), C(0xFFB4A8), 0f);
                    break;
                case "gold":
                case "coin":
                    Draw(r, Disc(64, 64, 50), C(0xD9922B));
                    Draw(r, Disc(64, 64, 38), C(0xFFCB52), 0f);
                    Draw(r, Box(64, 64, 8, 24, 4), C(0xFFF1B8), 0f);
                    break;
                case "skull":
                    Draw(r, (x, y) => Mathf.Min(Raster.Circle(x, y, 64, 74, 42), Raster.RoundBox(x, y, 64, 40, 24, 22, 8)), C(0xF2EBDD), 8f);
                    Draw(r, Disc(47, 70, 12), Ink, 0f);
                    Draw(r, Disc(81, 70, 12), Ink, 0f);
                    Draw(r, Poly(64, 62, 56, 46, 72, 46), Ink, 0f);
                    Draw(r, Line(54, 18, 54, 34, 5), Ink, 0f);
                    Draw(r, Line(64, 18, 64, 34, 5), Ink, 0f);
                    Draw(r, Line(74, 18, 74, 34, 5), Ink, 0f);
                    break;
                case "crown":
                    Draw(r, Poly(16, 30, 112, 30, 118, 100, 88, 68, 64, 112, 40, 68, 10, 100), C(0xFFCB52), 8f);
                    Draw(r, Box(64, 28, 50, 9, 3), C(0xD9922B), 4f);
                    break;
                case "arrowhead":
                    Draw(r, Poly(64, 122, 106, 14, 64, 40, 22, 14), C(0xFFF4C2), 8f);
                    break;
                default:
                    Draw(r, Disc(64, 64, 54), Color.white, 8f);
                    break;
            }
        }
    }
}
