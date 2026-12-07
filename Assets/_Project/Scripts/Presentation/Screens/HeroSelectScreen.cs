using System.Collections.Generic;
using MonsterRush.Core;
using MonsterRush.Presentation.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterRush.Presentation.Screens
{
    /// <summary>Three hero cards with rotating 3D previews, stat bars and the starting weapon. The choice is remembered.</summary>
    public sealed class HeroSelectScreen : ScreenBase
    {
        private const float CardHeight = 440f;

        private readonly List<Image> _cards = new List<Image>();
        private readonly List<PortraitStudio> _studios = new List<PortraitStudio>();
        private string _selected;

        public void Build()
        {
            ContentSet content = App.Services.Content;
            _selected = content.HeroOrDefault(App.Services.Settings.Current.HeroId).Id;

            TextMeshProUGUI title = Ui.Text("Title", Root, "", 72f, Palette.Gold, TextAlignmentOptions.Center, bold: true).Localize("heroes.title");
            title.characterSpacing = 4f;
            title.enableAutoSizing = true;
            title.fontSizeMax = 72f;
            title.fontSizeMin = 40f;
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(980f, 100f), new Vector2(0.5f, 0.5f));

            // The list scales down on short screens so the buttons never cover a card.
            RectTransform list = Ui.Rect("Heroes", Root);
            list.Place(new Vector2(0.5f, 1f), new Vector2(0f, -185f), new Vector2(1040f, 3f * (CardHeight + 18f)), new Vector2(0.5f, 1f));
            float available = Mathf.Max(1000f, ((RectTransform)App.Canvas.transform).rect.height - 185f - 250f);
            list.localScale = Vector3.one * Mathf.Min(1f, available / list.sizeDelta.y);

            for (int i = 0; i < content.Heroes.Length; i++)
            {
                BuildCard(list, content, content.Heroes[i], i);
            }

            Button start = Ui.Button("Start", Root, "", ButtonStyle.Primary, new Vector2(660f, 150f), () => App.StartRun(), 58f).Localize("heroes.start");
            start.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(150f, 135f), new Vector2(660f, 150f), new Vector2(0.5f, 0.5f));
            Button back = Ui.Button("Back", Root, "", ButtonStyle.Ghost, new Vector2(280f, 130f), () => App.ShowMenu(), 38f).Localize("common.back");
            back.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(-345f, 135f), new Vector2(280f, 130f), new Vector2(0.5f, 0.5f));

            Highlight();
        }

        private void BuildCard(RectTransform list, ContentSet content, HeroDef hero, int index)
        {
            Image card = Ui.Image("Card " + hero.Id, list, Fantasy.Panel, Color.white, raycast: true);
            card.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -index * (CardHeight + 18f)), new Vector2(1020f, CardHeight), new Vector2(0.5f, 1f));
            _cards.Add(card);

            PortraitStudio studio = PortraitStudio.Create(App.Stage.Library, hero.Id, 440, 560, false, 28f + index * 3f, Palette.Hex(0x2B3524));
            _studios.Add(studio);
            Image frame = Ui.Image("PreviewFrame", card.rectTransform, Fantasy.Slot, Color.white);
            frame.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(312f, 392f), new Vector2(0f, 0.5f));
            RawImage preview = Ui.Rect("Preview", frame.rectTransform).Stretch(10f, 10f, 10f, 10f).gameObject.AddComponent<RawImage>();
            preview.texture = studio.Texture;
            preview.raycastTarget = false;

            TextMeshProUGUI name = Ui.Text("Name", card.rectTransform, "", 60f, Palette.Gold, TextAlignmentOptions.Left, bold: true).Localize(hero.NameKey);
            name.rectTransform.Place(new Vector2(0f, 1f), new Vector2(370f, -62f), new Vector2(620f, 74f), new Vector2(0f, 0.5f));
            TextMeshProUGUI desc = Ui.Text("Desc", card.rectTransform, "", 30f, Palette.TextDim, TextAlignmentOptions.TopLeft).Localize(hero.DescKey);
            desc.textWrappingMode = TextWrappingModes.Normal;
            desc.rectTransform.Place(new Vector2(0f, 1f), new Vector2(370f, -102f), new Vector2(610f, 76f), new Vector2(0f, 1f));

            // Bars are scaled to a little above the best hero in each stat.
            Bar(card.rectTransform, 0, "stat.hp", hero.MaxHp / 150f, Palette.Hit);
            Bar(card.rectTransform, 1, "stat.speed", (hero.MoveSpeed - 2.5f) / 2.6f, Palette.Teal);
            Bar(card.rectTransform, 2, "stat.armor", (hero.Armor + 0.4f) / 2.8f, Palette.Mana);
            Bar(card.rectTransform, 3, "stat.crit", hero.CritChance / 0.14f, Palette.Gold);

            WeaponDef weapon = content.FindWeapon(hero.StartingWeaponId);
            Image slot = Ui.Image("WeaponSlot", card.rectTransform, Fantasy.DarkButton, Color.white);
            slot.rectTransform.Place(new Vector2(0f, 0f), new Vector2(370f, 28f), new Vector2(86f, 86f), new Vector2(0f, 0f));
            Image icon = Ui.Image("Icon", slot.rectTransform, Icons.Get(weapon.Id), Color.white);
            icon.rectTransform.Stretch(10f, 10f, 10f, 10f);
            TextMeshProUGUI weaponName = Ui.Text("Weapon", card.rectTransform, "", 36f, Palette.Sand, TextAlignmentOptions.Left, bold: true).Localize(weapon.NameKey);
            weaponName.rectTransform.Place(new Vector2(0f, 0f), new Vector2(474f, 71f), new Vector2(520f, 50f), new Vector2(0f, 0.5f));

            Button button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = card;
            button.transition = Selectable.Transition.None;
            card.gameObject.AddComponent<PressFeedback>();
            string id = hero.Id;
            button.onClick.AddListener(() =>
            {
                Ui.ClickFeedback?.Invoke();
                Select(id);
            });
        }

        private static void Bar(RectTransform card, int row, string labelKey, float fraction, Color color)
        {
            float y = -200f - row * 33f;
            TextMeshProUGUI label = Ui.Text("Label", card, "", 24f, Palette.Sand, TextAlignmentOptions.Left, bold: true).Localize(labelKey);
            label.rectTransform.Place(new Vector2(0f, 1f), new Vector2(370f, y), new Vector2(200f, 30f), new Vector2(0f, 0.5f));
            Image back = Ui.Panel("Back", card, new Color(0f, 0f, 0f, 0.55f), 9f);
            back.rectTransform.Place(new Vector2(0f, 1f), new Vector2(575f, y), new Vector2(400f, 18f), new Vector2(0f, 0.5f));
            Image fill = Ui.Panel("Fill", back.rectTransform, color, 9f);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp(fraction, 0.1f, 1f), 1f);
            fill.rectTransform.offsetMin = new Vector2(2f, 2f);
            fill.rectTransform.offsetMax = new Vector2(-2f, -2f);
        }

        private void Select(string id)
        {
            _selected = id;
            App.Services.Settings.Current.HeroId = id;
            App.Services.Settings.Save();
            App.Stage.ShowDiorama(id);
            Highlight();
        }

        private void Highlight()
        {
            ContentSet content = App.Services.Content;
            for (int i = 0; i < _cards.Count; i++)
            {
                _cards[i].sprite = content.Heroes[i].Id == _selected ? Fantasy.PanelSelected : Fantasy.Panel;
            }
        }

        public override void OnBack() => App.ShowMenu();

        protected override void OnDestroy()
        {
            base.OnDestroy();
            foreach (PortraitStudio studio in _studios)
            {
                if (studio != null)
                {
                    Destroy(studio.gameObject);
                }
            }
        }
    }
}
