using MonsterRush.Core;
using MonsterRush.Infrastructure;
using MonsterRush.Presentation.World;
using UnityEngine;

namespace MonsterRush.Presentation.Game
{
    /// <summary>Drives the four auto-weapons from the data in <see cref="ContentSet"/> and the levels the session owns.</summary>
    public sealed class WeaponSystem
    {
        private const int MaxAxes = 5;

        private readonly RunContext _ctx;
        private readonly Vector2[] _axePositions = new Vector2[MaxAxes];
        private readonly int[] _candidates = new int[96];
        private readonly int[] _struck = new int[8];
        private float _boltTimer, _arrowTimer, _lightningTimer, _auraTimer, _axeAngle, _auraRadius;
        private int _axeCount;

        public WeaponSystem(RunContext ctx)
        {
            _ctx = ctx;
        }

        private WeaponLevelDef Level(string id)
        {
            int level = _ctx.Session.GetLevel(id);
            if (level <= 0)
            {
                return null;
            }

            WeaponDef def = _ctx.Content.FindWeapon(id);
            return def.Levels[Mathf.Min(level, def.MaxLevel) - 1];
        }

        public void Update(float dt)
        {
            float cooldownScale = _ctx.Session.Stats.CooldownScale;
            UpdateBolt(dt, cooldownScale);
            UpdateArrow(dt, cooldownScale);
            UpdateAxes(dt);
            UpdateLightning(dt, cooldownScale);
            UpdateAura(dt, cooldownScale);
        }

        // ----- Magic Bolt -----

        private void UpdateBolt(float dt, float cooldownScale)
        {
            WeaponLevelDef w = Level("magic_bolt");
            if (w == null)
            {
                return;
            }

            _boltTimer -= dt;
            if (_boltTimer > 0f)
            {
                return;
            }

            Vector2 origin = _ctx.HeroPos + Vector2.up * 0.3f;
            int first = _ctx.Enemies.Nearest(origin, 12f);
            if (first < 0)
            {
                _boltTimer = 0.1f;
                return;
            }

            int targetCount = 0;
            _struck[targetCount++] = first;
            for (int i = 1; i < w.Count && targetCount < _struck.Length; i++)
            {
                int next = _ctx.Enemies.Nearest(origin, 12f, _struck, targetCount);
                if (next < 0)
                {
                    break;
                }

                _struck[targetCount++] = next;
            }

            for (int i = 0; i < w.Count; i++)
            {
                int target = _struck[i % targetCount];
                Vector2 dir = _ctx.Enemies.Items[target].Pos - origin;
                if (i >= targetCount)
                {
                    dir = Quaternion.Euler(0f, 0f, (i - targetCount + 1) * 14f * (i % 2 == 0 ? 1 : -1)) * dir;
                }

                _ctx.Projectiles.SpawnBolt(origin, dir, w.Speed, w.Damage, w.Pierce, target);
            }

            _ctx.Sound(SoundId.Shoot, 0.35f, 0.95f + Random.value * 0.15f);
            _ctx.WeaponFired?.Invoke(_ctx.Enemies.Items[first].Pos - origin);
            _boltTimer = w.Cooldown * cooldownScale;
        }

        // ----- Piercing Arrow -----

        private void UpdateArrow(float dt, float cooldownScale)
        {
            WeaponLevelDef w = Level("piercing_arrow");
            if (w == null)
            {
                return;
            }

            _arrowTimer -= dt;
            if (_arrowTimer > 0f)
            {
                return;
            }

            Vector2 origin = _ctx.HeroPos;
            int target = _ctx.Enemies.Nearest(origin, 11f);
            if (target < 0)
            {
                _arrowTimer = 0.1f;
                return;
            }

            Vector2 aim = _ctx.Enemies.Items[target].Pos - origin;
            for (int i = 0; i < w.Count; i++)
            {
                // A narrow fan centred on the target.
                float angle = (i - (w.Count - 1) * 0.5f) * 9f;
                Vector2 dir = Quaternion.Euler(0f, 0f, angle) * aim;
                _ctx.Projectiles.SpawnArrow(origin, dir, w.Speed, w.Damage, w.Pierce);
            }

            _ctx.Sound(SoundId.Shoot, 0.4f, 1.35f + Random.value * 0.15f);
            _ctx.WeaponFired?.Invoke(aim);
            _arrowTimer = w.Cooldown * cooldownScale;
        }

