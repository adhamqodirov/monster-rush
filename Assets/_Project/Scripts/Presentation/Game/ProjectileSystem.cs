using MonsterRush.Core;
using UnityEngine;

namespace MonsterRush.Presentation.Game
{
    /// <summary>Hero bolts (homing, piercing) and hostile shots (archer arrows, necromancer orbs) in one pooled struct array.</summary>
    public sealed class ProjectileSystem
    {
        private struct Projectile
        {
            public bool Alive, Hostile;
            public Vector2 Pos, Vel;
            public float Damage, Life, Speed;
            public int Pierce, Target;
            public int Hit0, Hit1, Hit2, Hit3;
            public SpriteRenderer Sr;
        }

        private const int Capacity = 200;
        private readonly Projectile[] _items = new Projectile[Capacity];
        private readonly RunContext _ctx;
        private readonly SpritePool _pool;
        private readonly int[] _candidates = new int[64];
        private int _cursor;

        public int Alive { get; private set; }

        public ProjectileSystem(RunContext ctx, Transform parent)
        {
            _ctx = ctx;
            _pool = new SpritePool(parent, "Projectile", 64);
        }

        private int Allocate()
        {
            for (int k = 0; k < Capacity; k++)
            {
                _cursor = (_cursor + 1) % Capacity;
                if (!_items[_cursor].Alive)
                {
                    return _cursor;
                }
            }

            return -1;
        }

        public void SpawnBolt(Vector2 pos, Vector2 dir, float speed, float damage, int pierce, int target)
        {
            int id = Allocate();
            if (id < 0)
            {
                return;
            }

            ref Projectile p = ref _items[id];
            p.Alive = true;
            p.Hostile = false;
            p.Pos = pos;
            p.Speed = speed;
            p.Vel = dir.normalized * speed;
            p.Damage = damage;
            p.Pierce = pierce;
            p.Target = target;
            p.Life = 2.6f;
            p.Hit0 = p.Hit1 = p.Hit2 = p.Hit3 = -1;
            p.Sr = _pool.Get(GameSprites.Bolt, 2000);
            p.Sr.transform.localScale = Vector3.one * 1.2f;
            p.Sr.transform.position = pos;
            Alive++;
        }

        public void SpawnHostile(Vector2 pos, Vector2 vel, float damage, Sprite sprite, float life)
        {
            int id = Allocate();
            if (id < 0)
            {
                return;
            }

            ref Projectile p = ref _items[id];
            p.Alive = true;
            p.Hostile = true;
            p.Pos = pos;
            p.Vel = vel;
            p.Speed = vel.magnitude;
            p.Damage = damage;
            p.Pierce = 0;
            p.Target = -1;
            p.Life = life;
            p.Sr = _pool.Get(sprite, 2000);
            p.Sr.transform.localScale = Vector3.one * (sprite == GameSprites.Orb ? 1.3f : 1.1f);
            p.Sr.transform.position = pos;
            p.Sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg);
            Alive++;
        }

        public void Update(float dt)
        {
            EnemySystem enemies = _ctx.Enemies;
            for (int i = 0; i < Capacity; i++)
            {
                ref Projectile p = ref _items[i];
                if (!p.Alive)
                {
                    continue;
                }

                p.Life -= dt;
                if (p.Life <= 0f || (p.Pos - _ctx.HeroPos).sqrMagnitude > 900f)
                {
                    Remove(i);
                    continue;
                }

                if (!p.Hostile)
                {
                    // Homing: steer toward the target, retargeting if it died.
                    if (p.Target < 0 || !enemies.Items[p.Target].Alive)
                    {
                        p.Target = enemies.Nearest(p.Pos, 9f);
                    }

                    if (p.Target >= 0)
                    {
                        Vector2 want = (enemies.Items[p.Target].Pos - p.Pos).normalized * p.Speed;
                        p.Vel = Vector2.Lerp(p.Vel, want, Mathf.Min(1f, 9f * dt));
                    }

                    p.Pos += p.Vel * dt;
                    Transform t = p.Sr.transform;
                    t.position = p.Pos;
                    t.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(p.Vel.y, p.Vel.x) * Mathf.Rad2Deg);
                    if (Random.value < 0.5f)
                    {
                        _ctx.Fx.Spark(p.Pos, new Color(1f, 0.9f, 0.4f, 0.8f), 0.18f, 0.25f);
                    }

                    int n = enemies.Hash.Query(p.Pos, 0.8f, _candidates);
                    for (int k = 0; k < n; k++)
                    {
                        int id = _candidates[k];
                        ref Enemy e = ref enemies.Items[id];
                        if (!e.Alive || id == p.Hit0 || id == p.Hit1 || id == p.Hit2 || id == p.Hit3)
                        {
                            continue;
                        }

                        float reach = e.Radius + 0.3f;
                        if ((e.Pos - p.Pos).sqrMagnitude > reach * reach)
                        {
                            continue;
                        }

                        DamageResult r = _ctx.RollDamage(p.Damage);
                        enemies.Hit(id, r.Amount, r.IsCrit, p.Pos - p.Vel.normalized, 4f);
                        p.Hit3 = p.Hit2;
                        p.Hit2 = p.Hit1;
                        p.Hit1 = p.Hit0;
                        p.Hit0 = id;
                        p.Pierce--;
                        if (p.Pierce < 0)
                        {
                            _ctx.Fx.Burst(p.Pos, 4, new Color(1f, 0.9f, 0.4f), 3f, 0.25f, 0.25f);
                            Remove(i);
                        }

                        break;
                    }
                }
                else
                {
                    p.Pos += p.Vel * dt;
                    p.Sr.transform.position = p.Pos;
                    float reach = RunContext.HeroRadius + 0.3f;
                    if ((p.Pos - _ctx.HeroPos).sqrMagnitude < reach * reach)
                    {
                        if (_ctx.Session.TryDamageHero(p.Damage))
                        {
                            _ctx.Fx.DamageNumber(_ctx.HeroPos, Mathf.RoundToInt(p.Damage), false, true);
                            _ctx.Fx.AddTrauma(0.3f);
                            _ctx.Fx.Burst(_ctx.HeroPos, 6, new Color(1f, 0.3f, 0.3f), 4f, 0.35f, 0.3f);
                            _ctx.Haptic(Infrastructure.SoundId.Hurt, Infrastructure.HapticStrength.Medium);
                        }

                        Remove(i);
                    }
                }
            }
        }

        private void Remove(int i)
        {
            ref Projectile p = ref _items[i];
            p.Alive = false;
            _pool.Release(p.Sr);
            p.Sr = null;
            Alive--;
        }

        public void Clear()
        {
            for (int i = 0; i < Capacity; i++)
            {
                if (_items[i].Alive)
                {
                    Remove(i);
                }
            }
        }
    }
}
