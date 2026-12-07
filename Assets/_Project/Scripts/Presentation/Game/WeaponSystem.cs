using MonsterRush.Core;
using MonsterRush.Infrastructure;
using UnityEngine;

namespace MonsterRush.Presentation.Game
{
    /// <summary>Drives the four auto-weapons from the data in <see cref="ContentSet"/> and the levels the session owns.</summary>
    public sealed class WeaponSystem
    {
        private const int MaxAxes = 5;

        private readonly RunContext _ctx;
        private readonly SpriteRenderer[] _axes = new SpriteRenderer[MaxAxes];
        private readonly SpriteRenderer _auraSprite;
        private readonly int[] _candidates = new int[96];
        private readonly int[] _struck = new int[8];
        private float _boltTimer, _lightningTimer, _auraTimer, _axeAngle;

        public WeaponSystem(RunContext ctx, Transform parent)
        {
            _ctx = ctx;
            for (int i = 0; i < MaxAxes; i++)
            {
                SpriteRenderer sr = new GameObject("Axe").AddComponent<SpriteRenderer>();
                sr.transform.SetParent(parent, false);
                sr.sharedMaterial = GameSprites.Material;
                sr.sprite = GameSprites.Axe;
                sr.sortingOrder = 2500;
                sr.transform.localScale = Vector3.one * 1.3f;
                sr.gameObject.SetActive(false);
                _axes[i] = sr;
            }

            _auraSprite = new GameObject("Aura").AddComponent<SpriteRenderer>();
            _auraSprite.transform.SetParent(parent, false);
            _auraSprite.sharedMaterial = GameSprites.Material;
            _auraSprite.sprite = GameSprites.Ring;
            _auraSprite.sortingOrder = -9500;
            _auraSprite.color = new Color(1f, 0.95f, 0.6f, 0.35f);
            _auraSprite.gameObject.SetActive(false);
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
            _boltTimer = w.Cooldown * cooldownScale;
        }

        // ----- Orbiting Axes -----

        private void UpdateAxes(float dt)
        {
            WeaponLevelDef w = Level("axes");
            for (int i = 0; i < MaxAxes; i++)
            {
                _axes[i].gameObject.SetActive(w != null && i < w.Count);
            }

            if (w == null)
            {
                return;
            }

            _axeAngle += w.Speed * dt;
            float radius = w.Area;
            EnemySystem enemies = _ctx.Enemies;
            for (int i = 0; i < w.Count; i++)
            {
                float a = (_axeAngle + i * 360f / w.Count) * Mathf.Deg2Rad;
                Vector2 pos = _ctx.HeroPos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius + Vector2.up * 0.3f;
                Transform t = _axes[i].transform;
                t.position = pos;
                t.rotation = Quaternion.Euler(0f, 0f, _axeAngle * 3f);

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
                _ctx.Fx.Beam(from, at, 0.22f, new Color(0.7f, 0.9f, 1f, 1f), 0.18f);
                Zap(target, damage, from);
                for (int c = 0; c < w.Chains && struckCount < _struck.Length; c++)
                {
                    int next = enemies.Nearest(at, w.Area, _struck, struckCount);
                    if (next < 0)
                    {
                        break;
                    }

                    Vector2 nextPos = enemies.Items[next].Pos;
                    _ctx.Fx.Beam(at, nextPos, 0.14f, new Color(0.6f, 0.85f, 1f, 1f), 0.16f);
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
            _ctx.Fx.Burst(pos, 5, new Color(0.7f, 0.9f, 1f), 4f, 0.3f, 0.25f, GameSprites.Square);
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
                if (!e.Alive || Mathf.Abs(e.Pos.x - _ctx.HeroPos.x) > _ctx.CamHalfWidth || Mathf.Abs(e.Pos.y - _ctx.HeroPos.y) > _ctx.CamHalfHeight)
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
            _auraSprite.gameObject.SetActive(w != null);
            if (w == null)
            {
                return;
            }

            float diameter = w.Area * 2f;
            Transform t = _auraSprite.transform;
            t.position = _ctx.HeroPos;
            t.localScale = Vector3.one * (diameter / 4f);
            t.rotation = Quaternion.Euler(0f, 0f, _ctx.Time * 20f);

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

        public void Hide()
        {
            for (int i = 0; i < MaxAxes; i++)
            {
                _axes[i].gameObject.SetActive(false);
            }

            _auraSprite.gameObject.SetActive(false);
        }
    }
}
