using MonsterRush.Application;
using MonsterRush.Core;
using MonsterRush.Infrastructure;
using UnityEngine;

namespace MonsterRush.Presentation.Game
{
    public enum PickupType
    {
        Gem,
        Coin,
        Potion,
        Magnet
    }

    /// <summary>
    /// XP gems, gold, potions and magnets. Gems are attracted by the hero's magnet radius; when the pool is full
    /// a new gem merges into the nearest existing one so a long run never stalls on thousands of sprites.
    /// </summary>
    public sealed class PickupSystem
    {
        private struct Pickup
        {
            public bool Alive;
            public PickupType Type;
            public Vector2 Pos;
            public int Value;
            public bool Pulled;
            public float Speed, Phase;
            public SpriteRenderer Sr;
        }

        private const int Capacity = 360;
        private readonly Pickup[] _items = new Pickup[Capacity];
        private readonly RunContext _ctx;
        private readonly SpritePool _pool;
        private int _cursor;

        public int Alive { get; private set; }

        public PickupSystem(RunContext ctx, Transform parent)
        {
            _ctx = ctx;
            _pool = new SpritePool(parent, "Pickup", 96);
        }

        public void Drop(PickupType type, Vector2 pos, int value)
        {
            int slot = -1;
            for (int k = 0; k < Capacity; k++)
            {
                _cursor = (_cursor + 1) % Capacity;
                if (!_items[_cursor].Alive)
                {
                    slot = _cursor;
                    break;
                }
            }

            if (slot < 0)
            {
                if (type == PickupType.Gem || type == PickupType.Coin)
                {
                    MergeInto(type, pos, value);
                }

                return;
            }

            ref Pickup p = ref _items[slot];
            p.Alive = true;
            p.Type = type;
            p.Pos = pos;
            p.Value = value;
            p.Pulled = false;
            p.Speed = 0f;
            p.Phase = Random.value * 6.28f;
            Sprite sprite = type == PickupType.Gem ? GameSprites.Gem : type == PickupType.Coin ? GameSprites.Coin
                : type == PickupType.Potion ? GameSprites.Potion : GameSprites.Magnet;
            p.Sr = _pool.Get(sprite, -9000);
            Restyle(ref p);
            Alive++;
        }

        private static void Restyle(ref Pickup p)
        {
            float scale = 1f;
            Color color = Color.white;
            if (p.Type == PickupType.Gem)
            {
                if (p.Value >= 8)
                {
                    color = new Color(1f, 0.55f, 0.95f);
                    scale = 1.5f;
                }
                else if (p.Value >= 3)
                {
                    color = new Color(0.55f, 1f, 0.6f);
                    scale = 1.2f;
                }

                if (p.Value >= 100)
                {
                    scale = 2.4f;
                }
            }
            else if (p.Type == PickupType.Potion || p.Type == PickupType.Magnet)
            {
                scale = 1.3f;
            }

            p.Sr.color = color;
            p.Sr.transform.localScale = Vector3.one * scale;
            p.Sr.transform.position = p.Pos;
        }

        private void MergeInto(PickupType type, Vector2 pos, int value)
        {
            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < Capacity; i++)
            {
                if (_items[i].Alive && _items[i].Type == type)
                {
                    float d = (_items[i].Pos - pos).sqrMagnitude;
                    if (d < bestD)
                    {
                        bestD = d;
                        best = i;
                    }
                }
            }

            if (best >= 0)
            {
                _items[best].Value += value;
                Restyle(ref _items[best]);
            }
        }

        public void Update(float dt)
        {
            RunSession session = _ctx.Session;
            Vector2 hero = _ctx.HeroPos;
            float magnet = session.Stats.Get(StatKind.Magnet);
            float time = _ctx.Time;
            for (int i = 0; i < Capacity; i++)
            {
                ref Pickup p = ref _items[i];
                if (!p.Alive)
                {
                    continue;
                }

                Vector2 to = hero - p.Pos;
                float d2 = to.sqrMagnitude;
                bool attractable = p.Type == PickupType.Gem || p.Type == PickupType.Coin;
                if (attractable && (p.Pulled || d2 < magnet * magnet))
                {
                    p.Pulled = true;
                    p.Speed = Mathf.Min(22f, p.Speed + 38f * dt);
                    p.Pos += to.normalized * Mathf.Min(p.Speed * dt, Mathf.Sqrt(d2));
                }

                float bob = attractable && !p.Pulled ? Mathf.Sin(time * 4f + p.Phase) * 0.06f : 0f;
                p.Sr.transform.position = new Vector3(p.Pos.x, p.Pos.y + bob, 0f);

                if (p.Type == PickupType.Gem && !p.Pulled && Random.value < 0.01f)
                {
                    _ctx.Fx.Spark(p.Pos, new Color(0.8f, 1f, 1f, 0.9f), 0.14f, 0.35f);
                }

                float reach = p.Type == PickupType.Potion || p.Type == PickupType.Magnet ? 0.8f : 0.55f;
                if (d2 < reach * reach)
                {
                    Collect(i);
                }
            }
        }

        private void Collect(int i)
        {
            ref Pickup p = ref _items[i];
            switch (p.Type)
            {
                case PickupType.Gem:
                    _ctx.Sound(SoundId.Pickup, 0.35f, 0.9f + Mathf.Min(0.6f, p.Value * 0.05f));
                    _ctx.Fx.Burst(p.Pos, 3, new Color(0.6f, 0.9f, 1f), 2f, 0.25f, 0.2f);
                    _ctx.Session.AddXp(p.Value);
                    break;
                case PickupType.Coin:
                    _ctx.Sound(SoundId.Pickup, 0.45f, 1.5f);
                    _ctx.Fx.Burst(p.Pos, 3, new Color(1f, 0.85f, 0.3f), 2f, 0.25f, 0.2f);
                    _ctx.Session.AddGold(p.Value);
                    break;
                case PickupType.Potion:
                    _ctx.Sound(SoundId.Pickup, 0.8f, 0.7f);
                    _ctx.Session.Heal(0.25f);
                    _ctx.Fx.Burst(_ctx.HeroPos, 12, new Color(1f, 0.4f, 0.5f), 3f, 0.6f, 0.4f);
                    _ctx.Fx.DamageNumber(_ctx.HeroPos + Vector2.up * 0.4f, Mathf.RoundToInt(_ctx.Session.MaxHp * 0.25f), false);
                    break;
                case PickupType.Magnet:
                    _ctx.Sound(SoundId.LevelUp, 0.6f, 1.4f);
                    _ctx.Fx.Ring(_ctx.HeroPos, 4f, 0.5f, new Color(0.5f, 0.8f, 1f, 0.9f));
                    PullAll();
                    break;
            }

            p.Alive = false;
            _pool.Release(p.Sr);
            p.Sr = null;
            Alive--;
        }

        public void PullAll()
        {
            for (int i = 0; i < Capacity; i++)
            {
                if (_items[i].Alive)
                {
                    _items[i].Pulled = true;
                }
            }
        }
    }
}