        // ----- Orbiting Axes -----

        private void UpdateAxes(float dt)
        {
            WeaponLevelDef w = Level("axes");
            _axeCount = w != null ? Mathf.Min(w.Count, MaxAxes) : 0;
            if (w == null)
            {
                return;
            }

            _axeAngle += w.Speed * dt;
            float radius = w.Area;
            EnemySystem enemies = _ctx.Enemies;
            for (int i = 0; i < _axeCount; i++)
            {
                float a = (_axeAngle + i * 360f / w.Count) * Mathf.Deg2Rad;
                Vector2 pos = _ctx.HeroPos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                _axePositions[i] = pos;

                int n = enemies.Hash.Query(pos, 1.4f, _candidates);
                for (int k = 0; k < n; k++)
                {
                    ref Enemy e = ref enemies.Items[_candidates[k]];
                    if (!e.Alive || e.AxeReady > _ctx.Time)
                    {
                        continue;
                    }

                    float reach = e.Radius + 0.55f;
                    if ((e.Pos - pos).sqrMagnitude > reach * reach)
                    {
                        continue;
                    }

                    e.AxeReady = _ctx.Time + Mathf.Max(0.25f, w.Cooldown);
                    DamageResult r = _ctx.RollDamage(w.Damage);
                    enemies.Hit(_candidates[k], r.Amount, r.IsCrit, _ctx.HeroPos, 5f);
                }
            }
        }

        // ----- Chain Lightning -----

        private void UpdateLightning(float dt, float cooldownScale)
        {
            WeaponLevelDef w = Level("lightning");
            if (w == null)
            {
                return;
            }

            _lightningTimer -= dt;
            if (_lightningTimer > 0f)
            {
                return;
            }

            EnemySystem enemies = _ctx.Enemies;
            bool struckAny = false;
            for (int s = 0; s < w.Count; s++)
            {
                int target = RandomVisibleEnemy();
                if (target < 0)
                {
                    break;
                }

                struckAny = true;
                int struckCount = 0;
                _struck[struckCount++] = target;
                Vector2 at = enemies.Items[target].Pos;
                Vector2 from = at + Vector2.up * 8f;
                float damage = w.Damage;
                _ctx.Fx.Beam(Stage.ToWorld(at, 9f), Stage.ToWorld(at, 0.3f), 0.42f, new Color(0.55f, 0.8f, 1f), 0.2f);
                _ctx.WeaponFired?.Invoke(at - _ctx.HeroPos);
                Zap(target, damage, from);
                for (int c = 0; c < w.Chains && struckCount < _struck.Length; c++)
                {
                    int next = enemies.Nearest(at, w.Area, _struck, struckCount);
                    if (next < 0)
                    {
                        break;
                    }

                    Vector2 nextPos = enemies.Items[next].Pos;
                    _ctx.Fx.Beam(Stage.ToWorld(at, 0.7f), Stage.ToWorld(nextPos, 0.7f), 0.26f, new Color(0.5f, 0.75f, 1f), 0.18f);
                    damage *= 0.85f;
                    _struck[struckCount++] = next;
                    Zap(next, damage, at);
                    at = nextPos;
                }
            }

            if (struckAny)
            {
                _ctx.Sound(SoundId.Zap, 0.5f, 0.9f + Random.value * 0.2f);
            }

            _lightningTimer = w.Cooldown * cooldownScale;
        }

