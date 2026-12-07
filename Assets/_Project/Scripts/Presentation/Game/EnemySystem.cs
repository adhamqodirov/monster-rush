using MonsterRush.Application;
using MonsterRush.Core;
using MonsterRush.Infrastructure;
using UnityEngine;

namespace MonsterRush.Presentation.Game
{
    public struct Enemy
    {
        public bool Alive;
        public int Def;
        public EnemyBehavior Behavior;
        public Vector2 Pos, Dir, Knock;
        public float Hp, MaxHp, Radius, Speed, Damage;
        public float Flash;
        public float Timer, Timer2;
        public int State;
        public float Phase;
        public float AxeReady;
        public bool IsBoss;
        public int BossIndex;
        public bool Split;
        public Vector2 JumpFrom, JumpTo;
        public float BaseScale;
        public SpriteRenderer Sr;
    }

    /// <summary>
    /// All enemies live in one struct array and are advanced in a single loop (no Rigidbody, no per-enemy MonoBehaviour).
    /// Separation, hit queries and contact damage use the spatial hash; views are pooled SpriteRenderers.
    /// </summary>
    public sealed class EnemySystem
    {
        public const int Capacity = 480;
        public static readonly int[] XpByTier = { 0, 1, 3, 8 };

        public readonly Enemy[] Items = new Enemy[Capacity];
        public readonly SpatialHash Hash = new SpatialHash(Capacity, 1.6f);

        private readonly RunContext _ctx;
        private readonly SpritePool _pool;
        private readonly int[] _free = new int[Capacity];
        private int _freeCount;
        private readonly int[] _neighbours = new int[96];
        private int _frame;
        private float _spawnClock;

        public int Alive { get; private set; }
        public int BossIndex { get; private set; } = -1;
        public float BossHp01 => BossIndex >= 0 && Items[BossIndex].Alive ? Items[BossIndex].Hp / Items[BossIndex].MaxHp : 0f;
        public int BossDef => BossIndex >= 0 ? Items[BossIndex].Def : -1;

        public EnemySystem(RunContext ctx, Transform parent)
        {
            _ctx = ctx;
            _pool = new SpritePool(parent, "Enemy", 160);
            for (int i = 0; i < Capacity; i++)
            {
                _free[i] = Capacity - 1 - i;
            }

            _freeCount = Capacity;
        }

        private Sprite SpriteFor(int def)
        {
            switch (def)
            {
                case DefaultContent.Slime: return GameSprites.Slime;
                case DefaultContent.Bat: return GameSprites.Bat;
                case DefaultContent.Golem: return GameSprites.Golem;
                case DefaultContent.Archer: return GameSprites.Archer;
                case DefaultContent.Charger: return GameSprites.Charger;
                case DefaultContent.BossSlime: return GameSprites.Slime;
                default: return GameSprites.Necromancer;
            }
        }

        // ----- spawning -----

        public int Spawn(int def, Vector2 pos, float hpMult, float damageMult)
        {
            if (_freeCount == 0)
            {
                return -1;
            }

            EnemyDef d = _ctx.Content.Enemies[def];
            int id = _free[--_freeCount];
            ref Enemy e = ref Items[id];
            e.Alive = true;
            e.Def = def;
            e.Behavior = d.Behavior;
            e.Pos = pos;
            e.Dir = Vector2.down;
            e.Knock = Vector2.zero;
            e.MaxHp = e.Hp = d.Hp * hpMult;
            e.Radius = d.Radius;
            e.Speed = d.Speed;
            e.Damage = d.ContactDamage * damageMult;
            e.Flash = 0f;
            e.Timer = d.Behavior == EnemyBehavior.Archer ? 1f + Random.value : 3f + Random.value * 2f;
            e.Timer2 = 2f;
            e.State = 0;
            e.Phase = Random.value * 6.28f;
            e.AxeReady = 0f;
            e.IsBoss = d.IsBoss;
            e.BossIndex = d.Behavior == EnemyBehavior.BossSlime ? 0 : d.Behavior == EnemyBehavior.BossNecromancer ? 1 : -1;
            e.Split = false;
            e.BaseScale = d.Radius * 2.5f;
            e.Sr = _pool.Get(SpriteFor(def), 0);
            e.Sr.color = d.Behavior == EnemyBehavior.BossSlime ? new Color(0.75f, 1f, 0.55f) : Color.white;
            e.Sr.transform.position = pos;
            e.Sr.transform.localScale = Vector3.one * e.BaseScale;
            Alive++;
            if (e.IsBoss)
            {
                BossIndex = id;
            }

            return id;
        }

