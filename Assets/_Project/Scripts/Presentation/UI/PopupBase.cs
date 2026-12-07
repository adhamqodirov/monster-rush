using UnityEngine;
using UnityEngine.UI;

namespace MonsterRush.Presentation.UI
{
    /// <summary>Modal panel over a dimmed background. Tapping the dimmer closes it unless <see cref="Modal"/> is set.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class PopupBase : MonoBehaviour
    {
        private bool _closing;

        protected App App { get; private set; }
        protected RectTransform Panel { get; private set; }

        /// <summary>When true, tapping outside or pressing back does not close the popup.</summary>
        protected virtual bool Modal => false;

        internal void Attach(App app, Vector2 panelSize)
        {
            App = app;
            var root = (RectTransform)transform;
            root.Stretch();

            Image dimmer = Ui.Image("Dimmer", root, Sprites.White, Palette.Dimmer, raycast: true);
            dimmer.rectTransform.Stretch();
            Button dimmerButton = dimmer.gameObject.AddComponent<Button>();
            dimmerButton.transition = Selectable.Transition.None;
            dimmerButton.onClick.AddListener(() =>
            {
                if (!Modal)
                {
                    Close();
                }
            });

            Image shadow = Ui.Panel("Shadow", root, new Color(0f, 0f, 0f, 0.35f), 48f);
            shadow.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), panelSize);

            Image panel = Ui.Panel("Panel", root, Palette.Panel, 48f, raycast: true);
            Panel = panel.rectTransform;
            Panel.Place(new Vector2(0.5f, 0.5f), Vector2.zero, panelSize);

            Image border = Ui.Panel("Border", Panel, Palette.Teal.WithAlpha(0.35f), 48f);
            border.rectTransform.Stretch();
            Image inner = Ui.Panel("Inner", Panel, Palette.Panel, 44f);
            inner.rectTransform.Stretch(4f, 4f, 4f, 4f);

            var group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.TweenAlpha(1f, 0.2f);
            Panel.localScale = Vector3.one * 0.86f;
            Panel.TweenScale(1f, 0.3f, Ease.OutBack);
            shadow.rectTransform.localScale = Vector3.one * 0.86f;
            shadow.rectTransform.TweenScale(1f, 0.3f, Ease.OutBack);
        }

        public virtual void OnBack()
        {
            if (!Modal)
            {
                Close();
            }
        }

        public void Close()
        {
            if (_closing)
            {
                return;
            }

            _closing = true;
            OnClosing();
            var group = GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            Panel.TweenScale(0.9f, 0.15f, Ease.InQuad);
            group.TweenAlpha(0f, 0.15f, Ease.InQuad, () =>
            {
                App.OnPopupClosed(this);
                Destroy(gameObject);
            });
        }

        protected virtual void OnClosing()
        {
        }
    }
}
