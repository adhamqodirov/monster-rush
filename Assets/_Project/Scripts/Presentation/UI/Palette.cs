using UnityEngine;

namespace MonsterRush.Presentation.UI
{
    /// <summary>The fantasy palette: dark walnut panels, bronze and gold frames, parchment text, leaf-green accents.</summary>
    public static class Palette
    {
        public static readonly Color BackgroundTop = Hex(0x2C3A22);
        public static readonly Color BackgroundBottom = Hex(0x120F0B);
        public static readonly Color Panel = Hex(0x1F1813);
        public static readonly Color PanelLight = Hex(0x372A1F);
        public static readonly Color Water = Hex(0x1F2A18);
        public static readonly Color GridLine = Hex(0x9BDD62, 0.35f);
        public static readonly Color Frame = Hex(0x0E0A07);
        public static readonly Color Bronze = Hex(0xB07C3E);
        public static readonly Color Teal = Hex(0x9BDD62);
        public static readonly Color Sand = Hex(0xF6E8C6);
        public static readonly Color White = Color.white;
        public static readonly Color TextDim = Hex(0xC2AF8E);
        public static readonly Color TextDark = Hex(0x2B1A08);
        public static readonly Color Hit = Hex(0xE8453C);
        public static readonly Color HitDark = Hex(0x5C1D17);
        public static readonly Color SunkCell = Hex(0x3B1812);
        public static readonly Color Miss = Hex(0xB9DCC9);
        public static readonly Color Gold = Hex(0xFFCB52);
        public static readonly Color Fire = Hex(0xFF8C42);
        public static readonly Color Mana = Hex(0x4FA8FF);
        public static readonly Color ValidPreview = Hex(0x9BDD62, 0.45f);
        public static readonly Color InvalidPreview = Hex(0xE8453C, 0.55f);
        public static readonly Color Dimmer = new Color(0.05f, 0.035f, 0.02f, 0.78f);

        public static Color Hex(int rgb, float alpha = 1f) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);

        public static Color WithAlpha(this Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
    }
}
