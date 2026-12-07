using System;
using System.Text;
using MonsterRush.Application;
using MonsterRush.Core;
using MonsterRush.Infrastructure;
using MonsterRush.Presentation.Screens;
using MonsterRush.Presentation.UI;
using MonsterRush.Presentation.World;
using UnityEngine;

namespace MonsterRush.Presentation.Game
{
    /// <summary>
    /// Orchestrates one run: builds the world and the systems, advances them from a single Update, and bridges
    /// <see cref="RunSession"/> events to the UI. The rules live in the session; this class only wires and renders.
    /// </summary>
    public sealed class RunController : MonoBehaviour
    {
        private App _app;
        private AppServices _services;
        private RunContext _ctx;
        private RunSession _session;
        private HeroActor _hero;
        private WeaponSystem _weapons;
        private RunHud _hud;
        private Stage _stage;
        private CameraRig _rig;
        private Transform _worldRoot;
        private RectTransform _numbers;
        private readonly QualityGovernor _governor = new QualityGovernor();
        private float _heartbeat;
        private float _endTimer = -1f;
        private bool _ended;
        private bool _assisted; // a test hook touched this run: keep it off the server
        private bool _swarmAnnounced;

        /// <summary>
        /// Test hooks (set from Editor scripts): fast-forward factor, a scripted circular walk, automatic card picks and an
        /// unkillable hero, for balance checks and screenshots.
        /// </summary>
        public static float DebugSpeed = 1f;
        public static bool DebugAutoMove;
        public static bool DebugAutoPick;
        public static bool DebugImmortal;

        public RunContext Context => _ctx;

        /// <summary>Last movement direction (the minimap arrow).</summary>
        public Vector2 HeroFacing { get; private set; } = Vector2.up;

        /// <summary>Smoothed CPU milliseconds the gameplay simulation takes per frame (shown in the debug overlay).</summary>
        public float SimMilliseconds { get; private set; }

        /// <summary>Gen-0 garbage collections since the run started: stays flat when the hot paths allocate nothing.</summary>
        public int GcCollections => GC.CollectionCount(0) - _gcAtStart;

        private int _gcAtStart;
        private readonly System.Diagnostics.Stopwatch _stopwatch = new System.Diagnostics.Stopwatch();

        public void Begin(App app)
        {
            _app = app;
            _services = app.Services;
            _stage = app.Stage;
            _stage.HideDiorama();

            _worldRoot = new GameObject("World").transform;
            _worldRoot.SetParent(transform, false);

            Camera camera = _stage.Camera;
            _rig = new CameraRig(camera, Vector2.zero);
            _rig.Update(Vector2.zero, Vector2.zero, 0f, 0f);

            ContentSet content = _services.Content;
            _session = new RunSession(content, _services.Profile.Profile, new XorShiftRandom(Environment.TickCount), _services.Settings.Current.HeroId);
            _ctx = new RunContext
            {
                Session = _session,
                Content = content,
                Rng = new XorShiftRandom(Environment.TickCount ^ 0x5bd1e995),
                Stage = _stage,
                Library = _stage.Library,
                Camera = camera,
                Rig = _rig,
                Feedback = _app.Feedback
            };
            _numbers = Ui.Rect("DamageNumbers", app.WorldUiLayer).Stretch();
            _ctx.Fx = new FxSystem(_stage.Library, camera, _worldRoot, _numbers);
            _ctx.Pickups = new PickupSystem(_ctx);
            _ctx.Projectiles = new ProjectileSystem(_ctx);
            _ctx.Enemies = new EnemySystem(_ctx);
            _weapons = new WeaponSystem(_ctx);
            _hero = new HeroActor(_ctx, _worldRoot);
            _ctx.WeaponFired = _hero.OnWeaponFired;

            _session.HeroHurt += _ => { _hero.OnHurt(); };
            _session.BossDue += OnBossDue;
            _session.LeveledUp += OnLeveledUp;
            _session.StateChanged += OnStateChanged;

            _hud = _app.ShowScreen<RunHud>(h => h.Build(this, _session));
            _gcAtStart = GC.CollectionCount(0);
            _stage.Focus = Vector2.zero;
            _stage.DrawGameplay = DrawWorld;
        }

        private void DrawWorld(WorldRenderer renderer)
        {
            _ctx.Enemies.Draw(renderer);
            _ctx.Pickups.Draw(renderer);
            _ctx.Projectiles.Draw(renderer);
            _weapons.Draw(renderer);
            _hero.Draw(renderer);
            _ctx.Fx.Draw(renderer);
        }

