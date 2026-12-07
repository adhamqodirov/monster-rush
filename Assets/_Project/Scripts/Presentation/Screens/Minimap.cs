using MonsterRush.Core;
using MonsterRush.Presentation.Game;
using MonsterRush.Presentation.UI;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterRush.Presentation.Screens
{
    /// <summary>
    /// Circular map fed straight from the simulation arrays (no second camera): pooled UI dots on a canvas of its own,
    /// refreshed ten times a second. Red dots are enemies, skulls are golems and bosses, tiny dots are gems and chests.
    /// </summary>
    public sealed class Minimap
    {
        public const float Diameter = 268f;

        private const float WorldRadius = 19f;
        private const float DotRadius = Diameter * 0.5f - 24f;
        private const float RefreshSeconds = 0.1f;

        private readonly RunContext _ctx;
        private readonly Image[] _enemies = new Image[EnemyDots];
        private readonly Image[] _loot = new Image[LootDots];
        private readonly Image[] _skulls = new Image[SkullIcons];
        private readonly RectTransform _arrow;
        private const int EnemyDots = 150, LootDots = 70, SkullIcons = 10;
        private float _clock;

        public Minimap(RectTransform parent, Vector2 position, RunContext ctx)
        {
            _ctx = ctx;
            RectTransform root = Ui.Rect("Minimap", parent);
            root.Place(new Vector2(0f, 0f), position, new Vector2(Diameter, Diameter), new Vector2(0f, 0f));
            root.gameObject.AddComponent<Canvas>(); // isolates the dot rebuilds from the rest of the HUD

            Image back = Ui.Image("Back", root, Sprites.Circle, Palette.Hex(0x1C2A18, 0.82f));
            back.type = Image.Type.Simple;
            back.rectTransform.Stretch(14f, 14f, 14f, 14f);

            for (int i = 0; i < LootDots; i++)
            {
                _loot[i] = Dot(root, "Loot", Sprites.Circle, 7f);
            }

            for (int i = 0; i < EnemyDots; i++)
            {
                _enemies[i] = Dot(root, "Enemy", Sprites.Circle, 11f);
                _enemies[i].color = Palette.Hex(0xFF4A3C);
            }

            for (int i = 0; i < SkullIcons; i++)
            {
                _skulls[i] = Dot(root, "Skull", Icons.Skull, 26f);
            }

            Image arrow = Ui.Image("Hero", root, Icons.Arrowhead, Color.white);
            _arrow = arrow.rectTransform;
            _arrow.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34f, 34f), new Vector2(0.5f, 0.5f));

            Image frame = Ui.Image("Frame", root, Fantasy.RoundFrame, Color.white);
            frame.rectTransform.Stretch();
        }

        private static Image Dot(RectTransform root, string name, Sprite sprite, float size)
        {
            Image dot = Ui.Image(name, root, sprite, Color.white);
            dot.type = Image.Type.Simple;
            dot.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size), new Vector2(0.5f, 0.5f));
            dot.enabled = false;
            return dot;
        }

        public void Update(float dt, Vector2 facing)
        {
            if (facing.sqrMagnitude > 0.01f)
            {
                _arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg - 90f);
            }

            _clock -= dt;
            if (_clock > 0f)
            {
                return;
            }

            _clock = RefreshSeconds;
            float scale = DotRadius / WorldRadius;
            Vector2 hero = _ctx.HeroPos;
            int dots = 0, skulls = 0, loot = 0;

            Enemy[] enemies = _ctx.Enemies.Items;
            for (int i = 0; i < enemies.Length; i++)
            {
                ref Enemy e = ref enemies[i];
                if (!e.Alive)
                {
                    continue;
                }

                Vector2 offset = (e.Pos - hero) * scale;
                bool elite = e.Behavior == EnemyBehavior.Tank;
                if (e.IsBoss || elite)
                {
                    if (skulls >= SkullIcons || (!e.IsBoss && offset.sqrMagnitude > DotRadius * DotRadius))
                    {
                        continue;
                    }

                    // Bosses stay pinned to the rim when far away.
                    Image skull = _skulls[skulls++];
                    Show(skull, Vector2.ClampMagnitude(offset, DotRadius));
                    skull.color = e.IsBoss ? Color.white : Palette.Hex(0xFFB066);
                    skull.rectTransform.sizeDelta = Vector2.one * (e.IsBoss ? 46f : 22f);
                }
                else if (dots < EnemyDots && offset.sqrMagnitude <= DotRadius * DotRadius)
                {
                    Show(_enemies[dots++], offset);
                }
            }

            for (int i = 0; i < PickupSystem.Capacity && loot < LootDots; i++)
            {
                if (!_ctx.Pickups.TryGet(i, out Vector2 pos, out PickupType type, out int value))
                {
                    continue;
                }

                Vector2 offset = (pos - hero) * scale;
                if (offset.sqrMagnitude > DotRadius * DotRadius)
                {
                    continue;
                }

                bool special = type == PickupType.Potion || type == PickupType.Magnet || (type == PickupType.Coin && value >= 10);
                Image dot = _loot[loot++];
                Show(dot, offset);
                dot.color = type == PickupType.Gem ? Palette.Hex(0x58C8FF) : type == PickupType.Potion ? Palette.Hex(0xFF8FC0) : Palette.Gold;
                dot.rectTransform.sizeDelta = Vector2.one * (special ? 13f : 6f);
            }

            Hide(_enemies, dots);
            Hide(_skulls, skulls);
            Hide(_loot, loot);
        }

        private static void Show(Image dot, Vector2 offset)
        {
            dot.rectTransform.anchoredPosition = offset;
            dot.enabled = true;
        }

        private static void Hide(Image[] dots, int from)
        {
            for (int i = from; i < dots.Length && dots[i].enabled; i++)
            {
                dots[i].enabled = false;
            }
        }
    }
}
