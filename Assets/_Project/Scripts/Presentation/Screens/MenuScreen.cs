using MonsterRush.Application;
using MonsterRush.Presentation.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterRush.Presentation.Screens
{
    /// <summary>Title and buttons over the live 3D diorama (the chosen hero in the forest).</summary>
    public sealed class MenuScreen : ScreenBase
    {
        public void Build()
        {
            RectTransform logo = Ui.Rect("Logo", Root);
            logo.Place(new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(1000f, 300f), new Vector2(0.5f, 1f));

            TextMeshProUGUI title = Ui.Text("Title", logo, "", 132f, Palette.Gold, TextAlignmentOptions.Center, bold: true).Localize("menu.title");
            title.characterSpacing = 3f;
            title.enableAutoSizing = true;
            title.fontSizeMax = 132f;
            title.fontSizeMin = 60f;
            title.outlineWidth = 0.22f;
            title.outlineColor = new Color32(60, 28, 6, 255);
            title.enableVertexGradient = true;
            title.colorGradient = new VertexGradient(Color.white, Color.white, new Color(1f, 0.72f, 0.4f), new Color(1f, 0.72f, 0.4f));
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(980f, 170f), new Vector2(0.5f, 0.5f));

            TextMeshProUGUI subtitle = Ui.Text("Subtitle", logo, "", 40f, Palette.Sand, TextAlignmentOptions.Center, bold: true).Localize("menu.subtitle");
            subtitle.characterSpacing = 12f;
            subtitle.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -200f), new Vector2(980f, 60f), new Vector2(0.5f, 0.5f));

            RectTransform buttons = Ui.Rect("Buttons", Root);
            buttons.Place(new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(780f, 520f), new Vector2(0.5f, 0f));

            Add(buttons, "Play", ButtonStyle.Primary, new Vector2(0f, 400f), new Vector2(760f, 170f), () => App.ShowHeroSelect(), 66f).Localize("menu.play");
            Add(buttons, "Upgrades", ButtonStyle.Secondary, new Vector2(-195f, 235f), new Vector2(370f, 125f), () => App.ShowShop(), 38f).Localize("menu.upgrades");
            Add(buttons, "Leaderboard", ButtonStyle.Secondary, new Vector2(195f, 235f), new Vector2(370f, 125f), () => App.ShowLeaderboard(), 38f).Localize("menu.leaderboard");
            Add(buttons, "Settings", ButtonStyle.Ghost, new Vector2(0f, 90f), new Vector2(760f, 115f),
                () => App.OpenPopup<SettingsPopup>(new Vector2(900f, 1460f), p => p.Build()), 40f).Localize("menu.settings");

            BuildLanguageButton();

            // Stagger the buttons in.
            for (int i = 0; i < buttons.childCount; i++)
            {
                Transform child = buttons.GetChild(i);
                child.localScale = Vector3.one * 0.6f;
                child.TweenScale(1f, 0.4f, Ease.OutBack, null, 0.08f + i * 0.06f);
            }

            TextMeshProUGUI version = Ui.Text("Version", Root, "v" + UnityEngine.Application.version, 26f, Palette.TextDim.WithAlpha(0.7f));
            version.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(400f, 40f));
        }

        private static Button Add(RectTransform parent, string name, ButtonStyle style, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction onClick, float font)
        {
            Button button = Ui.Button(name, parent, "", style, size, onClick, font);
            button.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), position, size, new Vector2(0.5f, 0.5f));
            return button;
        }

        private void BuildLanguageButton()
        {
            Button button = Ui.Button("Language", Root, string.Empty, ButtonStyle.Ghost, new Vector2(200f, 96f), App.ToggleLanguage, 38f);
            button.GetComponent<RectTransform>().Place(new Vector2(1f, 1f), new Vector2(-32f, -32f), new Vector2(200f, 96f), new Vector2(1f, 1f));
            button.GetComponentInChildren<TextMeshProUGUI>().Localize(LanguageLabel);
        }

        internal static string LanguageLabel()
        {
            return Loc.Current == Language.Russian
                ? "<color=#FFCB52>RU</color> | EN"
                : "RU | <color=#FFCB52>EN</color>";
        }

        public override void OnBack()
        {
            UnityEngine.Application.Quit();
        }
    }
}
