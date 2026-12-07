using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterRush.Presentation.UI
{
    /// <summary>Short message pill that slides in, waits, and fades out.</summary>
    public static class Toast
    {
        public static void Show(RectTransform layer, string message, Color? accent = null, float seconds = 1.8f)
        {
            RectTransform rect = Ui.Rect("Toast", layer);
            var group = rect.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.alpha = 0f;

            TextMeshProUGUI probe = Ui.Text("Label", rect, message, 40f, Palette.Sand, TextAlignmentOptions.Center, bold: true);
            float width = Mathf.Clamp(probe.GetPreferredValues(message).x + 100f, 360f, 980f);
            rect.Place(new Vector2(0.5f, 0f), new Vector2(0f, 260f), new Vector2(width, 100f), new Vector2(0.5f, 0.5f));

            Image body = Ui.Image("Body", rect, Sprites.Circle, Palette.Panel.WithAlpha(0.96f)).MakePill(100f);
            body.rectTransform.Stretch();
            body.transform.SetAsFirstSibling();
            Image edge = Ui.Image("Edge", body.rectTransform, Sprites.Circle, (accent ?? Palette.Teal).WithAlpha(0.8f)).MakePill(100f);
            edge.rectTransform.Stretch();
            Image fill = Ui.Image("Fill", body.rectTransform, Sprites.Circle, Palette.Panel).MakePill(92f);
            fill.rectTransform.Stretch(4f, 4f, 4f, 4f);
            probe.rectTransform.Stretch(30f, 0f, 30f, 0f);
            probe.transform.SetAsLastSibling();

            rect.anchoredPosition = new Vector2(0f, 200f);
            rect.TweenAnchoredPosition(new Vector2(0f, 260f), 0.3f, Ease.OutBack);
            group.TweenAlpha(1f, 0.2f);
            group.TweenAlpha(0f, 0.3f, Ease.InQuad, () => Object.Destroy(rect.gameObject), seconds);
        }
    }
}
