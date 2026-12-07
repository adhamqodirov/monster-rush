using MonsterRush.Presentation.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MonsterRush.Presentation.Game
{
    /// <summary>
    /// Floating virtual stick: appears wherever the thumb lands (anywhere on screen) and reports a direction in [-1, 1].
    /// WASD / arrow keys work in the Editor. Reads the Input System pointer, which covers touch and mouse.
    /// </summary>
    public sealed class FloatingJoystick
    {
        private const float MaxRadiusFraction = 0.075f; // of screen height

        private readonly RectTransform _layer;
        private readonly RectTransform _baseRect;
        private readonly RectTransform _thumbRect;
        private readonly CanvasGroup _group;
        private bool _dragging;
        private Vector2 _origin;

        public FloatingJoystick(RectTransform layer)
        {
            _layer = layer;
            RectTransform root = UI.Ui.Rect("Joystick", layer);
            _group = root.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _baseRect = UI.Ui.Rect("Base", root);
            _baseRect.sizeDelta = new Vector2(260f, 260f);
            UI.Ui.Image("Ring", _baseRect, UI.Sprites.Ring, new Color(1f, 1f, 1f, 0.5f)).rectTransform.Stretch();
            UI.Ui.Image("Fill", _baseRect, UI.Sprites.Circle, new Color(1f, 1f, 1f, 0.08f)).rectTransform.Stretch();
            _thumbRect = UI.Ui.Rect("Thumb", root);
            _thumbRect.sizeDelta = new Vector2(120f, 120f);
            UI.Ui.Image("Knob", _thumbRect, UI.Sprites.Circle, new Color(1f, 1f, 1f, 0.55f)).rectTransform.Stretch();
        }

        public Vector2 Read(bool enabled)
        {
            Vector2 keyboard = ReadKeyboard();
            if (!enabled)
            {
                Release();
                return Vector2.zero;
            }

            Pointer pointer = Pointer.current;
            bool pressed = pointer != null && pointer.press.isPressed;
            if (!pressed)
            {
                Release();
                return keyboard;
            }

            Vector2 screen = pointer.position.ReadValue();
            if (!_dragging)
            {
                // Ignore presses that start in the HUD strip at the top (pause button, bars).
                if (pointer.press.wasPressedThisFrame && screen.y < Screen.height * 0.9f)
                {
                    _dragging = true;
                    _origin = screen;
                    PlaceBase(screen);
                    _group.alpha = 1f;
                }
                else
                {
                    return keyboard;
                }
            }

            float max = Screen.height * MaxRadiusFraction;
            Vector2 delta = screen - _origin;
            if (delta.magnitude > max)
            {
                _origin = screen - delta.normalized * max; // the stick follows the thumb like a drag handle
                delta = screen - _origin;
                PlaceBase(_origin);
            }

            PlaceThumb(screen);
            Vector2 value = delta / max;
            return value.sqrMagnitude < 0.02f ? keyboard : Vector2.ClampMagnitude(value, 1f);
        }

        private void Release()
        {
            if (_dragging)
            {
                _dragging = false;
                _group.alpha = 0f;
            }
        }

        private void PlaceBase(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_layer, screen, null, out Vector2 local);
            _baseRect.anchoredPosition = local;
            _baseRect.anchorMin = _baseRect.anchorMax = new Vector2(0.5f, 0.5f);
        }

        private void PlaceThumb(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_layer, screen, null, out Vector2 local);
            _thumbRect.anchorMin = _thumbRect.anchorMax = new Vector2(0.5f, 0.5f);
            Vector2 center = _baseRect.anchoredPosition;
            Vector2 offset = Vector2.ClampMagnitude(local - center, 130f);
            _thumbRect.anchoredPosition = center + offset;
        }

        private static Vector2 ReadKeyboard()
        {
            Keyboard k = Keyboard.current;
            if (k == null)
            {
                return Vector2.zero;
            }

            float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
            float y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);
            return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
        }
    }
}