        public void SpawnBoss(int bossNumber)
        {
            float angle = Random.value * Mathf.PI * 2f;
            Vector2 pos = _ctx.HeroPos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * _ctx.SpawnRadius;
            WaveState w = _ctx.Session.Waves.Evaluate(_ctx.Session.Time);
            Spawn(_ctx.Content.BossEnemyIndex[bossNumber], pos, 1f + 0.25f * bossNumber, w.DamageMult);
        }

        private Vector2 RingPoint(float extra = 0f)
        {
            float angle = Random.value * Mathf.PI * 2f;
            return _ctx.HeroPos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (_ctx.SpawnRadius + extra);
        }

        private void SpawnWave(float dt)
        {
            RunSession s = _ctx.Session;
            int count = s.Waves.SpawnCount(s.Time, dt, Alive);
            if (count == 0)
            {
                return;
            }

            WaveState w = s.Waves.Evaluate(s.Time);
            for (int i = 0; i < count; i++)
            {
                int def = s.Waves.PickEnemy(s.Time, _ctx.Rng);
                Vector2 pos = RingPoint(Random.value * 2f);
                if (Spawn(def, pos, w.HpMult, w.DamageMult) < 0)
                {
                    break;
                }
            }
        }

        /// <summary>Spawns a ring of weak enemies around a point (boss splits and summons) outside the wave cap.</summary>
        public void SpawnAround(int def, Vector2 center, int count, float radius)
        {
            WaveState w = _ctx.Session.Waves.Evaluate(_ctx.Session.Time);
            for (int i = 0; i < count; i++)
            {
                float a = (i + Random.value * 0.5f) / count * Mathf.PI * 2f;
                Spawn(def, center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, w.HpMult * 0.8f, w.DamageMult);
            }
        }

        // ----- update -----

        public void Update(float dt, bool spawning)
        {
            _frame++;
            Vector2 hero = _ctx.HeroPos;
            float time = _ctx.Time;

            if (spawning)
            {
                SpawnWave(dt);
            }

            Hash.Clear();
            for (int i = 0; i < Capacity; i++)
            {
                if (Items[i].Alive)
                {
                    Hash.Insert(i, Items[i].Pos);
                }
            }

            for (int i = 0; i < Capacity; i++)
            {
                ref Enemy e = ref Items[i];
                if (!e.Alive)
                {
                    continue;
                }

                Vector2 toHero = hero - e.Pos;
                float dist = toHero.magnitude;
                Vector2 dir = dist > 0.001f ? toHero / dist : Vector2.down;

                if (dist > 34f && !e.IsBoss)
                {
                    e.Pos = RingPoint();
                    continue;
                }

                Vector2 move = Vector2.zero;
                float flashTint = 0f;
                bool harmless = false;
                float yOffset = 0f;

                switch (e.Behavior)
                {
                    case EnemyBehavior.Walker:
                    case EnemyBehavior.Tank:
                        move = dist > e.Radius + RunContext.HeroRadius * 0.6f ? dir * e.Speed : Vector2.zero;
                        break;
                    case EnemyBehavior.ZigZag:
                        {
                            Vector2 side = new Vector2(-dir.y, dir.x);
                            move = (dir + side * Mathf.Sin(time * 5f + e.Phase) * 0.9f).normalized * e.Speed;
                            break;
                        }

                    case EnemyBehavior.Archer:
                        {
                            if (dist > 6.5f)
                            {
                                move = dir * e.Speed;
                            }
                            else if (dist < 4.2f)
                            {
                                move = -dir * e.Speed * 0.8f;
                            }

                            e.Timer -= dt;
                            if (e.Timer <= 0f && dist < 11f)
                            {
                                e.Timer = 2.2f;
                                _ctx.Projectiles.SpawnHostile(e.Pos, dir * 6.5f, e.Damage, GameSprites.Arrow, 3f);
                            }

                            break;
                        }

                    case EnemyBehavior.Charger:
                        UpdateCharger(ref e, dt, dir, dist, ref move, ref flashTint);
                        break;
                    case EnemyBehavior.BossSlime:
                        UpdateBossSlime(ref e, dt, dir, dist, ref move, ref harmless, ref yOffset);
                        break;
                    case EnemyBehavior.BossNecromancer:
                        UpdateNecromancer(ref e, dt, dir, dist, ref move);
                        break;
                }

                // Separation from neighbours, on alternating frames to halve the cost.
                if (((i + _frame) & 1) == 0 && !e.IsBoss)
                {
                    int n = Hash.Query(e.Pos, e.Radius * 1.4f, _neighbours);
                    Vector2 push = Vector2.zero;
                    for (int k = 0; k < n; k++)
                    {
                        int j = _neighbours[k];
                        if (j == i)
                        {
                            continue;
                        }

                        Vector2 delta = e.Pos - Items[j].Pos;
                        float d2 = delta.sqrMagnitude;
                        float min = (e.Radius + Items[j].Radius) * 0.9f;
                        if (d2 < min * min && d2 > 0.0001f)
                        {
                            float d = Mathf.Sqrt(d2);
                            push += delta / d * (min - d);
                        }
                    }

                    e.Pos += push * Mathf.Min(1f, 12f * dt * 2f);
                }

                e.Pos += (move + e.Knock) * dt;
                e.Knock *= Mathf.Max(0f, 1f - 9f * dt);

                if (!harmless && dist < e.Radius + RunContext.HeroRadius)
                {
                    if (_ctx.Session.TryDamageHero(e.Damage))
                    {
                        OnHeroHurt(e.Damage, e.Pos);
                    }
                }

                // View.
                Transform t = e.Sr.transform;
                float bob = 1f + Mathf.Sin(time * 11f + e.Phase) * 0.07f;
                t.position = new Vector3(e.Pos.x, e.Pos.y + yOffset, 0f);
                t.localScale = new Vector3(e.BaseScale / bob, e.BaseScale * bob, 1f);
                if (Mathf.Abs(move.x) > 0.05f)
                {
                    e.Sr.flipX = move.x < 0f;
                }

                e.Sr.sortingOrder = -Mathf.RoundToInt(e.Pos.y * 10f);
                if (e.Flash > 0f)
                {
                    e.Flash -= dt;
                    e.Sr.color = Color.Lerp(BaseColor(e), new Color(1f, 0.25f, 0.25f), 0.85f * Mathf.Clamp01(e.Flash / 0.12f));
                }
                else if (flashTint > 0f)
                {
                    e.Sr.color = Color.Lerp(BaseColor(e), new Color(1f, 0.2f, 0.2f), flashTint);
                }
                else
                {
                    e.Sr.color = BaseColor(e);
                }
            }
        }

