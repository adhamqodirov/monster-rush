using System;
using MonsterRush.Application;
using MonsterRush.Presentation.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterRush.Presentation.Screens
{
    public sealed class SettingsPopup : PopupBase
    {
        private Button _english;
        private Button _russian;
        private TMP_InputField _name;

        public void Build()
        {
            GameSettings settings = App.Services.Settings.Current;

            TextMeshProUGUI title = Ui.Text("Title", Panel, "", 64f, Palette.Sand, TextAlignmentOptions.Center, bold: true).Localize("settings.title");
            title.characterSpacing = 6f;
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(800f, 90f), new Vector2(0.5f, 0.5f));

            TextMeshProUGUI nameLabel = Ui.Text("NameLabel", Panel, "", 44f, Palette.Sand, TextAlignmentOptions.Left).Localize("settings.name");
            nameLabel.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -210f), new Vector2(740f, 70f), new Vector2(0.5f, 0.5f));
            _name = Ui.InputField("Name", Panel, new Vector2(740f, 110f), 50f, null, PlayerNames.MaxLength);
            _name.GetComponent<RectTransform>().Place(new Vector2(0.5f, 1f), new Vector2(0f, -310f), new Vector2(740f, 110f), new Vector2(0.5f, 0.5f));
            _name.text = settings.PlayerName;
            _name.onEndEdit.AddListener(CommitName);

            Row("settings.sound", -450f, settings.SoundEnabled, value =>
            {
                settings.SoundEnabled = value;
                Save();
            });
            Row("settings.vibration", -580f, settings.VibrationEnabled, value =>
            {
                settings.VibrationEnabled = value;
                Save();
                if (value)
                {
                    App.Services.Haptics.Play(Infrastructure.HapticStrength.Medium);
                }
            });

            Row("settings.quality", -710f, !settings.LowQuality, value =>
            {
                settings.LowQuality = !value;
                Save();
                App.Stage.SetQuality(!value);
            });

            Row("settings.debug", -840f, settings.DebugOverlay, value =>
            {
                settings.DebugOverlay = value;
                Save();
            });

            TextMeshProUGUI languageLabel = Ui.Text("LanguageLabel", Panel, "", 44f, Palette.Sand, TextAlignmentOptions.Left).Localize("settings.language");
            languageLabel.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -990f), new Vector2(740f, 70f), new Vector2(0.5f, 0.5f));

            RectTransform languages = Ui.Rect("Languages", Panel);
            languages.Place(new Vector2(0.5f, 1f), new Vector2(0f, -1100f), new Vector2(740f, 110f), new Vector2(0.5f, 0.5f));
            _english = Ui.Button("English", languages, "ENGLISH", ButtonStyle.Ghost, new Vector2(360f, 110f), () => App.SetLanguage(Language.English), 40f);
            _english.GetComponent<RectTransform>().Place(new Vector2(0f, 0.5f), Vector2.zero, new Vector2(360f, 110f), new Vector2(0f, 0.5f));
            _russian = Ui.Button("Russian", languages, "РУССКИЙ", ButtonStyle.Ghost, new Vector2(360f, 110f), () => App.SetLanguage(Language.Russian), 40f);
            _russian.GetComponent<RectTransform>().Place(new Vector2(1f, 0.5f), Vector2.zero, new Vector2(360f, 110f), new Vector2(1f, 0.5f));
            HighlightLanguage();
            Loc.Changed += HighlightLanguage;

            Button close = Ui.Button("Close", Panel, "", ButtonStyle.Primary, new Vector2(500f, 130f), Close).Localize("common.done");
            close.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(0f, 100f), new Vector2(500f, 130f), new Vector2(0.5f, 0.5f));
        }

        // Keeps the old name when the new one is empty after cleaning.
        private void CommitName(string text)
        {
            GameSettings settings = App.Services.Settings.Current;
            string cleaned = PlayerNames.Clean(text) ?? PlayerNames.Clean(settings.PlayerName) ?? PlayerNames.Generate(UnityEngine.Random.Range(0, 9000));
            settings.PlayerName = cleaned;
            _name.text = cleaned;
            Save();
            App.Services.PushPlayerName();
        }

        private void Row(string key, float y, bool value, Action<bool> changed)
        {
            TextMeshProUGUI label = Ui.Text(key, Panel, "", 44f, Palette.Sand, TextAlignmentOptions.Left).Localize(key);
            label.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(-80f, y), new Vector2(580f, 80f), new Vector2(0.5f, 0.5f));
            ToggleSwitch toggle = ToggleSwitch.Create(Panel, value, changed);
            ((RectTransform)toggle.transform).Place(new Vector2(0.5f, 1f), new Vector2(295f, y), new Vector2(150f, 80f), new Vector2(0.5f, 0.5f));
        }

        private void HighlightLanguage()
        {
            if (_english == null)
            {
                return;
            }

            Paint(_english, Loc.Current == Language.English);
            Paint(_russian, Loc.Current == Language.Russian);
        }

        protected override void OnClosing()
        {
            Loc.Changed -= HighlightLanguage;
            if (_name != null)
            {
                CommitName(_name.text);
            }
        }

        private static void Paint(Button button, bool selected)
        {
            ((Image)button.targetGraphic).sprite = selected ? Fantasy.GoldButton : Fantasy.DarkButton;
            button.GetComponentInChildren<TextMeshProUGUI>().color = selected ? Palette.TextDark : Palette.Sand;
        }

        private void Save()
        {
            App.Services.Settings.Save();
        }
    }
}
