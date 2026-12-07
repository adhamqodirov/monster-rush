using MonsterRush.Application;
using MonsterRush.Core;
using MonsterRush.Presentation.Game;
using MonsterRush.Presentation.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterRush.Presentation.Screens
{
    /// <summary>
    /// In-run overlay: a run timeline with boss markers, gold and score on top; portrait, HP, XP and weapon/passive slots at
    /// the bottom; the minimap, boss bar, off-screen boss arrow, banners, low-HP vignette and the joystick.
    /// </summary>
    public sealed class RunHud : ScreenBase
    {
        private const float SlotSize = 82f;
        private const float BottomHeight = 244f;

        private sealed class Slot
        {
            public Image Icon;
            public readonly Image[] Pips = new Image[5];
            public string Id;
            public int Level;
        }

        private RunController _run;
        private RunSession _session;
        private Minimap _minimap;
        private PortraitStudio _portrait;
        private RectTransform _xpFill, _hpFill, _bossFill, _timeFill;
        private RectTransform _bossBar, _bossArrow, _bossArrowHead;
        private TextMeshProUGUI _level, _hp, _timer, _score, _gold, _bossName, _banner, _debug;
        private CanvasGroup _bannerGroup;
        private Image _vignette;
        private readonly Slot[] _weaponSlots = new Slot[UpgradeRoller.MaxWeapons];
        private readonly Slot[] _passiveSlots = new Slot[UpgradeRoller.MaxPassives];
        private int _lastSecond = -1, _lastScore = -1, _lastGold = -1, _lastLevel = -1, _lastHp = -1, _lastMaxHp = -1, _lastOwned = -1;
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

            // Low-HP vignette sits under the HUD and never blocks touches.
            _vignette = Ui.Image("Vignette", Root, VignetteSprite(), new Color(1f, 0.05f, 0.1f, 0f));
            _vignette.rectTransform.Stretch(-60f, -160f, -60f, -160f);

            Joystick = new FloatingJoystick(Root);

            BuildTopBar();
            BuildBottomBar();
            _minimap = new Minimap(Root, new Vector2(18f, BottomHeight + 20f), run.Context);
            BuildBossBar();
            BuildBossArrow();

            RectTransform bannerRoot = Ui.Rect("Banner", Root);
            bannerRoot.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 380f), new Vector2(1040f, 260f), new Vector2(0.5f, 0.5f));
            _bannerGroup = bannerRoot.gameObject.AddComponent<CanvasGroup>();
            _bannerGroup.alpha = 0f;
            _bannerGroup.blocksRaycasts = false;
            _banner = Ui.Text("Text", bannerRoot, "", 92f, Palette.Gold, TextAlignmentOptions.Center, bold: true);
            _banner.rectTransform.Stretch();
            _banner.characterSpacing = 4f;
            _banner.outlineWidth = 0.22f;
            _banner.outlineColor = new Color32(30, 12, 4, 255);

            _debug = Ui.Text("Debug", Root, "", 28f, Palette.Teal, TextAlignmentOptions.BottomLeft);
            _debug.rectTransform.Place(new Vector2(0f, 0f), new Vector2(24f, BottomHeight + Minimap.Diameter + 36f), new Vector2(800f, 140f), new Vector2(0f, 0f));
            _debug.gameObject.SetActive(_debugEnabled);

            Refresh(true);
        }

        // ----- top: gold, timer, score, run timeline -----

        private void BuildTopBar()
        {
            Image panel = Ui.Image("TopBar", Root, Fantasy.Panel, Color.white);
            RectTransform top = panel.rectTransform;
            top.anchorMin = new Vector2(0f, 1f);
            top.anchorMax = new Vector2(1f, 1f);
            top.pivot = new Vector2(0.5f, 1f);
            top.offsetMin = new Vector2(14f, -162f);
            top.offsetMax = new Vector2(-14f, -10f);

            Image coin = Ui.Image("GoldIcon", top, Icons.Coin, Color.white);
            coin.rectTransform.Place(new Vector2(0f, 1f), new Vector2(36f, -50f), new Vector2(52f, 52f), new Vector2(0f, 0.5f));
            _gold = Ui.Text("Gold", top, "0", 42f, Palette.Gold, TextAlignmentOptions.Left, bold: true);
            _gold.rectTransform.Place(new Vector2(0f, 1f), new Vector2(98f, -50f), new Vector2(220f, 56f), new Vector2(0f, 0.5f));

            _timer = Ui.Text("Timer", top, "00:00", 58f, Palette.Sand, TextAlignmentOptions.Center, bold: true);
            _timer.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(300f, 70f), new Vector2(0.5f, 0.5f));

            _score = Ui.Text("Score", top, "", 34f, Palette.Sand, TextAlignmentOptions.Right, bold: true);
            _score.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-40f, -50f), new Vector2(340f, 50f), new Vector2(1f, 0.5f));

            Image track = Ui.Panel("Timeline", top, new Color(0f, 0f, 0f, 0.65f), 11f);
            RectTransform bar = track.rectTransform;
            bar.anchorMin = new Vector2(0f, 0f);
            bar.anchorMax = new Vector2(1f, 0f);
            bar.offsetMin = new Vector2(44f, 34f);
            bar.offsetMax = new Vector2(-66f, 56f);
            _timeFill = Fill(bar, Palette.Hex(0xE5A93C), 10f);

            ContentSet content = _session.Content;
            foreach (float bossAt in content.BossTimes)
            {
                Marker(bar, bossAt / content.RunLengthSeconds, Icons.Skull, 50f);
            }

            Marker(bar, 1f, Icons.Crown, 54f);

            Button pause = Ui.IconButton("Pause", Root, 96f, Ui.DrawPauseIcon, () => _run.Pause());
            pause.GetComponent<RectTransform>().Place(new Vector2(1f, 1f), new Vector2(-18f, -176f), new Vector2(96f, 96f), new Vector2(1f, 1f));
        }

        private static void Marker(RectTransform bar, float fraction, Sprite icon, float size)
        {
            Image marker = Ui.Image("Marker", bar, icon, Color.white);
            marker.rectTransform.Place(new Vector2(fraction, 0.5f), Vector2.zero, new Vector2(size, size), new Vector2(0.5f, 0.5f));
        }

        // ----- bottom: portrait, HP, XP, slots -----

        private void BuildBottomBar()
        {
            Image panel = Ui.Image("BottomBar", Root, Fantasy.Panel, Color.white);
            RectTransform bottom = panel.rectTransform;
            bottom.Place(new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(1056f, BottomHeight), new Vector2(0.5f, 0f));

            _portrait = PortraitStudio.Create(App.Stage.Library, _session.Hero.Id, 256, 256, true, 0f, Palette.Hex(0x35422A));
            Image mask = Ui.Image("PortraitMask", bottom, Sprites.Circle, Color.white);
            mask.type = Image.Type.Simple;
            mask.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(18f, 8f), new Vector2(190f, 190f), new Vector2(0f, 0.5f));
            mask.gameObject.AddComponent<Mask>();
            RawImage face = Ui.Rect("Portrait", mask.rectTransform).Stretch().gameObject.AddComponent<RawImage>();
            face.texture = _portrait.Texture;
            face.raycastTarget = false;
            Image ring = Ui.Image("PortraitFrame", bottom, Fantasy.RoundFrame, Color.white);
            ring.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(8f, 8f), new Vector2(210f, 210f), new Vector2(0f, 0.5f));

            Image badge = Ui.Image("LevelBadge", bottom, Fantasy.GoldButton, Color.white);
            badge.pixelsPerUnitMultiplier = 1.6f;
            badge.rectTransform.Place(new Vector2(0f, 0f), new Vector2(113f, 8f), new Vector2(130f, 52f), new Vector2(0.5f, 0f));
            _level = Ui.Text("Level", badge.rectTransform, "", 30f, Palette.TextDark, TextAlignmentOptions.Center, bold: true);
            _level.rectTransform.Stretch();

            const float left = 234f, width = 796f;
            Image hpBack = Ui.Panel("HpBack", bottom, new Color(0f, 0f, 0f, 0.7f), 16f);
            hpBack.rectTransform.Place(new Vector2(0f, 1f), new Vector2(left, -24f), new Vector2(width, 54f), new Vector2(0f, 1f));
            _hpFill = Fill(hpBack.rectTransform, Palette.Hex(0xD8362E), 14f);
            _hp = Ui.Text("HpText", hpBack.rectTransform, "", 34f, Palette.White, TextAlignmentOptions.Center, bold: true);
            _hp.rectTransform.Stretch();

            Image xpBack = Ui.Panel("XpBack", bottom, new Color(0f, 0f, 0f, 0.7f), 9f);
            xpBack.rectTransform.Place(new Vector2(0f, 1f), new Vector2(left, -86f), new Vector2(width, 22f), new Vector2(0f, 1f));
            _xpFill = Fill(xpBack.rectTransform, Palette.Mana, 8f);

            float x = left;
            for (int i = 0; i < _weaponSlots.Length; i++)
            {
                _weaponSlots[i] = BuildSlot(bottom, x, Palette.Gold);
                x += SlotSize + 5f;
            }

            x += 12f;
            for (int i = 0; i < _passiveSlots.Length; i++)
            {
                _passiveSlots[i] = BuildSlot(bottom, x, Palette.Teal);
                x += SlotSize + 5f;
            }
        }

        private static Slot BuildSlot(RectTransform parent, float x, Color pipColor)
        {
            var slot = new Slot();
            Image back = Ui.Image("Slot", parent, Fantasy.Slot, Color.white);
            back.pixelsPerUnitMultiplier = 1.8f;
            back.rectTransform.Place(new Vector2(0f, 0f), new Vector2(x, 30f), new Vector2(SlotSize, SlotSize), new Vector2(0f, 0f));
            slot.Icon = Ui.Image("Icon", back.rectTransform, null, Color.white);
            slot.Icon.rectTransform.Stretch(10f, 10f, 10f, 10f);
            slot.Icon.enabled = false;
            for (int p = 0; p < slot.Pips.Length; p++)
            {
                Image pip = Ui.Image("Pip", parent, Sprites.White, pipColor);
                pip.rectTransform.Place(new Vector2(0f, 0f), new Vector2(x + 6f + p * 14.5f, 16f), new Vector2(11f, 9f), new Vector2(0f, 0f));
                pip.enabled = false;
                slot.Pips[p] = pip;
            }

            return slot;
        }

        private void RefreshSlots()
        {
            int total = 0;
            foreach (var pair in _session.Owned)
            {
                total += pair.Value;
            }

            if (total == _lastOwned)
            {
                return;
            }

            _lastOwned = total;
            foreach (WeaponDef w in _session.Content.Weapons)
            {
                Assign(_weaponSlots, w.Id, _session.GetLevel(w.Id));
            }

            foreach (PassiveDef p in _session.Content.Passives)
            {
                Assign(_passiveSlots, p.Id, _session.GetLevel(p.Id));
            }
        }

        private static void Assign(Slot[] slots, string id, int level)
        {
            if (level <= 0)
            {
                return;
            }

            foreach (Slot slot in slots)
            {
                if (slot.Id != null && slot.Id != id)
                {
                    continue;
                }

                if (slot.Id == null)
                {
                    slot.Id = id;
                    slot.Icon.sprite = Icons.Get(id);
                    slot.Icon.enabled = true;
                }

                if (slot.Level != level)
                {
                    slot.Level = level;
                    for (int i = 0; i < slot.Pips.Length; i++)
                    {
                        slot.Pips[i].enabled = i < level;
                    }

                    slot.Icon.transform.Punch(1.35f, 0.35f);
                }

                return;
            }
        }

        // ----- boss -----

        private void BuildBossBar()
        {
            Image back = Ui.Image("BossBar", Root, Fantasy.Slot, Color.white);
            _bossBar = back.rectTransform;
            _bossBar.Place(new Vector2(0.5f, 1f), new Vector2(-40f, -190f), new Vector2(780f, 64f), new Vector2(0.5f, 1f));
            _bossFill = Fill(_bossBar, Palette.Hex(0x9B35C9), 14f, 9f);
            _bossName = Ui.Text("BossName", _bossBar, "", 32f, Palette.White, TextAlignmentOptions.Center, bold: true);
            _bossName.rectTransform.Stretch();
            Image skull = Ui.Image("Skull", _bossBar, Icons.Skull, Color.white);
            skull.rectTransform.Place(new Vector2(0f, 0.5f), Vector2.zero, new Vector2(80f, 80f), new Vector2(0.5f, 0.5f));
            _bossBar.gameObject.SetActive(false);
        }

        private void BuildBossArrow()
        {
            _bossArrow = Ui.Rect("BossArrow", Root);
            _bossArrow.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110f, 110f), new Vector2(0.5f, 0.5f));
            _bossArrowHead = Ui.Rect("Head", _bossArrow).Stretch();
            Image head = Ui.Image("Arrow", _bossArrowHead, Icons.Arrowhead, Palette.Hit);
            head.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, 24f), new Vector2(56f, 56f), new Vector2(0.5f, 0.5f));
            Image skull = Ui.Image("Skull", _bossArrow, Icons.Skull, Color.white);
            skull.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(78f, 78f), new Vector2(0.5f, 0.5f));
            _bossArrow.gameObject.SetActive(false);
        }

        /// <summary>Points at a boss that is off screen, pinned just inside the edge.</summary>
        private void UpdateBossArrow()
        {
            RunContext ctx = _run.Context;
            int index = ctx.Enemies.BossIndex;
            bool show = false;
            if (index >= 0)
            {
                Vector2 pos = ctx.Enemies.Items[index].Pos;
                Vector3 view = ctx.Camera.WorldToViewportPoint(new Vector3(pos.x, 1f, pos.y));
                show = view.x < 0.02f || view.x > 0.98f || view.y < 0.12f || view.y > 0.9f;
                if (show)
                {
                    var anchor = new Vector2(Mathf.Clamp(view.x, 0.09f, 0.91f), Mathf.Clamp(view.y, 0.3f, 0.8f));
                    _bossArrow.anchorMin = _bossArrow.anchorMax = anchor;
                    Vector2 dir = new Vector2((view.x - anchor.x) * ctx.Camera.aspect, view.y - anchor.y);
                    _bossArrowHead.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
                    _bossArrow.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 7f) * 0.08f);
                }
            }

            if (_bossArrow.gameObject.activeSelf != show)
            {
                _bossArrow.gameObject.SetActive(show);
            }
        }

        private static RectTransform Fill(RectTransform parent, Color color, float radius, float inset = 3f)
        {
            Image fill = Ui.Panel("Fill", parent, color, radius);
            RectTransform r = fill.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = new Vector2(1f, 1f);
            r.offsetMin = new Vector2(inset, inset);
            r.offsetMax = new Vector2(-inset, -inset);
            return r;
        }

        private static void SetFill(RectTransform fill, float fraction)
        {
            fraction = Mathf.Clamp01(fraction);
            fill.anchorMax = new Vector2(fraction, 1f);
            fill.gameObject.SetActive(fraction > 0.005f);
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
            if (_session == null || _run == null)
            {
                return;
            }

            Refresh(false);
            _minimap.Update(Time.unscaledDeltaTime, _run.HeroFacing);
            UpdateBossArrow();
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
            SetFill(_timeFill, _session.Time / _session.Content.RunLengthSeconds);
            RefreshSlots();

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

            int score = seconds * 1000 + _session.Kills;
            if (force || score != _lastScore)
            {
                _lastScore = score;
                _score.text = Loc.F("hud.score", score);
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
            _lastScore = -1;
            if (_bossDef >= 0)
            {
                _bossName.text = BossName(_bossDef);
            }
        }

        public static string BossName(int def) => Loc.T(def == DefaultContent.BossSlime ? "hud.boss.slime" : "hud.boss.necro");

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

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (_portrait != null)
            {
                Destroy(_portrait.gameObject);
            }
        }
    }
}
