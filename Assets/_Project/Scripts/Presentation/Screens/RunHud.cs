using MonsterRush.Application;
using MonsterRush.Core;
using MonsterRush.Presentation.Game;
using MonsterRush.Presentation.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterRush.Presentation.Screens
{
    /// <summary>In-run overlay: HP / XP bars, timer, kills, gold, boss bar, banners, low-HP vignette and the joystick.</summary>
    public sealed class RunHud : ScreenBase
    {
        private RunController _run;
        private RunSession _session;
        private RectTransform _xpFill, _hpFill, _bossFill;
        private RectTransform _bossBar;
        private TextMeshProUGUI _level, _hp, _timer, _kills, _gold, _bossName, _banner, _debug;
        private CanvasGroup _bannerGroup;
        private Image _vignette;
        private int _lastSecond = -1, _lastKills = -1, _lastGold = -1, _lastLevel = -1, _lastHp = -1, _lastMaxHp = -1;
        private float _debugClock, _fps = 60f;
        private int _debugFrames;
        private bool _debugEnabled;
        private int _bossDef = -1;

        public FloatingJoystick Joystick { get; private set; }

        public void Build(RunController run, RunSession session)
        {
            _run = run;
            _session = session;
            _debugEnabled = App.Services.Settings.Current.DebugOverlay;

            Joystick = new FloatingJoystick(Root);

            // XP bar across the top.
            Image xpBack = Ui.Panel("XpBack", Root, new Color(0f, 0f, 0f, 0.55f), 14f);
            xpBack.rectTransform.anchorMin = new Vector2(0f, 1f);
            xpBack.rectTransform.anchorMax = new Vector2(1f, 1f);
            xpBack.rectTransform.pivot = new Vector2(0.5f, 1f);
            xpBack.rectTransform.offsetMin = new Vector2(24f, -44f);
            xpBack.rectTransform.offsetMax = new Vector2(-24f, -14f);
            _xpFill = Fill(xpBack.rectTransform, new Color(0.4f, 0.75f, 1f), 14f);

            _level = Ui.Text("Level", Root, "", 40f, Palette.Sand, TextAlignmentOptions.Left, bold: true);
            _level.rectTransform.Place(new Vector2(0f, 1f), new Vector2(28f, -62f), new Vector2(260f, 50f), new Vector2(0f, 1f));

            // HP bar.
            Image hpBack = Ui.Panel("HpBack", Root, new Color(0f, 0f, 0f, 0.55f), 22f);
            hpBack.rectTransform.Place(new Vector2(0f, 1f), new Vector2(28f, -120f), new Vector2(440f, 46f), new Vector2(0f, 1f));
            _hpFill = Fill(hpBack.rectTransform, new Color(0.9f, 0.25f, 0.3f), 22f);
            _hp = Ui.Text("HpText", hpBack.rectTransform, "", 30f, Palette.White, TextAlignmentOptions.Center, bold: true);
            _hp.rectTransform.Stretch();

            // Timer, kills, gold.
            _timer = Ui.Text("Timer", Root, "00:00", 64f, Palette.Sand, TextAlignmentOptions.Center, bold: true);
            _timer.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(320f, 80f), new Vector2(0.5f, 1f));

            Image gold = Ui.Image("GoldIcon", Root, GameSprites.Coin, Color.white);
            gold.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-250f, -190f), new Vector2(50f, 50f), new Vector2(0.5f, 0.5f));
            _gold = Ui.Text("Gold", Root, "0", 40f, Palette.Gold, TextAlignmentOptions.Left, bold: true);
            _gold.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-215f, -190f), new Vector2(180f, 50f), new Vector2(0f, 0.5f));
            Image skull = Ui.Image("KillIcon", Root, GameSprites.Slime, Color.white);
            skull.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-250f, -125f), new Vector2(50f, 50f), new Vector2(0.5f, 0.5f));
            _kills = Ui.Text("Kills", Root, "0", 40f, Palette.Sand, TextAlignmentOptions.Left, bold: true);
            _kills.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-215f, -125f), new Vector2(180f, 50f), new Vector2(0f, 0.5f));

            Button pause = Ui.IconButton("Pause", Root, 100f, Ui.DrawPauseIcon, () => _run.Pause());
            pause.GetComponent<RectTransform>().Place(new Vector2(1f, 1f), new Vector2(-24f, -62f), new Vector2(100f, 100f), new Vector2(1f, 1f));
            // Nudge the stats left of the button.
            gold.rectTransform.anchoredPosition = new Vector2(-250f, -190f);

            // Boss bar.
            Image bossBack = Ui.Panel("BossBar", Root, new Color(0f, 0f, 0f, 0.65f), 20f);
            _bossBar = bossBack.rectTransform;
            _bossBar.Place(new Vector2(0.5f, 1f), new Vector2(0f, -260f), new Vector2(760f, 40f), new Vector2(0.5f, 1f));
            _bossFill = Fill(_bossBar, new Color(0.75f, 0.2f, 0.9f), 20f);
            _bossName = Ui.Text("BossName", _bossBar, "", 28f, Palette.White, TextAlignmentOptions.Center, bold: true);
            _bossName.rectTransform.Stretch();
            _bossBar.gameObject.SetActive(false);

            // Banner.
            RectTransform bannerRoot = Ui.Rect("Banner", Root);
            bannerRoot.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 330f), new Vector2(1000f, 160f), new Vector2(0.5f, 0.5f));
            _bannerGroup = bannerRoot.gameObject.AddComponent<CanvasGroup>();
            _bannerGroup.alpha = 0f;
            _banner = Ui.Text("Text", bannerRoot, "", 96f, Palette.Gold, TextAlignmentOptions.Center, bold: true);
            _banner.rectTransform.Stretch();
            _banner.characterSpacing = 6f;

            // Low-HP vignette (on top, never blocks touches).
            _vignette = Ui.Image("Vignette", Root, VignetteSprite(), new Color(1f, 0.05f, 0.1f, 0f));
            _vignette.rectTransform.Stretch(-60f, -60f, -60f, -60f);

            _debug = Ui.Text("Debug", Root, "", 30f, Palette.Teal, TextAlignmentOptions.BottomLeft);
            _debug.rectTransform.Place(new Vector2(0f, 0f), new Vector2(20f, 20f), new Vector2(700f, 140f), new Vector2(0f, 0f));
            _debug.gameObject.SetActive(_debugEnabled);

            Refresh(true);
        }

        private static RectTransform Fill(RectTransform parent, Color color, float radius)
        {
            Image fill = Ui.Panel("Fill", parent, color, radius);
            RectTransform r = fill.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = new Vector2(1f, 1f);
            r.offsetMin = new Vector2(3f, 3f);
            r.offsetMax = new Vector2(-3f, -3f);
            return r;
        }

        private static void SetFill(RectTransform fill, float fraction)
        {
            fill.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
        }

        private static Sprite _vignetteSprite;

        private static Sprite VignetteSprite()
        {
            if (_vignetteSprite != null)
            {
                return _vignetteSprite;
            }

            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) * 0.55f + Mathf.Sqrt(dx * dx + dy * dy) * 0.45f;
                    float a = Mathf.SmoothStep(0.55f, 1.15f, d);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            _vignetteSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _vignetteSprite;
        }

        public override void OnBack() => _run.Pause();

        private void Update()
        {
            if (_session == null)
            {
                return;
            }

            Refresh(false);
            if (_debugEnabled)
            {
                _debugClock += Time.unscaledDeltaTime;
                _debugFrames++;
                if (_debugClock >= 0.5f)
                {
                    _fps = _debugFrames / _debugClock;
                    _debugClock = 0f;
                    _debugFrames = 0;
                    _debug.SetText("{0:0} FPS  sim {1:0.00} ms  GC0 {2}\nenemies {3}  shots {4}  pickups {5}", _fps, _run.SimMilliseconds, _run.GcCollections, _run.Context.Enemies.Alive, _run.Context.Projectiles.Alive, _run.Context.Pickups.Alive);
                }
            }
        }

        private void Refresh(bool force)
        {
            SetFill(_xpFill, _session.Xp / (float)_session.XpToNext);
            SetFill(_hpFill, _session.Hp / _session.MaxHp);
            int hp = Mathf.CeilToInt(_session.Hp), max = Mathf.RoundToInt(_session.MaxHp);
            if (force || hp != _lastHp || max != _lastMaxHp)
            {
                _lastHp = hp;
                _lastMaxHp = max;
                _hp.SetText("{0} / {1}", hp, max);
            }

            if (force || _session.Level != _lastLevel)
            {
                _lastLevel = _session.Level;
                _level.text = Loc.F("hud.level", _session.Level);
            }

            int seconds = Mathf.FloorToInt(_session.Time);
            if (force || seconds != _lastSecond)
            {
                _lastSecond = seconds;
                _timer.SetText("{0:00}:{1:00}", seconds / 60, seconds % 60);
            }

            if (force || _session.Kills != _lastKills)
            {
                _lastKills = _session.Kills;
                _kills.SetText("{0}", _session.Kills);
            }

            if (force || _session.Gold != _lastGold)
            {
                _lastGold = _session.Gold;
                _gold.SetText("{0}", _session.Gold);
            }
        }

        protected override void OnLanguageChanged()
        {
            _lastLevel = -1;
            if (_bossDef >= 0)
            {
                _bossName.text = BossName(_bossDef);
            }
        }

        private static string BossName(int def) => Loc.T(def == DefaultContent.BossSlime ? "hud.boss.slime" : "hud.boss.necro");

        public void SetBoss(int def, float fraction)
        {
            bool show = def >= 0 && fraction > 0f;
            if (_bossBar.gameObject.activeSelf != show)
            {
                _bossBar.gameObject.SetActive(show);
            }

            if (show)
            {
                if (_bossDef != def)
                {
                    _bossDef = def;
                    _bossName.text = BossName(def);
                }

                SetFill(_bossFill, fraction);
            }
            else
            {
                _bossDef = -1;
            }
        }

        public void SetVignette(float alpha) => _vignette.color = new Color(1f, 0.05f, 0.1f, Mathf.Clamp01(alpha));

        public void ShowBanner(string text, Color color)
        {
            _banner.text = text;
            _banner.color = color;
            _bannerGroup.alpha = 1f;
            _bannerGroup.transform.localScale = Vector3.one * 0.5f;
            _bannerGroup.transform.TweenScale(1f, 0.35f, Ease.OutBack);
            _bannerGroup.TweenAlpha(0f, 0.5f, Ease.InQuad, null, 1.6f);
        }
    }
}
