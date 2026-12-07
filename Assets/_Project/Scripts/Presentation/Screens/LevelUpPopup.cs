using System;
using System.Collections.Generic;
using MonsterRush.Application;
using MonsterRush.Core;
using MonsterRush.Presentation.Game;
using MonsterRush.Presentation.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterRush.Presentation.Screens
{
    /// <summary>Three upgrade cards. Modal: the run is paused until one is picked.</summary>
    public sealed class LevelUpPopup : PopupBase
    {
        protected override bool Modal => true;

        public void Build(IReadOnlyList<UpgradeChoice> choices, ContentSet content, Action<int> onPick)
        {
            GameSprites.Build();
            TextMeshProUGUI title = Ui.Text("Title", Panel, "", 76f, Palette.Gold, TextAlignmentOptions.Center, bold: true).Localize("levelup.title");
            title.characterSpacing = 6f;
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(860f, 100f), new Vector2(0.5f, 0.5f));
            TextMeshProUGUI hint = Ui.Text("Hint", Panel, "", 34f, Palette.TextDim, TextAlignmentOptions.Center).Localize("levelup.pick");
            hint.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -165f), new Vector2(860f, 50f), new Vector2(0.5f, 0.5f));

            for (int i = 0; i < choices.Count; i++)
            {
                int index = i;
                BuildCard(choices[i], content, new Vector2(0f, 250f - i * 370f), () =>
                {
                    onPick(index);
                    Close();
                }, i);
            }
        }

        private void BuildCard(UpgradeChoice choice, ContentSet content, Vector2 position, Action pick, int order)
        {
            string nameKey, descKey;
            Sprite icon;
            Color tint = Color.white;
            switch (choice.Kind)
            {
                case UpgradeKind.Weapon:
                    WeaponDef w = content.FindWeapon(choice.Id);
                    nameKey = w.NameKey;
                    descKey = w.DescKey;
                    icon = IconFor(choice.Id, out tint);
                    break;
                case UpgradeKind.Passive:
                    PassiveDef p = content.FindPassive(choice.Id);
                    nameKey = p.NameKey;
                    descKey = p.DescKey;
                    icon = IconFor(choice.Id, out tint);
                    break;
                case UpgradeKind.Heal:
                    nameKey = "card.heal";
                    descKey = "card.heal.desc";
                    icon = GameSprites.Potion;
                    break;
                default:
                    nameKey = "card.gold";
                    descKey = "card.gold.desc";
                    icon = GameSprites.Coin;
                    break;
            }

            bool isItem = choice.Kind == UpgradeKind.Weapon || choice.Kind == UpgradeKind.Passive;
            Color edge = choice.Kind == UpgradeKind.Weapon ? Palette.Teal : choice.Kind == UpgradeKind.Passive ? Palette.Gold : Palette.TextDim;

            Image card = Ui.Panel("Card", Panel, edge.WithAlpha(0.8f), 36f, raycast: true);
            card.rectTransform.Place(new Vector2(0.5f, 0.5f), position, new Vector2(860f, 330f), new Vector2(0.5f, 0.5f));
            Image inner = Ui.Panel("Inner", card.rectTransform, Palette.PanelLight, 32f);
            inner.rectTransform.Stretch(5f, 5f, 5f, 5f);

            Image iconBack = Ui.Panel("IconBack", card.rectTransform, Palette.Panel, 28f);
            iconBack.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(200f, 200f), new Vector2(0f, 0.5f));
            Image iconImage = Ui.Image("Icon", iconBack.rectTransform, icon, tint);
            iconImage.preserveAspect = true;
            iconImage.rectTransform.Stretch(26f, 26f, 26f, 26f);

            TextMeshProUGUI name = Ui.Text("Name", card.rectTransform, "", 50f, Palette.Sand, TextAlignmentOptions.Left, bold: true).Localize(nameKey);
            name.rectTransform.Place(new Vector2(0f, 1f), new Vector2(270f, -62f), new Vector2(430f, 70f), new Vector2(0f, 0.5f));
            name.enableAutoSizing = true;
            name.fontSizeMax = 50f;
            name.fontSizeMin = 30f;

            TextMeshProUGUI desc = Ui.Text("Desc", card.rectTransform, "", 31f, Palette.TextDim, TextAlignmentOptions.TopLeft).Localize(descKey);
            desc.textWrappingMode = TextWrappingModes.Normal;
            desc.rectTransform.Place(new Vector2(0f, 1f), new Vector2(270f, -105f), new Vector2(550f, 140f), new Vector2(0f, 1f));

            if (isItem)
            {
                bool fresh = choice.NewLevel == 1;
                TextMeshProUGUI tag = Ui.Text("Tag", card.rectTransform, "", 34f, fresh ? Palette.Teal : Palette.Gold, TextAlignmentOptions.Right, bold: true);
                tag.Localize(() => fresh ? Loc.T("card.new") : Loc.F("card.level", choice.NewLevel));
                tag.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-36f, -54f), new Vector2(240f, 50f), new Vector2(1f, 0.5f));

                for (int i = 0; i < 5; i++)
                {
                    Image pip = Ui.Panel("Pip", card.rectTransform, i < choice.NewLevel ? edge : new Color(1f, 1f, 1f, 0.12f), 6f);
                    pip.rectTransform.Place(new Vector2(0f, 0f), new Vector2(270f + i * 46f, 40f), new Vector2(36f, 16f), new Vector2(0f, 0.5f));
                }
            }

            Button button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = card;
            button.transition = Selectable.Transition.None;
            card.gameObject.AddComponent<PressFeedback>();
            button.onClick.AddListener(() => Ui.ClickFeedback?.Invoke());
            button.onClick.AddListener(() => pick());

            card.rectTransform.localScale = Vector3.one * 0.7f;
            card.rectTransform.TweenScale(1f, 0.35f, Ease.OutBack, null, 0.05f + order * 0.08f);
        }

        public static Sprite IconFor(string id, out Color tint)
        {
            tint = Color.white;
            switch (id)
            {
                case "magic_bolt": return GameSprites.Bolt;
                case "axes": return GameSprites.Axe;
                case "lightning": tint = new Color(0.6f, 0.85f, 1f); return GameSprites.Bolt;
                case "aura": tint = new Color(1f, 0.95f, 0.5f); return GameSprites.Ring;
                case "max_hp": return GameSprites.Potion;
                case "move_speed": return GameSprites.Hero;
                case "magnet": return GameSprites.Magnet;
                case "might": tint = new Color(1f, 0.55f, 0.45f); return GameSprites.Axe;
                case "haste": tint = new Color(0.7f, 1f, 0.8f); return GameSprites.Orb;
                default: return GameSprites.Gem;
            }
        }
    }
}