        private void Zap(int id, float damage, Vector2 from)
        {
            DamageResult r = _ctx.RollDamage(damage);
            Vector2 pos = _ctx.Enemies.Items[id].Pos;
            _ctx.Fx.Burst(pos, 5, new Color(0.6f, 0.85f, 1f), 4f, 0.3f, 0.25f, true);
            _ctx.Enemies.Hit(id, r.Amount, r.IsCrit, from, 2f);
        }

        private int RandomVisibleEnemy()
        {
            EnemySystem enemies = _ctx.Enemies;
            int picked = -1;
            int seen = 0;
            for (int i = 0; i < EnemySystem.Capacity; i++)
            {
                ref Enemy e = ref enemies.Items[i];
                if (!e.Alive || !_ctx.IsVisible(e.Pos, -0.5f))
                {
                    continue;
                }

                seen++;
                if (Random.Range(0, seen) == 0)
                {
                    picked = i;
                }
            }

            return picked;
        }

        // ----- Holy Aura -----

        private void UpdateAura(float dt, float cooldownScale)
        {
            WeaponLevelDef w = Level("aura");
            _auraRadius = w != null ? w.Area : 0f;
            if (w == null)
            {
                return;
            }

            _auraTimer -= dt;
            if (_auraTimer > 0f)
            {
                return;
            }

            _auraTimer = w.Cooldown * cooldownScale;
            _ctx.Fx.Ring(_ctx.HeroPos, w.Area, 0.45f, new Color(1f, 0.95f, 0.55f, 0.8f));
            EnemySystem enemies = _ctx.Enemies;
            int n = enemies.Hash.Query(_ctx.HeroPos, w.Area + 1f, _candidates);
            bool any = false;
            for (int k = 0; k < n; k++)
            {
                ref Enemy e = ref enemies.Items[_candidates[k]];
                if (!e.Alive)
                {
                    continue;
                }

                float reach = w.Area + e.Radius;
                if ((e.Pos - _ctx.HeroPos).sqrMagnitude > reach * reach)
                {
                    continue;
                }

                any = true;
                DamageResult r = _ctx.RollDamage(w.Damage);
                enemies.Hit(_candidates[k], r.Amount, r.IsCrit, _ctx.HeroPos, 2.5f);
            }

            if (any)
            {
                _ctx.Sound(SoundId.Aura, 0.3f, 1f);
            }
        }

        public void Draw(WorldRenderer renderer)
        {
            VisualLibrary lib = _ctx.Library;
            float time = _ctx.Time;
            Quaternion face = _ctx.Camera.transform.rotation;
            for (int i = 0; i < _axeCount; i++)
            {
                var position = new Vector3(_axePositions[i].x, 0.8f, _axePositions[i].y);
                Quaternion spin = Quaternion.Euler(0f, _axeAngle * 4f, 0f) * Quaternion.Euler(90f, 0f, 0f);
                renderer.Add(lib.Axe, Matrix4x4.TRS(position, spin, Vector3.one), Color.white, new Vector4(0.35f, 0.22f, 0.06f, 0f), !_ctx.Stage.Low);
                renderer.AddFx(lib.Quad, lib.Glow, Matrix4x4.TRS(position, face, Vector3.one * 1.1f), new Color(1.8f, 1.1f, 0.35f, 0.45f));
            }

            if (_auraRadius > 0f)
            {
                var ground = new Vector3(_ctx.HeroPos.x, 0.04f, _ctx.HeroPos.y);
                float size = _auraRadius * 2f;
                renderer.AddFx(lib.FlatQuad, lib.Ring, Matrix4x4.TRS(ground, Quaternion.Euler(0f, time * 25f, 0f), Vector3.one * size * 1.05f), new Color(2f, 1.6f, 0.5f, 0.75f));
                renderer.AddFx(lib.FlatQuad, lib.Glow, Matrix4x4.TRS(ground, Quaternion.identity, Vector3.one * size * 1.35f), new Color(1.4f, 1.1f, 0.35f, 0.28f + Mathf.Sin(time * 5f) * 0.05f));
            }
        }

        public void Hide()
        {
            _axeCount = 0;
            _auraRadius = 0f;
        }
    }
}
