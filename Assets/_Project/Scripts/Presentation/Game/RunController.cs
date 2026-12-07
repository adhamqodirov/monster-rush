using System;
using System.Text;
using MonsterRush.Application;
using MonsterRush.Core;
using MonsterRush.Infrastructure;
using MonsterRush.Presentation.Screens;
using MonsterRush.Presentation.UI;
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
        private HeroView _hero;
        private GroundSystem _ground;
        private WeaponSystem _weapons;
        private RunHud _hud;
        private Camera _camera;
        private Transform _worldRoot;
        private Vector2 _cameraPos;
        private float _heartbeat;
        private float _endTimer = -1f;
        private bool _ended;
        private bool _swarmAnnounced;
        private float _levelUpDelay;

        /// <summary>Test hooks (set from Editor scripts): fast-forward factor and a scripted circular walk.</summary>
        public static float DebugSpeed = 1f;
        public static bool DebugAutoMove;

        public RunContext Context => _ctx;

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
            GameSprites.Build();

            _worldRoot = new GameObject("World").transform;
            _worldRoot.SetParent(transform, false);

            _camera = Camera.main;
            _camera.orthographic = true;
            _camera.backgroundColor = new Color(0.1f, 0.07f, 0.16f);
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            const float visibleWidth = 11f;
            _camera.orthographicSize = Mathf.Max(7f, visibleWidth * 0.5f / aspect);

            ContentSet content = _services.Content;
            _session = new RunSession(content, _services.Profile.Profile, new XorShiftRandom(Environment.TickCount));
            _ctx = new RunContext
            {
                Session = _session,
                Content = content,
                Rng = new XorShiftRandom(Environment.TickCount ^ 0x5bd1e995),
                World = _worldRoot,
                Camera = _camera,
                CamHalfHeight = _camera.orthographicSize,
                CamHalfWidth = _camera.orthographicSize * aspect,
                Feedback = _app.Feedback
            };
            _ctx.Fx = new FxSystem(_worldRoot);
            _ctx.Pickups = new PickupSystem(_ctx, _worldRoot);
            _ctx.Projectiles = new ProjectileSystem(_ctx, _worldRoot);
            _ctx.Enemies = new EnemySystem(_ctx, _worldRoot);
            _weapons = new WeaponSystem(_ctx, _worldRoot);
            _ground = new GroundSystem(_worldRoot);
            _hero = new HeroView(_ctx, _worldRoot);

            _session.HeroHurt += _ => { _hero.OnHurt(); };
            _session.BossDue += OnBossDue;
            _session.LeveledUp += OnLeveledUp;
            _session.StateChanged += OnStateChanged;

            _hud = _app.ShowScreen<RunHud>(h => h.Build(this, _session));
            _cameraPos = Vector2.zero;
            _gcAtStart = GC.CollectionCount(0);
            _camera.transform.position = new Vector3(0f, 0f, -10f);
            _ground.Update(Vector2.zero);
        }

        // ----- session events -----

        private void OnBossDue(int index)
        {
            _ctx.Enemies.SpawnBoss(index);
            _hud.ShowBanner(Loc.T("banner.boss"), Palette.Hit);
            _ctx.Feedback(SoundId.BossAlarm, HapticStrength.Heavy, 1f, 1f);
            _ctx.Fx.AddTrauma(0.5f);
        }

        private void OnLeveledUp(int level)
        {
            _ctx.Fx.Ring(_ctx.HeroPos, 4.5f, 0.6f, new Color(1f, 0.95f, 0.5f, 0.9f));
            _ctx.Fx.Burst(_ctx.HeroPos, 26, new Color(1f, 0.9f, 0.4f), 8f, 0.8f, 0.45f, GameSprites.Square);
            _ctx.Feedback(SoundId.LevelUp, HapticStrength.Medium, 1f, 1f);
            _levelUpDelay = Time.realtimeSinceStartup + 0.35f;
            TweenRunner.Delay(0.35f, OpenLevelUp, this);
        }

        private void OpenLevelUp()
        {
            if (_session.State != RunState.LevelUp || _ended)
            {
                return;
            }

            _app.OpenPopup<LevelUpPopup>(new Vector2(960f, 1400f), p =>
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
                _ctx.Fx.Burst(_ctx.HeroPos, 60, new Color(1f, 0.9f, 0.4f), 10f, 1.4f, 0.5f, GameSprites.Square);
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

            _ctx.Fx.Update(realDt, state == RunState.Paused ? 0f : realDt);
            _ground.Update(_hero.Position);
            UpdateCameraSize();
            UpdateCamera(realDt);
            UpdateHud(realDt);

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

        /// <summary>Shows a fixed 11-unit-wide slice of the world whatever the screen shape (rotation, foldables, editor resizing).</summary>
        private void UpdateCameraSize()
        {
            const float visibleWidth = 11f;
            float size = Mathf.Max(7f, visibleWidth * 0.5f / Mathf.Max(0.2f, _camera.aspect));
            _camera.orthographicSize = size;
            _ctx.CamHalfHeight = size;
            _ctx.CamHalfWidth = size * _camera.aspect;
        }

        private void UpdateCamera(float realDt)
        {
            Vector2 target = _hero.Position;
            _cameraPos = Vector2.Lerp(_cameraPos, target, 1f - Mathf.Exp(-9f * realDt));
            Vector2 shake = Vector2.zero;
            float trauma = _ctx.Fx.Trauma;
            if (trauma > 0f)
            {
                float power = trauma * trauma * 0.7f;
                float t = Time.unscaledTime * 38f;
                shake = new Vector2(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f * power;
            }

            Vector2 p = _cameraPos + shake;
            _camera.transform.position = new Vector3(p.x, p.y, -10f);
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
            _services.Profile.CommitRun(summary, queueForServer: true);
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
            if (_worldRoot != null)
            {
                Destroy(_worldRoot.gameObject);
            }
        }
    }
}