        private static Color BaseColor(in Enemy e) =>
            e.Behavior == EnemyBehavior.BossSlime ? new Color(0.75f, 1f, 0.55f) : Color.white;

        private void OnHeroHurt(float damage, Vector2 from)
        {
            _ctx.Fx.DamageNumber(_ctx.HeroPos, Mathf.RoundToInt(Mathf.Max(1f, damage - _ctx.Session.Stats.Get(StatKind.Armor))), false, true);
            _ctx.Fx.AddTrauma(0.35f);
            _ctx.Fx.Burst(_ctx.HeroPos, 8, new Color(1f, 0.3f, 0.3f), 4f, 0.4f, 0.35f);
            _ctx.Haptic(SoundId.Hurt, HapticStrength.Medium);
        }

        private void UpdateCharger(ref Enemy e, float dt, Vector2 dir, float dist, ref Vector2 move, ref float flashTint)
        {
            switch (e.State)
            {
                case 0:
                    move = dist > e.Radius + 0.2f ? dir * e.Speed : Vector2.zero;
                    e.Timer -= dt;
                    if (e.Timer <= 0f && dist < 8f)
                    {
                        e.State = 1;
                        e.Timer = 0.7f;
                        e.Dir = dir;
                    }

                    break;
                case 1:
                    flashTint = 0.5f + 0.5f * Mathf.Sin(_ctx.Time * 30f);
                    e.Timer -= dt;
                    if (e.Timer <= 0f)
                    {
                        e.State = 2;
                        e.Timer = 0.55f;
                    }

                    break;
                case 2:
                    move = e.Dir * e.Speed * 5.2f;
                    e.Timer -= dt;
                    if (e.Timer <= 0f)
                    {
                        e.State = 3;
                        e.Timer = 0.9f;
                    }

                    break;
                default:
                    e.Timer -= dt;
                    if (e.Timer <= 0f)
                    {
                        e.State = 0;
                        e.Timer = 2.5f + Random.value * 1.5f;
                    }

                    break;
            }
        }

