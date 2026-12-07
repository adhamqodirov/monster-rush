using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MonsterRush.Presentation.UI
{
    /// <summary>iOS-style on/off switch with an animated knob.</summary>
    public sealed class ToggleSwitch : MonoBehaviour, IPointerClickHandler
    {
        private const float Width = 150f;
        private const float Height = 80f;

        private Image _track;
        private RectTransform _knob;
        private Action<bool> _changed;
        private Tween _knobTween;
        private Tween _colorTween;

        public bool IsOn { get; private set; }

        public static ToggleSwitch Create(Transform parent, bool isOn, Action<bool> changed)
        {
            RectTransform rect = Ui.Rect("Switch", parent);
            rect.sizeDelta = new Vector2(Width, Height);
            var toggle = rect.gameObject.AddComponent<ToggleSwitch>();
            toggle._track = Ui.Image("Track", rect, Sprites.Circle, Palette.TextDim, raycast: true).MakePill(Height);
            toggle._track.rectTransform.Stretch();
            Image knob = Ui.Image("Knob", rect, Sprites.Circle, Palette.White);
            toggle._knob = knob.rectTransform;
            toggle._knob.Place(new Vector2(0f, 0.5f), Vector2.zero, new Vector2(Height - 12f, Height - 12f), new Vector2(0.5f, 0.5f));
            toggle._changed = changed;
            toggle.Set(isOn, animate: false);
            return toggle;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            Ui.ClickFeedback?.Invoke();
            Set(!IsOn, animate: true);
            _changed?.Invoke(IsOn);
        }

        private void Set(bool isOn, bool animate)
        {
            IsOn = isOn;
            float x = isOn ? Width - Height / 2f : Height / 2f;
            Color color = isOn ? Palette.Teal : Palette.TextDim.WithAlpha(0.5f);
            if (animate)
            {
                _knobTween?.Kill();
                _colorTween?.Kill();
                _knobTween = _knob.TweenAnchoredPosition(new Vector2(x, 0f), 0.2f, Ease.OutBack);
                _colorTween = _track.TweenColor(color, 0.2f);
            }
            else
            {
                _knob.anchoredPosition = new Vector2(x, 0f);
                _track.color = color;
            }
        }
    }
}
