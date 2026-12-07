using System;
using System.Collections.Generic;
using MonsterRush.Application;
using MonsterRush.Core;
using MonsterRush.Infrastructure;
using MonsterRush.Presentation.Screens;
using MonsterRush.Presentation.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MonsterRush.Presentation
{
    /// <summary>
    /// Owns the canvas, screen navigation, popups and the current match session.
    /// Screens are rebuilt from code each time they are shown.
    /// </summary>
    public sealed class App : MonoBehaviour
    {
        private readonly List<PopupBase> _popups = new List<PopupBase>();
        private ScreenBase _current;
        private Image _background;

        public AppServices Services { get; private set; }
        public RectTransform ScreenLayer { get; private set; }
        public RectTransform FxLayer { get; private set; }
        public RectTransform PopupLayer { get; private set; }
        public RectTransform ToastLayer { get; private set; }

        public void Init(AppServices services)
        {
            Services = services;
            BuildCanvas();
            Ui.ClickFeedback = () =>
            {
                Services.Audio.Play(SoundId.Tap, 0.8f);
                Services.Haptics.Play(HapticStrength.Light);
            };
            ShowMenu();
            Services.PushPlayerName();
        }

        private void BuildCanvas()
        {
            var canvasObject = new GameObject("Canvas", typeof(RectTransform));
            canvasObject.layer = 5;
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referencePixelsPerUnit = 100f;
            canvasObject.AddComponent<GraphicRaycaster>();
            var root = (RectTransform)canvasObject.transform;

            Image background = Ui.Image("Background", root, Sprites.Background, Color.white);
            background.rectTransform.Stretch();
            background.gameObject.AddComponent<BackgroundBubbles>();
            _background = background;

            RectTransform safe = Ui.Rect("SafeArea", root);
            safe.Stretch();
            safe.gameObject.AddComponent<SafeAreaFitter>();

            ScreenLayer = Ui.Rect("Screens", safe).Stretch();
            FxLayer = Ui.Rect("Fx", safe).Stretch();
            PopupLayer = Ui.Rect("Popups", safe).Stretch();
            ToastLayer = Ui.Rect("Toasts", safe).Stretch();
        }

        // ---------- navigation ----------

        public T ShowScreen<T>(Action<T> build) where T : ScreenBase
        {
            CloseAllPopups();
            if (_current != null)
            {
                ScreenBase old = _current;
                old.Hide(() => Destroy(old.gameObject));
            }

            RectTransform rect = Ui.Rect(typeof(T).Name, ScreenLayer).Stretch();
            rect.gameObject.AddComponent<CanvasGroup>();
            T screen = rect.gameObject.AddComponent<T>();
            screen.Attach(this);
            build(screen);
            screen.Show();
            _current = screen;
            return screen;
        }

        public void ShowMenu()
        {
            SetBackgroundVisible(true);
            ShowScreen<MenuScreen>(s => s.Build());
        }

        /// <summary>The menu backdrop covers the camera; hide it during a run so the world shows through.</summary>
        public void SetBackgroundVisible(bool visible) => _background.gameObject.SetActive(visible);

        public void StartRun()
        {
            SetBackgroundVisible(false);
            new GameObject("Run").AddComponent<Game.RunController>().Begin(this);
        }

        public void ShowResult(RunSummary summary, long score, long best, bool newBest)
        {
            SetBackgroundVisible(true);
            ShowScreen<ResultScreen>(s => s.Build(summary, score, best, newBest));
        }

        // ---------- language ----------

        public void SetLanguage(Language language)
        {
            GameSettings settings = Services.Settings.Current;
            settings.Language = language;
            settings.LanguageChosen = true;
            Services.Settings.Save();
            Loc.Set(language);
        }

        public void ToggleLanguage() => SetLanguage(Loc.Current == Language.Russian ? Language.English : Language.Russian);

        // ---------- popups & toasts ----------

        public T OpenPopup<T>(Vector2 size, Action<T> build) where T : PopupBase
        {
            RectTransform rect = Ui.Rect(typeof(T).Name, PopupLayer);
            rect.gameObject.AddComponent<CanvasGroup>();
            T popup = rect.gameObject.AddComponent<T>();
            popup.Attach(this, size);
            build(popup);
            _popups.Add(popup);
            return popup;
        }

        internal void OnPopupClosed(PopupBase popup) => _popups.Remove(popup);

        public bool HasPopup => _popups.Count > 0;

        private void CloseAllPopups()
        {
            foreach (PopupBase popup in _popups.ToArray())
            {
                popup.Close();
            }
        }

        public void ShowToast(string message, Color? accent = null) => Toast.Show(ToastLayer, message, accent);

        // ---------- feedback ----------

        public void Feedback(SoundId sound, HapticStrength? haptic = null, float volume = 1f, float pitch = 1f)
        {
            Services.Audio.Play(sound, volume, pitch);
            if (haptic.HasValue)
            {
                Services.Haptics.Play(haptic.Value);
            }
        }

        // ---------- lifecycle ----------

        private void Update()
        {
            // Android's back button arrives as Escape.
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
            {
                return;
            }

            if (_popups.Count > 0)
            {
                _popups[_popups.Count - 1].OnBack();
            }
            else
            {
                _current?.OnBack();
            }
        }

    }
}