        // ----- session events -----

        private void OnBossDue(int index)
        {
            Vector2 pos = _ctx.Enemies.SpawnBoss(index);
            _rig.Nudge(pos);
            int def = _ctx.Content.BossEnemyIndex[index];
            _hud.ShowBanner(Loc.T("banner.boss") + "\n<size=60%>" + RunHud.BossName(def) + "</size>", Palette.Hit);
            _ctx.Feedback(SoundId.BossAlarm, HapticStrength.Heavy, 1f, 1f);
            _ctx.Fx.AddTrauma(0.5f);
        }

        private void OnLeveledUp(int level)
        {
            _ctx.Fx.Ring(_ctx.HeroPos, 4.5f, 0.6f, new Color(1f, 0.95f, 0.5f, 0.9f));
            _ctx.Fx.Burst(_ctx.HeroPos, 26, new Color(1f, 0.9f, 0.4f), 8f, 0.8f, 0.45f, true);
            _ctx.Feedback(SoundId.LevelUp, HapticStrength.Medium, 1f, 1f);
            TweenRunner.Delay(0.35f, OpenLevelUp, this);
        }

        private void OpenLevelUp()
        {
            if (_session.State != RunState.LevelUp || _ended || DebugAutoPick)
            {
                return;
            }

            _app.OpenPopup<LevelUpPopup>(new Vector2(980f, 1420f), p =>
                p.Build(_session.Choices, _ctx.Content, index => _session.Choose(index)));
        }

        private void OnStateChanged(RunState state)
        {
            if (state == RunState.Death)
            {
                _hero.StartDeath();
                _ctx.Feedback(SoundId.Lose, HapticStrength.Heavy, 1f, 1f);
                _ctx.Fx.AddTrauma(0.8f);
                _endTimer = 1.3f;
            }
            else if (state == RunState.Victory)
            {
                _ctx.Enemies.ClearAll();
                _ctx.Projectiles.Clear();
                _weapons.Hide();
                _hud.ShowBanner(Loc.T("banner.victory"), Palette.Gold);
                _ctx.Feedback(SoundId.Win, HapticStrength.Heavy, 1f, 1f);
                _ctx.Fx.Burst(_ctx.HeroPos, 60, new Color(1f, 0.9f, 0.4f), 10f, 1.4f, 0.5f, true);
                _endTimer = 2.6f;
            }
        }

        // ----- pause / quit -----

        public void Pause()
        {
            if (_ended || _app.HasPopup || (_session.State != RunState.Playing && _session.State != RunState.BossIntro))
            {
                return;
            }

            _session.Pause();
            _app.OpenPopup<PausePopup>(new Vector2(900f, 1300f), p => p.Build(
                () => _session.Resume(), QuitToMenu, BuildSummaryText()));
        }

        private string BuildSummaryText()
        {
            var sb = new StringBuilder();
            foreach (WeaponDef w in _ctx.Content.Weapons)
            {
                int level = _session.GetLevel(w.Id);
                if (level > 0)
                {
                    sb.Append(Loc.T(w.NameKey)).Append("  ").Append(Loc.F("card.level", level)).Append('\n');
                }
            }

            foreach (PassiveDef p in _ctx.Content.Passives)
            {
                int level = _session.GetLevel(p.Id);
                if (level > 0)
                {
                    sb.Append(Loc.T(p.NameKey)).Append("  ").Append(Loc.F("card.level", level)).Append('\n');
                }
            }

            return sb.ToString().TrimEnd();
        }

        private void QuitToMenu()
        {
            if (_ended)
            {
                return;
            }

            _ended = true;
            _services.Profile.CommitRun(_session.Summary(), queueForServer: false);
            Cleanup();
            _app.ShowMenu();
        }

        // ----- frame loop -----

