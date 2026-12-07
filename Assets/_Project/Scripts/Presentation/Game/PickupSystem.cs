using MonsterRush.Application;
using MonsterRush.Core;
using MonsterRush.Infrastructure;
using MonsterRush.Presentation.World;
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
    /// a new gem merges into the nearest existing one so a long run never stalls on thousands of objects.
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
        }

        public const int Capacity = 360;
        private readonly Pickup[] _items = new Pickup[Capacity];
        private readonly RunContext _ctx;
        private int _cursor;

        public int Alive { get; private set; }

        public PickupSystem(RunContext ctx)
        {
            _ctx = ctx;
        }

        /// <summary>Read access for the minimap.</summary>
        public bool TryGet(int slot, out Vector2 pos, out PickupType type, out int value)
        {
            pos = _items[slot].Pos;
            type = _items[slot].Type;
            value = _items[slot].Value;
            return _items[slot].Alive;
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
            Alive++;
        }

        public void Draw(WorldRenderer renderer)
        {
            VisualLibrary lib = _ctx.Library;
            float time = _ctx.Time;
            Quaternion face = _ctx.Camera.transform.rotation;
            for (int i = 0; i < Capacity; i++)
            {
                ref Pickup p = ref _items[i];
                if (!p.Alive || !_ctx.IsVisible(p.Pos, 1f))
                {
                    continue;
                }

                float bob = Mathf.Sin(time * 3.5f + p.Phase) * 0.07f;
                Quaternion spin = Quaternion.Euler(0f, time * 150f + p.Phase * 57f, 0f);
                var position = new Vector3(p.Pos.x, 0.32f + bob, p.Pos.y);
                Model model = lib.Gem;
                Color tint = Color.white;
                Vector4 emission = Vector4.zero;
                Color glow;
                float scale = 1f, glowSize = 0.7f;
                switch (p.Type)
                {
                    case PickupType.Gem:
                        // Three tiers by colour: blue, green, magenta.
                        if (p.Value >= 8)
                        {
                            tint = new Color(1f, 0.45f, 0.95f);
                            emission = new Vector4(2.2f, 0.25f, 1.8f, 0f);
                            glow = new Color(2f, 0.3f, 1.7f, 0.7f);
                            scale = p.Value >= 100 ? 2.4f : 1.45f;
                        }
                        else if (p.Value >= 3)
                        {
                            tint = new Color(0.45f, 1f, 0.55f);
                            emission = new Vector4(0.2f, 1.8f, 0.35f, 0f);
                            glow = new Color(0.3f, 1.9f, 0.45f, 0.6f);
                            scale = 1.2f;
                        }
                        else
                        {
                            tint = new Color(0.45f, 0.75f, 1f);
                            emission = new Vector4(0.15f, 0.8f, 2.2f, 0f);
                            glow = new Color(0.2f, 0.8f, 2.2f, 0.55f);
                        }

                        glowSize *= scale;
                        break;
                    case PickupType.Coin:
                        bool chest = p.Value >= 10;
                        model = chest ? lib.Chest : lib.Coin;
                        emission = chest ? new Vector4(0.12f, 0.08f, 0.01f, 0f) : new Vector4(0.7f, 0.45f, 0.05f, 0f);
                        glow = new Color(2f, 1.4f, 0.25f, 0.55f);
                        glowSize = chest ? 1.6f : 0.65f;
                        if (chest)
                        {
                            spin = Quaternion.Euler(0f, 180f, 0f);
                            position.y = 0.05f + Mathf.Max(0f, bob);
                        }

                        break;
                    case PickupType.Potion:
                        model = lib.Potion;
                        emission = new Vector4(0.45f, 0.02f, 0.05f, 0f);
                        glow = new Color(2.2f, 0.25f, 0.35f, 0.8f);
                        glowSize = 1.2f;
                        position.y = 0.1f + bob;
                        break;
                    default:
                        model = lib.Magnet;
                        tint = new Color(1f, 0.3f, 0.25f);
                        emission = new Vector4(1.2f, 0.1f, 0.08f, 0f);
                        glow = new Color(0.5f, 1.1f, 2.4f, 0.85f);
                        glowSize = 1.3f;
                        break;
                }

                renderer.Add(model, Matrix4x4.TRS(position, spin, Vector3.one * scale), tint, emission);
                renderer.AddFx(lib.Quad, lib.Glow, Matrix4x4.TRS(position + Vector3.up * 0.1f, face, Vector3.one * glowSize), glow);
            }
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
            }
        }

        public void Update(float dt)
        {
            RunSession session = _ctx.Session;
            Vector2 hero = _ctx.HeroPos;
            float magnet = session.Stats.Get(StatKind.Magnet);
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