        private void UpdateBossSlime(ref Enemy e, float dt, Vector2 dir, float dist, ref Vector2 move, ref bool harmless, ref float yOffset)
        {
            if (e.State == 0)
            {
                move = dist > 2f ? dir * e.Speed : Vector2.zero;
                e.Timer -= dt;
                if (e.Timer <= 0f)
                {
                    e.State = 1;
                    e.Timer = 0f;
                    e.JumpFrom = e.Pos;
                    e.JumpTo = _ctx.HeroPos;
                    _ctx.Fx.Ring(e.JumpTo, 3.2f, 0.95f, new Color(1f, 0.3f, 0.3f, 0.8f), true);
                }
            }
            else
            {
                const float Duration = 0.95f;
                e.Timer += dt;
                float k = Mathf.Clamp01(e.Timer / Duration);
                e.Pos = Vector2.Lerp(e.JumpFrom, e.JumpTo, k);
                yOffset = Mathf.Sin(k * Mathf.PI) * 3.2f;
                harmless = true;
                if (k >= 1f)
                {
                    e.State = 0;
                    e.Timer = 4.5f;
                    _ctx.Fx.AddTrauma(0.7f);
                    _ctx.Fx.Ring(e.Pos, 3.2f, 0.35f, new Color(1f, 0.9f, 0.6f, 0.9f));
                    _ctx.Fx.Burst(e.Pos, 18, new Color(0.7f, 1f, 0.5f), 7f, 0.6f, 0.6f);
                    _ctx.Sound(SoundId.Hit, 1f, 0.5f);
                    if ((_ctx.HeroPos - e.Pos).sqrMagnitude < 3.2f * 3.2f && _ctx.Session.TryDamageHero(e.Damage * 1.2f))
                    {
                        OnHeroHurt(e.Damage, e.Pos);
                    }

                    SpawnAround(DefaultContent.Slime, e.Pos, 3, 1.6f);
                }
            }

            if (!e.Split && e.Hp < e.MaxHp * 0.5f)
            {
                e.Split = true;
                SpawnAround(DefaultContent.Slime, e.Pos, 6, 2f);
                _ctx.Fx.Ring(e.Pos, 4f, 0.4f, new Color(0.7f, 1f, 0.5f, 0.8f));
            }
        }

        private void UpdateNecromancer(ref Enemy e, float dt, Vector2 dir, float dist, ref Vector2 move)
        {
            if (dist > 7.5f)
            {
                move = dir * e.Speed;
            }
            else if (dist < 5f)
            {
                move = -dir * e.Speed;
            }

            e.Timer -= dt;
            if (e.Timer <= 0f)
            {
                e.Timer = 7f;
                SpawnAround(_ctx.Rng.NextInt(2) == 0 ? DefaultContent.Slime : DefaultContent.Bat, e.Pos, 5, 1.4f);
                _ctx.Fx.Ring(e.Pos, 3f, 0.5f, new Color(0.7f, 0.3f, 1f, 0.9f));
                _ctx.Sound(SoundId.BossAlarm, 0.5f, 1.3f);
            }

            e.Timer2 -= dt;
            if (e.Timer2 <= 0f)
            {
                e.Timer2 = e.Hp < e.MaxHp * 0.5f ? 1.7f : 2.6f;
                int n = 10;
                float offset = _ctx.Time * 0.7f;
                for (int i = 0; i < n; i++)
                {
                    float a = offset + i * Mathf.PI * 2f / n;
                    _ctx.Projectiles.SpawnHostile(e.Pos, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 4.2f, e.Damage * 0.6f, GameSprites.Orb, 6f);
                }
            }
        }

        // ----- damage & death -----

        /// <summary>Applies damage, knockback and feedback. Returns true when the enemy died.</summary>
        public bool Hit(int id, float amount, bool crit, Vector2 from, float knockback)
        {
            ref Enemy e = ref Items[id];
            if (!e.Alive)
            {
                return false;
            }

            e.Hp -= amount;
            e.Flash = 0.12f;
            EnemyDef def = _ctx.Content.Enemies[e.Def];
            Vector2 away = e.Pos - from;
            if (away.sqrMagnitude < 0.0001f)
            {
                away = Vector2.up;
            }

            e.Knock += away.normalized * knockback * (1f - def.KnockbackResist);
            _ctx.Fx.DamageNumber(e.Pos + Vector2.up * e.Radius, Mathf.Max(1, Mathf.RoundToInt(amount)), crit);
            _ctx.Sound(SoundId.Hit, e.IsBoss ? 0.9f : 0.45f, 0.9f + Random.value * 0.3f);
            if (e.IsBoss)
            {
                _ctx.Fx.HitStop(0.035f);
                _ctx.Fx.AddTrauma(0.1f);
            }
            else if (crit)
            {
                _ctx.Fx.AddTrauma(0.08f);
            }

            if (e.Hp <= 0f)
            {
                Kill(id);
                return true;
            }

            return false;
        }

