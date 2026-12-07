using System;
using MonsterRush.Presentation.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterRush.Presentation.Screens
{
    public sealed class PausePopup : PopupBase
    {
        private Action _resume;
        private Action _surrender;

        public void Build(Action resume, Action surrender, string buildText = null, string message = null)
        {
            _resume = resume;
            _surrender = surrender;

            TextMeshProUGUI title = Ui.Text("Title", Panel, "", 70f, Palette.Sand, TextAlignmentOptions.Center, bold: true).Localize("pause.title");
            title.characterSpacing = 8f;
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(700f, 100f), new Vector2(0.5f, 0.5f));

            if (!string.IsNullOrEmpty(message))
            {
                TextMeshProUGUI note = Ui.Text("Note", Panel, message, 30f, Palette.TextDim, TextAlignmentOptions.Center);
                note.textWrappingMode = TextWrappingModes.Normal;
                note.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -195f), new Vector2(680f, 80f), new Vector2(0.5f, 0.5f));
            }

            if (!string.IsNullOrEmpty(buildText))
            {
                TextMeshProUGUI header = Ui.Text("BuildHeader", Panel, "", 32f, Palette.Teal, TextAlignmentOptions.Center, bold: true).Localize("pause.build");
                header.characterSpacing = 6f;
                header.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 330f), new Vector2(700f, 50f), new Vector2(0.5f, 0.5f));
                TextMeshProUGUI list = Ui.Text("Build", Panel, buildText, 38f, Palette.Sand, TextAlignmentOptions.Top);
                list.textWrappingMode = TextWrappingModes.Normal;
                list.lineSpacing = 12f;
                list.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(760f, 380f), new Vector2(0.5f, 0.5f));
            }

            Button resumeButton = Ui.Button("Resume", Panel, "", ButtonStyle.Primary, new Vector2(600f, 140f), Close).Localize("pause.resume");
            resumeButton.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -250f), new Vector2(600f, 140f), new Vector2(0.5f, 0.5f));

            Button surrenderButton = Ui.Button("Surrender", Panel, "", ButtonStyle.Danger, new Vector2(600f, 120f), () =>
            {
                _resume = null;
                Close();
                _surrender?.Invoke();
            }).Localize("pause.quit");
            surrenderButton.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -420f), new Vector2(600f, 120f), new Vector2(0.5f, 0.5f));
        }

        protected override void OnClosing() => _resume?.Invoke();
    }
}
