using System;
using MonsterRush.Application;
using UnityEngine;

namespace MonsterRush.Presentation.UI
{
    /// <summary>A full-screen page. Built from code in the subclass's Init, then shown with a fade/slide.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class ScreenBase : MonoBehaviour
    {
        protected App App { get; private set; }
        protected RectTransform Root { get; private set; }
        protected CanvasGroup Group { get; private set; }

        internal void Attach(App app)
        {
            App = app;
            Root = (RectTransform)transform;
            Group = GetComponent<CanvasGroup>();
            Group.alpha = 0f;
            Loc.Changed += HandleLanguageChanged;
        }

        private void HandleLanguageChanged() => OnLanguageChanged();

        protected virtual void OnDestroy() => Loc.Changed -= HandleLanguageChanged;

        /// <summary>Re-apply any text this screen sets from code (static labels use LocalizedText instead).</summary>
        protected virtual void OnLanguageChanged()
        {
        }

        /// <summary>Android back button / Escape. Default: nothing.</summary>
        public virtual void OnBack()
        {
        }

        internal void Show()
        {
            Root.anchoredPosition = new Vector2(0f, -50f);
            Root.TweenAnchoredPosition(Vector2.zero, 0.35f, Ease.OutCubic);
            Group.TweenAlpha(1f, 0.3f);
            Group.interactable = true;
            Group.blocksRaycasts = true;
        }

        internal void Hide(Action done)
        {
            Group.interactable = false;
            Group.blocksRaycasts = false;
            Root.TweenAnchoredPosition(new Vector2(0f, 40f), 0.2f, Ease.InQuad);
            Group.TweenAlpha(0f, 0.2f, Ease.InQuad, done);
        }
    }
}