        private void Kill(int id)
        {
            ref Enemy e = ref Items[id];
            EnemyDef def = _ctx.Content.Enemies[e.Def];
            int bossNumber = -1;
            Color puff = e.Behavior == EnemyBehavior.ZigZag ? new Color(0.7f, 0.4f, 1f) : e.Behavior == EnemyBehavior.Charger ? new Color(1f, 0.4f, 0.3f)
                : e.Behavior == EnemyBehavior.Tank || e.Behavior == EnemyBehavior.Archer ? new Color(0.85f, 0.85f, 0.9f) : new Color(0.5f, 1f, 0.6f);
            _ctx.Fx.Burst(e.Pos, e.IsBoss ? 40 : 9, puff, e.IsBoss ? 9f : 4.5f, e.IsBoss ? 0.9f : 0.45f, e.IsBoss ? 0.9f : 0.4f);
            _ctx.Sound(SoundId.EnemyDie, e.IsBoss ? 1f : 0.5f, e.IsBoss ? 0.6f : 0.9f + Random.value * 0.3f);

            if (e.IsBoss)
            {
                _ctx.Fx.AddTrauma(1f);
                _ctx.Fx.HitStop(0.12f);
                _ctx.Fx.Ring(e.Pos, 7f, 0.6f, new Color(1f, 0.95f, 0.7f, 0.9f));
                _ctx.Pickups.Drop(PickupType.Gem, e.Pos, RunRules.BossXp);
                for (int i = 0; i < 6; i++)
                {
                    _ctx.Pickups.Drop(PickupType.Coin, e.Pos + Random.insideUnitCircle * 1.5f, RunRules.BossGold / 6);
                }

                if (e.BossIndex == 0)
                {
                    SpawnAround(DefaultContent.Slime, e.Pos, 8, 2f);
                }

                if (BossIndex == id)
                {
                    BossIndex = -1;
                }

                bossNumber = e.BossIndex;
            }
            else
            {
                _ctx.Pickups.Drop(PickupType.Gem, e.Pos, XpByTier[Mathf.Clamp(def.XpTier, 1, 3)]);
                if (Random.value < def.GoldChance)
                {
                    _ctx.Pickups.Drop(PickupType.Coin, e.Pos + Random.insideUnitCircle * 0.3f, def.XpTier);
                }

                float roll = Random.value;
                if (roll < 0.006f)
                {
                    _ctx.Pickups.Drop(PickupType.Potion, e.Pos, 1);
                }
                else if (roll < 0.011f)
                {
                    _ctx.Pickups.Drop(PickupType.Magnet, e.Pos, 1);
                }
            }

            // Release first: registering a boss kill can end the run, which clears every enemy (including this one).
            Release(id);
            _ctx.Session.RegisterKill();
            if (bossNumber >= 0)
            {
                _ctx.Session.RegisterBossKill(bossNumber);
            }
        }

        private void Release(int id)
        {
            ref Enemy e = ref Items[id];
            if (!e.Alive)
            {
                return;
            }

            e.Alive = false;
            _pool.Release(e.Sr);
            e.Sr = null;
            _free[_freeCount++] = id;
            Alive--;
        }

        /// <summary>Nearest living enemy to a point within range, ignoring ids in <paramref name="exclude"/> (or -1 if none).</summary>
        public int Nearest(Vector2 from, float range, int[] exclude = null, int excludeCount = 0)
        {
            int best = -1;
            float bestD = range * range;
            for (int i = 0; i < Capacity; i++)
            {
                if (!Items[i].Alive)
                {
                    continue;
                }

                bool skip = false;
                for (int k = 0; k < excludeCount; k++)
                {
                    if (exclude[k] == i)
                    {
                        skip = true;
                        break;
                    }
                }

                if (skip)
                {
                    continue;
                }

                float d = (Items[i].Pos - from).sqrMagnitude;
                if (d < bestD)
                {
                    bestD = d;
                    best = i;
                }
            }

            return best;
        }

        /// <summary>Kills everything quickly (used when the run is won so the field clears with a flourish).</summary>
        public void ClearAll()
        {
            for (int i = 0; i < Capacity; i++)
            {
                if (Items[i].Alive)
                {
                    _ctx.Fx.Burst(Items[i].Pos, 4, new Color(1f, 1f, 1f), 3f, 0.4f, 0.3f);
                    Release(i);
                }
            }

            BossIndex = -1;
        }
    }
}
