using System.Threading.Tasks;
using MonsterRush.Application;
using MonsterRush.Presentation.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterRush.Presentation.Screens
{
    /// <summary>Top 20 runs plus your own rank, from the Cloud Code module. Shows a friendly message when offline.</summary>
    public sealed class LeaderboardScreen : ScreenBase
    {
        private RectTransform _content;
        private TextMeshProUGUI _status;
        private Button _retry;
        private RectTransform _ownBar;

        public void Build()
        {
            TextMeshProUGUI title = Ui.Text("Title", Root, "", 84f, Palette.Sand, TextAlignmentOptions.Center, bold: true).Localize("lb.title");
            title.characterSpacing = 6f;
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(900f, 110f), new Vector2(0.5f, 0.5f));
            TextMeshProUGUI hint = Ui.Text("Hint", Root, "", 30f, Palette.TextDim, TextAlignmentOptions.Center).Localize("lb.hint");
            hint.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -225f), new Vector2(980f, 44f), new Vector2(0.5f, 0.5f));

            RectTransform viewport = Ui.Rect("Viewport", Root);
            viewport.Place(new Vector2(0.5f, 1f), new Vector2(0f, -280f), new Vector2(960f, 1150f), new Vector2(0.5f, 1f));
            viewport.gameObject.AddComponent<RectMask2D>();
            _content = Ui.Rect("Content", viewport);
            _content.anchorMin = new Vector2(0f, 1f);
            _content.anchorMax = new Vector2(1f, 1f);
            _content.pivot = new Vector2(0.5f, 1f);
            _content.anchoredPosition = Vector2.zero;
            var layout = _content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandHeight = false;
            _content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = _content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            viewport.gameObject.AddComponent<Image>().color = Color.clear;

            _status = Ui.Text("Status", Root, "", 40f, Palette.TextDim, TextAlignmentOptions.Center);
            _status.textWrappingMode = TextWrappingModes.Normal;
            _status.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(860f, 200f), new Vector2(0.5f, 0.5f));

            _retry = Ui.Button("Retry", Root, "", ButtonStyle.Secondary, new Vector2(460f, 110f), () => _ = LoadAsync(), 40f).Localize("lb.retry");
            _retry.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(460f, 110f), new Vector2(0.5f, 0.5f));
            _retry.gameObject.SetActive(false);

            _ownBar = Ui.Rect("OwnBar", Root);
            _ownBar.Place(new Vector2(0.5f, 0f), new Vector2(0f, 300f), new Vector2(960f, 96f), new Vector2(0.5f, 0.5f));

            Button back = Ui.Button("Back", Root, "", ButtonStyle.Ghost, new Vector2(700f, 120f), () => App.ShowMenu()).Localize("common.back");
            back.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(700f, 120f), new Vector2(0.5f, 0.5f));

            _ = LoadAsync();
        }

        public override void OnBack() => App.ShowMenu();

        private async Task LoadAsync()
        {
            Clear();
            _retry.gameObject.SetActive(false);
            _status.text = Loc.T("lb.loading");
            _status.color = Palette.TextDim;
            LeaderboardData data = null;
            try
            {
                await App.Services.Sync.SyncAsync();
                data = await App.Services.Backend.GetLeaderboardAsync();
            }
            catch (BackendException)
            {
                // handled below
            }

            if (this == null)
            {
                return;
            }

            if (data == null)
            {
                _status.text = Loc.T("lb.offline");
                _retry.gameObject.SetActive(true);
                return;
            }

            if (!data.Available)
            {
                _status.text = Loc.T("lb.unavailable");
                _retry.gameObject.SetActive(true);
                return;
            }

            if (data.Top.Count == 0)
            {
                _status.text = Loc.T("lb.empty");
                return;
            }

            _status.text = string.Empty;
            bool ownInTop = false;
            foreach (LeaderboardRowData row in data.Top)
            {
                ownInTop |= row.IsYou;
                AddRow(_content, row);
            }

            if (data.Own != null && !ownInTop)
            {
                AddRow(_ownBar, data.Own, pinned: true);
            }
        }

        private void Clear()
        {
            for (int i = _content.childCount - 1; i >= 0; i--)
            {
                Destroy(_content.GetChild(i).gameObject);
            }

            for (int i = _ownBar.childCount - 1; i >= 0; i--)
            {
                Destroy(_ownBar.GetChild(i).gameObject);
            }
        }

        private static void AddRow(RectTransform parent, LeaderboardRowData row, bool pinned = false)
        {
            Image bg = Ui.Panel("Row", parent, row.IsYou ? Palette.Teal.WithAlpha(0.28f) : Palette.Panel.WithAlpha(0.92f), 28f);
            if (pinned)
            {
                bg.rectTransform.Stretch();
            }
            else
            {
                bg.rectTransform.sizeDelta = new Vector2(0f, 84f);
                bg.gameObject.AddComponent<LayoutElement>().preferredHeight = 84f;
            }

            Color rankColor = row.Rank == 1 ? Palette.Gold : row.Rank <= 3 ? Palette.Sand : Palette.TextDim;
            TextMeshProUGUI rank = Ui.Text("Rank", bg.rectTransform, "#" + row.Rank, 40f, rankColor, TextAlignmentOptions.Left, bold: true);
            rank.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(150f, 60f), new Vector2(0f, 0.5f));
            string name = (row.PlayerName ?? string.Empty).Replace('_', ' ');
            if (row.IsYou)
            {
                name += "  (" + Loc.T("lb.you") + ")";
            }

            TextMeshProUGUI who = Ui.Text("Name", bg.rectTransform, name, 38f, Palette.Sand, TextAlignmentOptions.Left);
            who.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(180f, 0f), new Vector2(480f, 60f), new Vector2(0f, 0.5f));
            who.overflowMode = TextOverflowModes.Ellipsis;
            long seconds = row.Score / 1000;
            TextMeshProUGUI score = Ui.Text("Score", bg.rectTransform, string.Format("{0}:{1:00}  /  {2}", seconds / 60, seconds % 60, row.Score % 1000), 36f, Palette.Gold, TextAlignmentOptions.Right, bold: true);
            score.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(-28f, 0f), new Vector2(300f, 60f), new Vector2(1f, 0.5f));
        }
    }
}
