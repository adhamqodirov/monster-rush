using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MonsterRush.Presentation.UI
{
    /// <summary>Factory helpers that build uGUI elements from code (no prefabs needed).</summary>
    public static class Ui
    {
        /// <summary>Played on every button click (sound + haptic). Set once by the app.</summary>
        public static Action ClickFeedback;

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        /// <summary>Stretches to fill the parent with the given insets.</summary>
        public static RectTransform Stretch(this RectTransform rect, float left = 0f, float top = 0f, float right = 0f, float bottom = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
            return rect;
        }

        /// <summary>Anchors at one point of the parent (e.g. (0.5, 1) = top centre) with a fixed size.</summary>
        public static RectTransform Place(this RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size, Vector2? pivot = null)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot ?? anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        public static Image Image(string name, Transform parent, Sprite sprite, Color color, bool raycast = false)
        {
            RectTransform rect = Rect(name, parent);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = raycast;
            // Circles stay Simple (round at any size); MakePill opts into slicing explicitly.
            if (sprite != null && sprite.border != Vector4.zero && sprite != Sprites.Circle)
            {
                image.type = UnityEngine.UI.Image.Type.Sliced;
            }

            return image;
        }

        /// <summary>Rounded panel; <paramref name="radius"/> is the corner radius in canvas units.</summary>
        public static Image Panel(string name, Transform parent, Color color, float radius = 32f, bool raycast = false)
        {
            Image image = Image(name, parent, Sprites.Rounded, color, raycast);
            image.pixelsPerUnitMultiplier = 24f / Mathf.Max(1f, radius);
            return image;
        }

        /// <summary>Turns a circle-sprite image into a pill whose ends are fully round for the given height.</summary>
        public static Image MakePill(this Image image, float height)
        {
            image.sprite = Sprites.Circle;
            image.type = UnityEngine.UI.Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 128f / Mathf.Max(1f, height);
            return image;
        }

        public static TextMeshProUGUI Text(string name, Transform parent, string text, float size, Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center, bool bold = false)
        {
            RectTransform rect = Rect(name, parent);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (Fonts.Main != null)
            {
                label.font = Fonts.Main;
            }

            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            return label;
        }

        public static Button Button(string name, Transform parent, string label, ButtonStyle style, Vector2 size, UnityAction onClick, float fontSize = 46f)
        {
            Sprite face;
            Color text;
            switch (style)
            {
                case ButtonStyle.Primary:
                    face = Fantasy.GoldButton;
                    text = Palette.TextDark;
                    break;
                case ButtonStyle.Danger:
                    face = Fantasy.RedButton;
                    text = Palette.White;
                    break;
                case ButtonStyle.Ghost:
                    face = Fantasy.DarkButton;
                    text = Palette.Sand;
                    break;
                default:
                    face = Fantasy.WoodButton;
                    text = Palette.Sand;
                    break;
            }

            RectTransform rect = Rect(name, parent);
            rect.sizeDelta = size;

            // Soft drop shadow under the button.
            Image shadow = Panel("Shadow", rect, new Color(0f, 0f, 0f, 0.35f), 28f);
            shadow.rectTransform.Stretch(2f, 10f, 2f, -8f);

            Image body = Image("Body", rect, face, Color.white, raycast: true);
            body.pixelsPerUnitMultiplier = Mathf.Max(1f, 84f / Mathf.Max(1f, size.y));
            body.rectTransform.Stretch();

            TextMeshProUGUI caption = Text("Label", body.rectTransform, label, fontSize, text, TextAlignmentOptions.Center, bold: true);
            caption.rectTransform.Stretch(12f, 0f, 12f, 0f);
            caption.characterSpacing = 2f;
            caption.enableAutoSizing = true;
            caption.fontSizeMax = fontSize;
            caption.fontSizeMin = fontSize * 0.5f;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = body;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.6f, 0.6f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            rect.gameObject.AddComponent<PressFeedback>();
            button.onClick.AddListener(() => ClickFeedback?.Invoke());
            if (onClick != null)
            {
                button.onClick.AddListener(onClick);
            }

            return button;
        }

        /// <summary>A single-line text field (rounded box, centred text, optional localised placeholder).</summary>
        public static TMP_InputField InputField(string name, Transform parent, Vector2 size, float fontSize, string placeholderKey, int characterLimit, float spacing = 0f)
        {
            Image field = Panel(name, parent, Palette.PanelLight, size.y * 0.3f, raycast: true);
            field.rectTransform.sizeDelta = size;
            RectTransform area = Rect("TextArea", field.rectTransform).Stretch(30f, 10f, 30f, 10f);
            area.gameObject.AddComponent<RectMask2D>();

            TextMeshProUGUI text = Text("Text", area, string.Empty, fontSize, Palette.Sand, TextAlignmentOptions.Center, bold: true);
            text.characterSpacing = spacing;
            text.rectTransform.Stretch();
            TextMeshProUGUI placeholder = Text("Placeholder", area, string.Empty, fontSize * 0.65f, Palette.TextDim.WithAlpha(0.55f), TextAlignmentOptions.Center, bold: true);
            placeholder.characterSpacing = spacing;
            placeholder.rectTransform.Stretch();
            if (placeholderKey != null)
            {
                placeholder.Localize(placeholderKey);
            }

            TMP_InputField input = field.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = area;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.characterLimit = characterLimit;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.richText = false;
            input.caretColor = Palette.Teal;
            input.selectionColor = Palette.Teal.WithAlpha(0.35f);
            return input;
        }

        public static void SetLabel(this Button button, string text)
        {
            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null)
            {
                label.text = text;
            }
        }

        /// <summary>Square icon button with a custom drawn icon (built by <paramref name="drawIcon"/>).</summary>
        public static Button IconButton(string name, Transform parent, float size, Action<RectTransform> drawIcon, UnityAction onClick)
        {
            RectTransform rect = Rect(name, parent);
            rect.sizeDelta = new Vector2(size, size);
            Image body = Image("Body", rect, Fantasy.DarkButton, Color.white, raycast: true);
            body.pixelsPerUnitMultiplier = Mathf.Max(1f, 100f / size);
            body.rectTransform.Stretch();
            RectTransform icon = Rect("Icon", body.rectTransform);
            icon.Stretch(size * 0.28f, size * 0.28f, size * 0.28f, size * 0.28f);
            drawIcon(icon);

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = body;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            rect.gameObject.AddComponent<PressFeedback>();
            button.onClick.AddListener(() => ClickFeedback?.Invoke());
            button.onClick.AddListener(onClick);
            return button;
        }

        public static void DrawPauseIcon(RectTransform icon)
        {
            for (int i = 0; i < 2; i++)
            {
                Image bar = Image(i == 0 ? "Left" : "Right", icon, Sprites.Rounded, Palette.Sand);
                bar.pixelsPerUnitMultiplier = 6f;
                bar.rectTransform.anchorMin = new Vector2(i == 0 ? 0.12f : 0.6f, 0f);
                bar.rectTransform.anchorMax = new Vector2(i == 0 ? 0.4f : 0.88f, 1f);
                bar.rectTransform.offsetMin = Vector2.zero;
                bar.rectTransform.offsetMax = Vector2.zero;
            }
        }

        public static void DrawBackIcon(RectTransform icon)
        {
            for (int i = 0; i < 2; i++)
            {
                Image bar = Image("Stroke", icon, Sprites.Rounded, Palette.Sand);
                bar.pixelsPerUnitMultiplier = 6f;
                RectTransform r = bar.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0.42f, 0.5f);
                r.sizeDelta = new Vector2(48f, 11f);
                r.pivot = new Vector2(0.05f, 0.5f);
                r.anchoredPosition = Vector2.zero;
                r.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? 40f : -40f);
            }
        }
    }
}
