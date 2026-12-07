using System.Collections.Generic;
using UnityEngine;

namespace MonsterRush.Presentation.UI
{
    /// <summary>Generated 9-slice fantasy frames (dark panels with bronze-gold rims) and buttons, painted once at runtime.</summary>
    public static class Fantasy
    {
        private const int Size = 96;
        private const int Border = 34;

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        private static readonly Color Outline = Palette.Hex(0x120C07);
        private static readonly Color RimDark = Palette.Hex(0x6E4520);
        private static readonly Color RimLight = Palette.Hex(0xF3CE7E);

        /// <summary>Large framed window / card.</summary>
        public static Sprite Panel => Get("panel", () => Frame(Palette.Hex(0x2A2019, 0.97f), Palette.Hex(0x1A130E, 0.97f), 8f, RimDark, RimLight, studs: true));

        /// <summary>The same frame lit up in gold (the selected card).</summary>
        public static Sprite PanelSelected => Get("selected", () => Frame(Palette.Hex(0x4A381F), Palette.Hex(0x2E2113), 11f, Palette.Hex(0xD89A2E), Palette.Hex(0xFFF1B8), studs: true));

        /// <summary>Thin framed box for rows, slots and bars.</summary>
        public static Sprite Slot => Get("slot", () => Frame(Palette.Hex(0x16100B, 0.95f), Palette.Hex(0x261C13, 0.95f), 5f, RimDark, Palette.Hex(0xB98A48), studs: false));

        public static Sprite GoldButton => Get("gold", () => Frame(Palette.Hex(0xFFDB78), Palette.Hex(0xD9922B), 7f, Palette.Hex(0x8A5616), Palette.Hex(0xFFF4C4), studs: true));
        public static Sprite WoodButton => Get("wood", () => Frame(Palette.Hex(0x7A5530), Palette.Hex(0x47301A), 7f, RimDark, RimLight, studs: true));
        public static Sprite DarkButton => Get("dark", () => Frame(Palette.Hex(0x3A2C20), Palette.Hex(0x221912), 6f, RimDark, Palette.Hex(0xC59652), studs: false));
        public static Sprite RedButton => Get("red", () => Frame(Palette.Hex(0xC9463A), Palette.Hex(0x7E231C), 7f, RimDark, RimLight, studs: true));

        /// <summary>Round bronze ring with a transparent middle (minimap, portrait).</summary>
        public static Sprite RoundFrame => Get("round", () =>
        {
            var r = new Raster(256, 256);
            r.Shape((x, y) => Mathf.Max(Raster.Circle(x, y, 128, 128, 127), -Raster.Circle(x, y, 128, 128, 106)), Outline);
            r.Shape((x, y) => Mathf.Max(Raster.Circle(x, y, 128, 128, 123), -Raster.Circle(x, y, 128, 128, 111)),
                (x, y) => Color.Lerp(RimDark, RimLight, Mathf.Clamp01((y - x * 0.4f) / 200f + 0.15f)));
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                float cx = 128 + Mathf.Cos(a) * 117, cy = 128 + Mathf.Sin(a) * 117;
                r.Shape((x, y) => Raster.Circle(x, y, cx, cy, 10), Outline);
                r.Shape((x, y) => Raster.Circle(x, y, cx, cy, 7), RimLight);
            }

            return ToSprite(r, "round", 0);
        });

        private static Sprite Get(string key, System.Func<Sprite> make)
        {
            if (!Cache.TryGetValue(key, out Sprite sprite) || sprite == null)
            {
                Cache[key] = sprite = make();
            }

            return sprite;
        }

        private static Sprite Frame(Color top, Color bottom, float rim, Color rimDark, Color rimLight, bool studs)
        {
            var r = new Raster(Size, Size);
            const float half = Size * 0.5f;
            r.Shape((x, y) => Raster.RoundBox(x, y, half, half, half - 0.5f, half - 0.5f, 20f), Outline);
            r.Shape((x, y) => Raster.RoundBox(x, y, half, half, half - 3f, half - 3f, 18f),
                (x, y) => Color.Lerp(rimDark, rimLight, Mathf.Clamp01(y / Size * 1.1f - 0.05f)));
            float inner = half - 3f - rim;
            r.Shape((x, y) => Raster.RoundBox(x, y, half, half, inner + 2f, inner + 2f, 13f), Outline);
            r.Shape((x, y) => Raster.RoundBox(x, y, half, half, inner, inner, 12f), (x, y) => Color.Lerp(bottom, top, y / Size));

            if (studs)
            {
                float at = 3f + rim * 0.5f + 3f;
                for (int i = 0; i < 4; i++)
                {
                    float cx = (i & 1) == 0 ? at : Size - at, cy = i < 2 ? at : Size - at;
                    r.Shape((x, y) => Raster.Circle(x, y, cx, cy, rim * 0.72f + 1.5f), Outline);
                    r.Shape((x, y) => Raster.Circle(x, y, cx, cy, rim * 0.72f), rimLight);
                    r.Shape((x, y) => Raster.Circle(x, y, cx + 1f, cy - 1f, rim * 0.3f), rimDark);
                }
            }

            return ToSprite(r, "frame", Border);
        }

        private static Sprite ToSprite(Raster raster, string name, int border)
        {
            Texture2D texture = raster.ToTexture(name);
            texture.Apply(false, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            sprite.name = name;
            return sprite;
        }
    }
}
