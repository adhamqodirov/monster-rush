using MonsterRush.Application;
using MonsterRush.Core;
using MonsterRush.Presentation.Game;
using MonsterRush.Presentation.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterRush.Presentation.Screens
{
    /// <summary>Permanent upgrades bought with gold. Purchases apply instantly on the local copy and are confirmed by the server.</summary>
    public sealed class ShopScreen : ScreenBase
    {
        private RectTransform _rows;
        private TextMeshProUGUI _gold;
        private TextMeshProUGUI _status;

        public void Build()
        {
            TextMeshProUGUI title = Ui.Text("Title", Root, "", 84f, Palette.Sand, TextAlignmentOptions.Center, bold: true).Localize("shop.title");
            title.characterSpacing = 6f;
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(900f, 110f), new Vector2(0.5f, 0.5f));
            TextMeshProUGUI hint = Ui.Text("Hint", Root, "", 34f, Palette.TextDim, TextAlignmentOptions.Center).Localize("shop.hint");
            hint.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -230f), new Vector2(900f, 50f), new Vector2(0.5f, 0.5f));

            GameSprites.Build();
            Image coin = Ui.Image("Coin", Root, GameSprites.Coin, Color.white);
            coin.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(-70f, -320f), new Vector2(80f, 80f), new Vector2(0.5f, 0.5f));
            _gold = Ui.Text("Gold", Root, "0", 70f, Palette.Gold, TextAlignmentOptions.Left, bold: true);
            _gold.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(-20f, -320f), new Vector2(400f, 90f), new Vector2(0f, 0.5f));

            _rows = Ui.Rect("Rows", Root);
            _rows.Place(new Vector2(0.5f, 1f), new Vector2(0f, -410f), new Vector2(960f, 1100f), new Vector2(0.5f, 1f));

            _status = Ui.Text("Status", Root, "", 30f, Palette.TextDim, TextAlignmentOptions.Center);
            _status.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 300f), new Vector2(900f, 44f), new Vector2(0.5f, 0.5f));

            Button back = Ui.Button("Back", Root, "", ButtonStyle.Ghost, new Vector2(700f, 120f), () => App.ShowMenu()).Localize("common.back");
            back.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(700f, 120f), new Vector2(0.5f, 0.5f));

            App.Services.Sync.Changed += Refresh;
            Refresh();
            _ = App.Services.Sync.SyncAsync();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            App.Services.Sync.Changed -= Refresh;
        }

        protected override void OnLanguageChanged() => Refresh();

        public override void OnBack() => App.ShowMenu();

        private void Refresh()
        {
            if (this == null || _rows == null)
            {
                return;
            }

            MetaProfile profile = App.Services.Profile.Profile;
            _gold.text = profile.Gold.ToString();
            _status.text = App.Services.Sync.Busy ? Loc.T("status.syncing") : App.Services.Sync.Online ? Loc.T("status.online") : Loc.T("status.offline");
            _status.color = App.Services.Sync.Online ? Palette.Teal : Palette.TextDim;

            for (int i = _rows.childCount - 1; i >= 0; i--)
            {
                Destroy(_rows.GetChild(i).gameObject);
            }

            ContentSet content = App.Services.Content;
            for (int i = 0; i < content.Shop.Length; i++)
            {
                BuildRow(content, content.Shop[i], profile, i);
            }
        }

        private void BuildRow(ContentSet content, ShopUpgradeDef def, MetaProfile profile, int index)
        {
            int level = profile.GetLevel(def.Id);
            bool maxed = level >= def.MaxLevel;
            int cost = maxed ? 0 : MetaRules.Cost(def, level);
            bool affordable = !maxed && profile.Gold >= cost;

            Image row = Ui.Panel("Row", _rows, Palette.Panel.WithAlpha(0.95f), 36f);
            row.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -index * 215f), new Vector2(960f, 195f), new Vector2(0.5f, 1f));

            TextMeshProUGUI name = Ui.Text("Name", row.rectTransform, Loc.T(def.NameKey), 46f, Palette.Sand, TextAlignmentOptions.Left, bold: true);
            name.rectTransform.Place(new Vector2(0f, 1f), new Vector2(36f, -46f), new Vector2(560f, 60f), new Vector2(0f, 0.5f));
            TextMeshProUGUI desc = Ui.Text("Desc", row.rectTransform, Loc.F(def.NameKey + ".desc", Amount(def)), 30f, Palette.TextDim, TextAlignmentOptions.Left);
            desc.rectTransform.Place(new Vector2(0f, 1f), new Vector2(36f, -100f), new Vector2(580f, 44f), new Vector2(0f, 0.5f));

            for (int p = 0; p < def.MaxLevel; p++)
            {
                Image pip = Ui.Panel("Pip", row.rectTransform, p < level ? Palette.Teal : new Color(1f, 1f, 1f, 0.14f), 7f);
                pip.rectTransform.Place(new Vector2(0f, 0f), new Vector2(36f + p * 54f, 30f), new Vector2(44f, 16f), new Vector2(0f, 0.5f));
            }

            string id = def.Id;
            Button buy = Ui.Button("Buy", row.rectTransform, maxed ? Loc.T("shop.max") : cost.ToString(),
                maxed ? ButtonStyle.Ghost : affordable ? ButtonStyle.Primary : ButtonStyle.Ghost, new Vector2(250f, 120f), () => OnBuy(id), 44f);
            buy.GetComponent<RectTransform>().Place(new Vector2(1f, 0.5f), new Vector2(-30f, 0f), new Vector2(250f, 120f), new Vector2(1f, 0.5f));
            buy.interactable = !maxed;
        }

        private void OnBuy(string id)
        {
            BuyResult result = App.Services.Sync.Buy(App.Services.Content, id);
            if (result == BuyResult.Bought)
            {
                App.Feedback(Infrastructure.SoundId.Pickup, Infrastructure.HapticStrength.Medium, 1f, 1.2f);
                _ = App.Services.Sync.SyncAsync();
            }
            else if (result == BuyResult.NotEnoughGold)
            {
                App.Feedback(Infrastructure.SoundId.Hurt, Infrastructure.HapticStrength.Light, 0.6f, 1f);
                App.ShowToast(Loc.T("shop.broke"), Palette.Hit);
                _gold.transform.Punch(1.15f, 0.3f);
            }
        }

        private static string Amount(ShopUpgradeDef def)
        {
            switch (def.Id)
            {
                case "might":
                case "move_speed": return Mathf.RoundToInt(def.PerLevel * 100f).ToString();
                case "regen": return def.PerLevel.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
                default: return Mathf.RoundToInt(def.PerLevel).ToString();
            }
        }
    }
}
