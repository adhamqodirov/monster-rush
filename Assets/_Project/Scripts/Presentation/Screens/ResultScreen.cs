using MonsterRush.Application;
using MonsterRush.Core;
using MonsterRush.Presentation.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterRush.Presentation.Screens
{
    public sealed class ResultScreen : ScreenBase
    {
        public void Build(RunSummary summary, long score, long best, bool newBest)
        {
            bool win = summary.Victory;
            TextMeshProUGUI title = Ui.Text("Title", Root, "", 120f, win ? Palette.Gold : Palette.Hit, TextAlignmentOptions.Center, bold: true).Localize(win ? "result.victory" : "result.defeat");
            title.characterSpacing = 6f;
            title.enableAutoSizing = true;
            title.fontSizeMax = 120f;
            title.fontSizeMin = 60f;
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -260f), new Vector2(940f, 160f), new Vector2(0.5f, 0.5f));
            title.transform.localScale = Vector3.one * 0.5f;
            title.transform.TweenScale(1f, 0.5f, Ease.OutBack);

            Image panel = Ui.Image("Stats", Root, Fantasy.Panel, Color.white);
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(880f, 760f), new Vector2(0.5f, 0.5f));

            int seconds = Mathf.FloorToInt(summary.DurationSeconds);
            Row(panel.rectTransform, 0, "result.time", string.Format("{0:00}:{1:00}", seconds / 60, seconds % 60), Palette.Sand);
            Row(panel.rectTransform, 1, "result.kills", summary.Kills.ToString(), Palette.Sand);
            Row(panel.rectTransform, 2, "result.level", summary.Level.ToString(), Palette.Sand);
            Row(panel.rectTransform, 3, "result.gold", "+" + summary.Gold, Palette.Gold);
            Row(panel.rectTransform, 4, "result.best", best.ToString("N0"), Palette.Teal);
            TextMeshProUGUI hero = Ui.Text("Hero", Root, "", 44f, Palette.TextDim, TextAlignmentOptions.Center, bold: true)
                .Localize(App.Services.Content.HeroOrDefault(summary.HeroId).NameKey);
            hero.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -365f), new Vector2(700f, 60f), new Vector2(0.5f, 0.5f));

            if (newBest)
            {
                TextMeshProUGUI record = Ui.Text("Record", Root, "", 56f, Palette.Gold, TextAlignmentOptions.Center, bold: true).Localize("result.newbest");
                record.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 500f), new Vector2(860f, 80f), new Vector2(0.5f, 0.5f));
                TweenRunner.Run(1e6f, t => record.transform.localScale = Vector3.one * (1f + Mathf.Sin(Time.realtimeSinceStartup * 6f) * 0.06f), Ease.Linear, null, record);
            }

            Button retry = Ui.Button("Retry", Root, "", ButtonStyle.Primary, new Vector2(760f, 150f), () => App.StartRun(), 52f).Localize("result.retry");
            retry.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(0f, 360f), new Vector2(760f, 150f), new Vector2(0.5f, 0.5f));
            Button menu = Ui.Button("Menu", Root, "", ButtonStyle.Ghost, new Vector2(760f, 120f), () => App.ShowMenu()).Localize("result.menu");
            menu.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(0f, 200f), new Vector2(760f, 120f), new Vector2(0.5f, 0.5f));
        }

        public override void OnBack() => App.ShowMenu();

        private static void Row(RectTransform parent, int index, string labelKey, string value, Color color)
        {
            float y = 280f - index * 135f;
            TextMeshProUGUI label = Ui.Text("Label", parent, "", 44f, Palette.TextDim, TextAlignmentOptions.Left).Localize(labelKey);
            label.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(-200f, y), new Vector2(380f, 70f), new Vector2(0.5f, 0.5f));
            TextMeshProUGUI amount = Ui.Text("Value", parent, value, 58f, color, TextAlignmentOptions.Right, bold: true);
            amount.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(190f, y), new Vector2(400f, 80f), new Vector2(0.5f, 0.5f));
        }
    }
}
