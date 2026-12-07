using MonsterRush.Core;
using MonsterRush.Presentation.World;
using UnityEngine;

namespace MonsterRush.Presentation.Game
{
    public enum ProjectileKind
    {
        Bolt,
        PiercingArrow,
        EnemyArrow,
        EnemyOrb
    }

    /// <summary>Hero bolts (homing) and piercing arrows (straight), plus hostile shots, in one struct array drawn instanced.</summary>
    public sealed class ProjectileSystem
    {
        private struct Projectile
        {
            public bool Alive, Hostile, Homing;
            public ProjectileKind Kind;
            public Vector2 Pos, Vel;
            public float Damage, Life, Speed;
            public int Pierce, Target;
            public int Hit0, Hit1, Hit2, Hit3;
        }

        private const int Capacity = 200;
        private readonly Projectile[] _items = new Projectile[Capacity];
        private readonly RunContext _ctx;
        private readonly int[] _candidates = new int[64];
        private int _cursor;

        public int Alive { get; private set; }

        public ProjectileSystem(RunContext ctx)
        {
            _ctx = ctx;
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
            p.Homing = true;
            p.Kind = ProjectileKind.Bolt;
            p.Pos = pos;
            p.Speed = speed;
            p.Vel = dir.normalized * speed;
            p.Damage = damage;
            p.Pierce = pierce;
            p.Target = target;
            p.Life = 2.6f;
            p.Hit0 = p.Hit1 = p.Hit2 = p.Hit3 = -1;
            Alive++;
        }

        /// <summary>A fast arrow that flies straight and passes through <paramref name="pierce"/> enemies.</summary>
        public void SpawnArrow(Vector2 pos, Vector2 dir, float speed, float damage, int pierce)
        {
            int id = Allocate();
            if (id < 0)
            {
                return;
            }

            ref Projectile p = ref _items[id];
            p.Alive = true;
            p.Hostile = false;
            p.Homing = false;
            p.Kind = ProjectileKind.PiercingArrow;
            p.Pos = pos;
            p.Speed = speed;
            p.Vel = dir.normalized * speed;
            p.Damage = damage;
            p.Pierce = pierce;
            p.Target = -1;
            p.Life = 1.1f;
            p.Hit0 = p.Hit1 = p.Hit2 = p.Hit3 = -1;
            Alive++;
        }

        public void SpawnHostile(Vector2 pos, Vector2 vel, float damage, ProjectileKind kind, float life)
        {
            int id = Allocate();
            if (id < 0)
            {
                return;
            }

            ref Projectile p = ref _items[id];
            p.Alive = true;
            p.Hostile = true;
            p.Homing = false;
            p.Kind = kind;
            p.Pos = pos;
            p.Vel = vel;
            p.Speed = vel.magnitude;
            p.Damage = damage;
            p.Pierce = 0;
            p.Target = -1;
            p.Life = life;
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
                    if (p.Homing && (p.Target < 0 || !enemies.Items[p.Target].Alive))
                    {
                        p.Target = enemies.Nearest(p.Pos, 9f);
                    }

                    if (p.Target >= 0)
                    {
                        Vector2 want = (enemies.Items[p.Target].Pos - p.Pos).normalized * p.Speed;
                        p.Vel = Vector2.Lerp(p.Vel, want, Mathf.Min(1f, 9f * dt));
                    }

                    p.Pos += p.Vel * dt;
                    if (p.Homing && Random.value < 0.4f)
                    {
                        _ctx.Fx.Spark(p.Pos, new Color(0.45f, 0.75f, 1f, 0.8f), 0.16f, 0.25f);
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
            Alive--;
        }

        public void Draw(WorldRenderer renderer)
        {
            VisualLibrary lib = _ctx.Library;
            Quaternion face = _ctx.Camera.transform.rotation;
            for (int i = 0; i < Capacity; i++)
            {
                ref Projectile p = ref _items[i];
                if (!p.Alive)
                {
                    continue;
                }

                var position = new Vector3(p.Pos.x, 0.85f, p.Pos.y);
                Quaternion heading = RunContext.Face(p.Vel);
                Model model;
                Color tint, glow;
                Vector4 emission;
                float glowSize, trail;
                switch (p.Kind)
                {
                    case ProjectileKind.Bolt:
                        model = lib.Bolt;
                        tint = new Color(0.6f, 0.85f, 1f);
                        emission = new Vector4(0.9f, 2.2f, 4.5f, 0f);
                        glow = new Color(0.35f, 0.9f, 2.4f, 0.8f);
                        glowSize = 0.85f;
                        trail = 1.1f;
                        break;
                    case ProjectileKind.PiercingArrow:
                        model = lib.Arrow;
                        tint = new Color(1f, 0.9f, 0.6f);
                        emission = new Vector4(1.6f, 1.1f, 0.35f, 0f);
                        glow = new Color(1.8f, 1.2f, 0.35f, 0.55f);
                        glowSize = 0.5f;
                        trail = 1.6f;
                        break;
                    case ProjectileKind.EnemyArrow:
                        model = lib.Arrow;
                        tint = new Color(1f, 0.45f, 0.35f);
                        emission = new Vector4(1.8f, 0.25f, 0.1f, 0f);
                        glow = new Color(2.2f, 0.3f, 0.15f, 0.8f);
                        glowSize = 0.65f;
                        trail = 0.8f;
                        break;
                    default:
                        model = lib.Orb;
                        tint = new Color(0.85f, 0.4f, 1f);
                        emission = new Vector4(2.2f, 0.35f, 3f, 0f);
                        glow = new Color(1.6f, 0.3f, 2.4f, 0.8f);
                        glowSize = 1f;
                        trail = 0f;
                        break;
                }

                renderer.Add(model, Matrix4x4.TRS(position, heading, Vector3.one), tint, emission);
                renderer.AddFx(lib.Quad, lib.Glow, Matrix4x4.TRS(position, face, Vector3.one * glowSize), glow);
                if (trail > 0f)
                {
                    Vector3 back = heading * Vector3.back;
                    renderer.AddFx(lib.Trail, lib.Streak, Matrix4x4.TRS(position + back * (trail * 0.5f), heading, new Vector3(0.28f, 1f, trail)), glow);
                }
            }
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