        private void Update()
        {
            if (_ended)
            {
                return;
            }

            float realDt = Mathf.Min(Time.unscaledDeltaTime, 0.05f) * DebugSpeed;
            _assisted |= DebugImmortal || DebugAutoPick || DebugAutoMove || DebugSpeed != 1f;
            if (DebugImmortal)
            {
                _session.Heal(1f);
            }

            if (DebugAutoPick && _session.State == RunState.LevelUp)
            {
                _session.Choose(UnityEngine.Random.Range(0, _session.Choices.Count));
            }

            RunState state = _session.State;
            bool simulate = state == RunState.Playing || state == RunState.BossIntro;
            float dt = simulate && _ctx.Fx.HitStopLeft <= 0f ? realDt : 0f;

            if (simulate)
            {
                _ctx.Time += dt;
            }

            Vector2 input = _hud.Joystick.Read(state == RunState.Playing || state == RunState.BossIntro);
            if (DebugAutoMove)
            {
                float a = Time.unscaledTime * 0.8f;
                input = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            }

            if (input.sqrMagnitude > 0.01f)
            {
                HeroFacing = input;
            }

            _hero.Update(input, dt, realDt);
            _ctx.HeroPos = _hero.Position;

            if (dt > 0f)
            {
                _stopwatch.Restart();
                _session.Tick(dt);
                bool spawning = _session.State == RunState.Playing;
                _ctx.Enemies.Update(dt, spawning);
                _weapons.Update(dt);
                _ctx.Projectiles.Update(dt);
                _ctx.Pickups.Update(dt);
                AnnounceSwarm();
                _stopwatch.Stop();
                SimMilliseconds = Mathf.Lerp(SimMilliseconds, (float)_stopwatch.Elapsed.TotalMilliseconds, 0.05f);
            }
            else if (state == RunState.BossIntro)
            {
                _session.Tick(0f);
            }

            float fxDt = state == RunState.Paused || state == RunState.LevelUp ? 0f : realDt;
            _ctx.Fx.Update(realDt, state == RunState.Paused ? 0f : realDt);
            _ctx.Enemies.UpdateCorpses(fxDt);
            _stage.Focus = _hero.Position;
            _rig.Update(_hero.Position, input, _ctx.Fx.Trauma, realDt);
            UpdateHud(realDt);
            WatchFrameRate(state);

            if (_endTimer >= 0f)
            {
                _endTimer -= realDt;
                if (_endTimer <= 0f)
                {
                    Finish();
                }
            }
        }

        private void AnnounceSwarm()
        {
            bool swarm = _session.Waves.IsSwarm(_session.Time);
            if (swarm && !_swarmAnnounced)
            {
                _hud.ShowBanner(Loc.T("banner.swarm"), Palette.Fire);
                _ctx.Sound(SoundId.BossAlarm, 0.5f, 1.5f);
            }

            _swarmAnnounced = swarm;
        }

        /// <summary>Drops to the Low preset when the average frame rate stays under the target for a few seconds.</summary>
        private void WatchFrameRate(RunState state)
        {
            if (_stage.Low || state != RunState.Playing || DebugSpeed != 1f)
            {
                _governor.Reset();
                return;
            }

            if (_governor.Add(Time.unscaledDeltaTime))
            {
                _services.Settings.Current.LowQuality = true;
                _services.Settings.Save();
                _stage.SetQuality(true);
                _app.ShowToast(Loc.T("quality.lowered"), Palette.Gold);
            }
        }

        private void UpdateHud(float realDt)
        {
            _hud.SetBoss(_ctx.Enemies.BossDef, _ctx.Enemies.BossHp01);
            float hp01 = _session.Hp / _session.MaxHp;
            float low = hp01 < 0.3f && !_session.IsFinished ? (0.3f - hp01) / 0.3f : 0f;
            float pulse = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 6f);
            _hud.SetVignette(low * (0.35f + 0.45f * pulse));
            if (low > 0f && _session.State == RunState.Playing)
            {
                _heartbeat -= realDt;
                if (_heartbeat <= 0f)
                {
                    _heartbeat = Mathf.Lerp(1.1f, 0.55f, low);
                    _ctx.Feedback(SoundId.Hit, HapticStrength.Light, 0.5f, 0.4f);
                }
            }
        }

        private void Finish()
        {
            if (_ended)
            {
                return;
            }

            _ended = true;
            RunSummary summary = _session.Summary();
            summary.RunId = Guid.NewGuid().ToString("N");
            long previousBest = _services.Profile.Profile.BestScore;
            _services.Profile.CommitRun(summary, queueForServer: !_assisted);
            _ = _services.Sync.SyncAsync();
            long score = RunScoring.Score(summary);
            bool newBest = score > previousBest;
            Cleanup();
            _app.ShowResult(summary, score, _services.Profile.Profile.BestScore, newBest);
        }

        private void Cleanup()
        {
            _session.StateChanged -= OnStateChanged;
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (_stage != null && _stage.DrawGameplay == DrawWorld)
            {
                _stage.DrawGameplay = null;
            }

            if (_numbers != null)
            {
                Destroy(_numbers.gameObject);
            }

            if (_worldRoot != null)
            {
                Destroy(_worldRoot.gameObject);
            }
        }
    }
}
