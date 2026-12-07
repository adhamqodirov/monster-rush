using UnityEngine;
using UnityEngine.UI;

namespace MonsterRush.Presentation.UI
{
    /// <summary>A few soft light spots drifting slowly upward behind the UI ("deep water" ambience).</summary>
    public sealed class BackgroundBubbles : MonoBehaviour
    {
        private const int Count = 14;

        private RectTransform _area;
        private RectTransform[] _bubbles;
        private float[] _speeds;
        private float[] _phases;

        private void Start()
        {
            _area = (RectTransform)transform;
            _bubbles = new RectTransform[Count];
            _speeds = new float[Count];
            _phases = new float[Count];
            for (int i = 0; i < Count; i++)
            {
                float size = Random.Range(40f, 220f);
                Image bubble = Ui.Image("Bubble", _area, Sprites.SoftCircle, Palette.Teal.WithAlpha(Random.Range(0.03f, 0.08f)));
                bubble.rectTransform.anchorMin = bubble.rectTransform.anchorMax = new Vector2(0f, 0f);
                bubble.rectTransform.sizeDelta = new Vector2(size, size);
                _bubbles[i] = bubble.rectTransform;
                _speeds[i] = Random.Range(8f, 30f);
                _phases[i] = Random.Range(0f, 10f);
            }

            Rect rect = _area.rect;
            for (int i = 0; i < Count; i++)
            {
                _bubbles[i].anchoredPosition = new Vector2(Random.Range(0f, rect.width), Random.Range(0f, rect.height));
            }
        }

        private void Update()
        {
            Rect rect = _area.rect;
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < Count; i++)
            {
                Vector2 p = _bubbles[i].anchoredPosition;
                p.y += _speeds[i] * dt;
                p.x += Mathf.Sin(Time.time * 0.3f + _phases[i]) * 6f * dt;
                if (p.y > rect.height + 120f)
                {
                    p = new Vector2(Random.Range(0f, rect.width), -120f);
                }

                _bubbles[i].anchoredPosition = p;
            }
        }
    }
}
