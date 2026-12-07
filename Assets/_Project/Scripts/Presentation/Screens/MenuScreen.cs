using MonsterRush.Application;
using MonsterRush.Presentation.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterRush.Presentation.Screens
{
    public sealed class MenuScreen : ScreenBase
    {
        public void Build()
        {
            RectTransform logo = Ui.Rect("Logo", Root);
            logo.Place(new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(900f, 560f), new Vector2(0.5f, 1f));
            BuildEmblem(logo);

            TextMeshProUGUI title = Ui.Text("Title", logo, "", 118f, Palette.Sand, TextAlignmentOptions.Center, bold: true).Localize("menu.title");
            title.characterSpacing = 4f;
            title.enableAutoSizing = true;
            title.fontSizeMax = 118f;
            title.fontSizeMin = 60f;
            title.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 92f), new Vector2(900f, 150f), new Vector2(0.5f, 0.5f));

            TextMeshProUGUI subtitle = Ui.Text("Subtitle", logo, "", 38f, Palette.Teal, TextAlignmentOptions.Center, bold: true).Localize("menu.subtitle");
            subtitle.characterSpacing = 10f;
            subtitle.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(900f, 60f), new Vector2(0.5f, 0.5f));

            // Gentle bob so the menu feels alive.
            Vector2 logoBase = logo.anchoredPosition;
            TweenRunner.Run(1e6f, t => logo.anchoredPosition = logoBase + new Vector2(0f, Mathf.Sin(Time.time * 1.4f) * 8f), Ease.Linear, null, logo);

            RectTransform buttons = Ui.Rect("Buttons", Root);
            buttons.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -330f), new Vector2(780f, 900f), new Vector2(0.5f, 0.5f));
            var layout = buttons.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 34f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            Ui.Button("Play", buttons, "", ButtonStyle.Primary, new Vector2(760f, 160f), () => App.StartRun(), 54f).Localize("menu.play");
            Ui.Button("Upgrades", buttons, "", ButtonStyle.Secondary, new Vector2(760f, 120f), () => App.ShowScreen<ShopScreen>(x => x.Build())).Localize("menu.upgrades");
            Ui.Button("Leaderboard", buttons, "", ButtonStyle.Secondary, new Vector2(760f, 120f), () => App.ShowScreen<LeaderboardScreen>(x => x.Build())).Localize("menu.leaderboard");
            Ui.Button("Settings", buttons, "", ButtonStyle.Ghost, new Vector2(760f, 120f),
                () => App.OpenPopup<SettingsPopup>(new Vector2(900f, 1320f), p => p.Build())).Localize("menu.settings");

            BuildLanguageButton();

            // Stagger the buttons in.
            for (int i = 0; i < buttons.childCount; i++)
            {
                Transform child = buttons.GetChild(i);
                child.localScale = Vector3.one * 0.6f;
                child.TweenScale(1f, 0.4f, Ease.OutBack, null, 0.08f + i * 0.06f);
            }

            TextMeshProUGUI version = Ui.Text("Version", Root, "v" + UnityEngine.Application.version, 26f, Palette.TextDim.WithAlpha(0.6f));
            version.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(400f, 40f));
        }

        private static void BuildEmblem(RectTransform logo)
        {
            RectTransform emblem = Ui.Rect("Emblem", logo);
            emblem.Place(new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(380f, 380f), new Vector2(0.5f, 1f));

            Image glow = Ui.Image("Glow", emblem, Sprites.SoftCircle, Palette.Teal.WithAlpha(0.3f));
            glow.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 560f));
            Image hero = Ui.Image("Hero", emblem, HeroArt.Hero, Color.white);
            hero.rectTransform.Stretch();

            // A gentle pulse keeps the emblem alive.
            TweenRunner.Run(1e6f, t => emblem.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 1.6f) * 0.015f), Ease.Linear, null, emblem);
        }

        private void BuildLanguageButton()
        {
            Button button = Ui.Button("Language", Root, string.Empty, ButtonStyle.Ghost, new Vector2(190f, 96f), App.ToggleLanguage, 40f);
            button.GetComponent<RectTransform>().Place(new Vector2(1f, 1f), new Vector2(-40f, -40f), new Vector2(190f, 96f), new Vector2(1f, 1f));
            button.GetComponentInChildren<TextMeshProUGUI>().Localize(LanguageLabel);
        }

        internal static string LanguageLabel()
        {
            return Loc.Current == Language.Russian
                ? "<color=#2EC4B6>RU</color> | EN"
                : "RU | <color=#2EC4B6>EN</color>";
        }

        public override void OnBack()
        {
            UnityEngine.Application.Quit();
        }
    }
}
