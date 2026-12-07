using System;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterRush.Presentation.UI
{
    /// <summary>Convenience tweens for UI objects. All are owned by the target, so they stop when it is destroyed.</summary>
    public static class TweenExtensions
    {
        public static Tween TweenAnchoredPosition(this RectTransform rect, Vector2 to, float duration, Func<float, float> ease = null, Action done = null, float delay = 0f)
        {
            Vector2 from = rect.anchoredPosition;
            bool started = false;
            return TweenRunner.Run(duration, t =>
            {
                if (!started)
                {
                    from = rect.anchoredPosition;
                    started = true;
                }

                rect.anchoredPosition = Vector2.LerpUnclamped(from, to, t);
            }, ease ?? Ease.OutCubic, done, rect, delay);
        }

        public static Tween TweenScale(this Transform transform, float to, float duration, Func<float, float> ease = null, Action done = null, float delay = 0f)
        {
            Vector3 from = transform.localScale;
            bool started = false;
            return TweenRunner.Run(duration, t =>
            {
                if (!started)
                {
                    from = transform.localScale;
                    started = true;
                }

                transform.localScale = Vector3.LerpUnclamped(from, Vector3.one * to, t);
            }, ease ?? Ease.OutCubic, done, transform, delay);
        }

        public static Tween TweenAlpha(this CanvasGroup group, float to, float duration, Func<float, float> ease = null, Action done = null, float delay = 0f)
        {
            float from = group.alpha;
            bool started = false;
            return TweenRunner.Run(duration, t =>
            {
                if (!started)
                {
                    from = group.alpha;
                    started = true;
                }

                group.alpha = Mathf.LerpUnclamped(from, to, t);
            }, ease ?? Ease.OutQuad, done, group, delay);
        }

        public static Tween TweenColor(this Graphic graphic, Color to, float duration, Func<float, float> ease = null, Action done = null, float delay = 0f)
        {
            Color from = graphic.color;
            bool started = false;
            return TweenRunner.Run(duration, t =>
            {
                if (!started)
                {
                    from = graphic.color;
                    started = true;
                }

                graphic.color = Color.LerpUnclamped(from, to, t);
            }, ease ?? Ease.OutQuad, done, graphic, delay);
        }

        /// <summary>Quick scale bump: grows to <paramref name="amount"/> then settles back to 1.</summary>
        public static Tween Punch(this Transform transform, float amount = 1.15f, float duration = 0.25f)
        {
            return TweenRunner.Run(duration, t =>
            {
                float s = 1f + (amount - 1f) * Mathf.Sin(t * Mathf.PI) * (1f - t * 0.3f);
                transform.localScale = Vector3.one * s;
            }, Ease.Linear, () => transform.localScale = Vector3.one, transform);
        }

        /// <summary>Horizontal wiggle used for "not allowed" feedback.</summary>
        public static Tween Wiggle(this RectTransform rect, float amplitude = 16f, float duration = 0.3f)
        {
            Vector2 origin = rect.anchoredPosition;
            return TweenRunner.Run(duration, t =>
            {
                float offset = Mathf.Sin(t * Mathf.PI * 6f) * amplitude * (1f - t);
                rect.anchoredPosition = origin + new Vector2(offset, 0f);
            }, Ease.Linear, () => rect.anchoredPosition = origin, rect);
        }
    }
}
