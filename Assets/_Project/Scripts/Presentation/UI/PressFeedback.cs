using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MonsterRush.Presentation.UI
{
    /// <summary>Squashes a button slightly while pressed and springs it back on release.</summary>
    public sealed class PressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private Selectable _selectable;
        private Tween _tween;

        private void Awake() => _selectable = GetComponent<Selectable>();

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_selectable != null && !_selectable.IsInteractable())
            {
                return;
            }

            _tween?.Kill();
            _tween = transform.TweenScale(0.93f, 0.08f, Ease.OutQuad);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _tween?.Kill();
            _tween = transform.TweenScale(1f, 0.25f, Ease.OutBack);
        }

        private void OnDisable()
        {
            _tween?.Kill();
            transform.localScale = Vector3.one;
        }
    }
}
