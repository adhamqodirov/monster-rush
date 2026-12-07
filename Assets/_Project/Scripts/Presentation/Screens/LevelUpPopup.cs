using System;
using System.Collections.Generic;
using MonsterRush.Application;
using MonsterRush.Core;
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
            TextMeshProUGUI title = Ui.Text("Title", Panel, "", 76f, Palette.Gold, TextAlignmentOptions.Center, bold: true).Localize("levelup.title");
            title.characterSpacing = 6f;
            title.enableAutoSizing = true;
            title.fontSizeMax = 76f;
            title.fontSizeMin = 40f;
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -95f), new Vector2(900f, 100f), new Vector2(0.5f, 0.5f));
            TextMeshProUGUI hint = Ui.Text("Hint", Panel, "", 34f, Palette.TextDim, TextAlignmentOptions.Center).Localize("levelup.pick");
            hint.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(860f, 50f), new Vector2(0.5f, 0.5f));

            for (int i = 0; i < choices.Count; i++)
            {
                int index = i;
                BuildCard(choices[i], content, new Vector2(0f, 260f - i * 372f), () =>
                {
                    onPick(index);
                    Close();
                }, i);
            }
        }

        private void BuildCard(UpgradeChoice choice, ContentSet content, Vector2 position, Action pick, int order)
        {
            string nameKey, descKey, iconId = choice.Id;
            switch (choice.Kind)
            {
                case UpgradeKind.Weapon:
                    WeaponDef w = content.FindWeapon(choice.Id);
                    nameKey = w.NameKey;
                    descKey = w.DescKey;
                    break;
                case UpgradeKind.Passive:
                    PassiveDef p = content.FindPassive(choice.Id);
                    nameKey = p.NameKey;
                    descKey = p.DescKey;
                    break;
                case UpgradeKind.Heal:
                    nameKey = "card.heal";
                    descKey = "card.heal.desc";
                    break;
                default:
                    nameKey = "card.gold";
                    descKey = "card.gold.desc";
                    break;
            }

            bool isItem = choice.Kind == UpgradeKind.Weapon || choice.Kind == UpgradeKind.Passive;
            bool fresh = isItem && choice.NewLevel == 1;
            Color accent = choice.Kind == UpgradeKind.Weapon ? Palette.Teal : choice.Kind == UpgradeKind.Passive ? Palette.Gold : Palette.TextDim;

            Image card = Ui.Image("Card", Panel, fresh ? Fantasy.PanelSelected : Fantasy.WoodButton, Color.white, raycast: true);
            card.rectTransform.Place(new Vector2(0.5f, 0.5f), position, new Vector2(900f, 345f), new Vector2(0.5f, 0.5f));
            Image inner = Ui.Image("Inner", card.rectTransform, Fantasy.Slot, Color.white);
            inner.rectTransform.Stretch(14f, 14f, 14f, 14f);

            Image iconBack = Ui.Image("IconBack", card.rectTransform, Fantasy.DarkButton, Color.white);
            iconBack.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(210f, 210f), new Vector2(0f, 0.5f));
            Image glow = Ui.Image("Glow", iconBack.rectTransform, Sprites.SoftCircle, accent.WithAlpha(0.45f));
            glow.rectTransform.Stretch(10f, 10f, 10f, 10f);
            Image icon = Ui.Image("Icon", iconBack.rectTransform, Icons.Get(iconId), Color.white);
            icon.preserveAspect = true;
            icon.rectTransform.Stretch(30f, 30f, 30f, 30f);

            TextMeshProUGUI name = Ui.Text("Name", card.rectTransform, "", 50f, Palette.Sand, TextAlignmentOptions.Left, bold: true).Localize(nameKey);
            name.rectTransform.Place(new Vector2(0f, 1f), new Vector2(280f, -70f), new Vector2(400f, 70f), new Vector2(0f, 0.5f));
            name.enableAutoSizing = true;
            name.fontSizeMax = 50f;
            name.fontSizeMin = 28f;

            TextMeshProUGUI desc = Ui.Text("Desc", card.rectTransform, "", 32f, Palette.TextDim, TextAlignmentOptions.TopLeft).Localize(descKey);
            desc.textWrappingMode = TextWrappingModes.Normal;
            desc.rectTransform.Place(new Vector2(0f, 1f), new Vector2(280f, -115f), new Vector2(570f, 140f), new Vector2(0f, 1f));

            if (isItem)
            {
                TextMeshProUGUI tag = Ui.Text("Tag", card.rectTransform, "", 32f, fresh ? Palette.Teal : Palette.Gold, TextAlignmentOptions.Right, bold: true);
                tag.Localize(() => fresh ? Loc.T("card.new") : Loc.F("card.level", choice.NewLevel));
                tag.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-48f, -70f), new Vector2(170f, 50f), new Vector2(1f, 0.5f));

                for (int i = 0; i < 5; i++)
                {
                    Image pip = Ui.Panel("Pip", card.rectTransform, i < choice.NewLevel ? accent : new Color(1f, 1f, 1f, 0.14f), 6f);
                    pip.rectTransform.Place(new Vector2(0f, 0f), new Vector2(280f + i * 48f, 52f), new Vector2(38f, 18f), new Vector2(0f, 0.5f));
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
    }
}
