using System.Linq;

namespace MonsterRush.Core
{
    /// <summary>The shipped balance. An Editor script copies it into a ScriptableObject for rebalancing without code.</summary>
    public static class DefaultContent
    {
        public const int Slime = 0, Bat = 1, Golem = 2, Archer = 3, Charger = 4, BossSlime = 5, BossNecromancer = 6;

        public static ContentSet Create() => new ContentSet
        {
            Weapons = Weapons(),
            Passives = Passives(),
            Enemies = Enemies(),
            Waves = Waves(),
            Shop = Shop(),
            Heroes = Heroes()
        };

        public const string Wizard = "wizard", Knight = "knight", Ranger = "ranger";

        private static HeroDef H(string id, string weapon, float hp, float speed, float armor, float crit) => new HeroDef
        {
            Id = id, NameKey = "hero." + id, DescKey = "hero." + id + ".desc", StartingWeaponId = weapon,
            MaxHp = hp, MoveSpeed = speed, Armor = armor, CritChance = crit
        };

        private static HeroDef[] Heroes() => new[]
        {
            H(Wizard, "magic_bolt", 100f, 4.2f, 0f, 0.05f),
            H(Knight, "axes", 140f, 3.7f, 2f, 0.05f),
            H(Ranger, "piercing_arrow", 80f, 4.8f, 0f, 0.12f)
        };

        private static WeaponLevelDef L(float damage, float cooldown, int count, int pierce, float area, float speed, int chains = 0) =>
            new WeaponLevelDef { Damage = damage, Cooldown = cooldown, Count = count, Pierce = pierce, Area = area, Speed = speed, Chains = chains };

        private static WeaponDef[] Weapons() => new[]
        {
            new WeaponDef
            {
                Id = "magic_bolt", NameKey = "weapon.bolt", DescKey = "weapon.bolt.desc",
                Levels = new[]
                {
                    L(10, 1.00f, 1, 0, 0f, 9f), L(12, 0.90f, 2, 0, 0f, 9f), L(14, 0.85f, 2, 1, 0f, 10f),
                    L(17, 0.80f, 3, 1, 0f, 10f), L(21, 0.70f, 4, 2, 0f, 11f)
                }
            },
            new WeaponDef
            {
                Id = "axes", NameKey = "weapon.axes", DescKey = "weapon.axes.desc",
                Levels = new[]
                {
                    L(8, 0.5f, 2, 0, 1.6f, 160f), L(10, 0.5f, 2, 0, 1.7f, 175f), L(12, 0.45f, 3, 0, 1.8f, 185f),
                    L(14, 0.45f, 3, 0, 1.95f, 200f), L(18, 0.4f, 4, 0, 2.1f, 220f)
                }
            },
            new WeaponDef
            {
                Id = "lightning", NameKey = "weapon.lightning", DescKey = "weapon.lightning.desc",
                Levels = new[]
                {
                    L(14, 1.6f, 1, 0, 3f, 0f, 2), L(17, 1.5f, 1, 0, 3f, 0f, 3), L(20, 1.4f, 2, 0, 3.2f, 0f, 3),
                    L(24, 1.3f, 2, 0, 3.4f, 0f, 4), L(30, 1.1f, 3, 0, 3.6f, 0f, 5)
                }
            },
            new WeaponDef
            {
                Id = "aura", NameKey = "weapon.aura", DescKey = "weapon.aura.desc",
                Levels = new[]
                {
                    L(5, 1.0f, 1, 0, 1.6f, 0f), L(6, 0.9f, 1, 0, 1.8f, 0f), L(8, 0.8f, 1, 0, 2.0f, 0f),
                    L(10, 0.7f, 1, 0, 2.2f, 0f), L(13, 0.6f, 1, 0, 2.5f, 0f)
                }
            },
            new WeaponDef
            {
                Id = "piercing_arrow", NameKey = "weapon.arrow", DescKey = "weapon.arrow.desc",
                Levels = new[]
                {
                    L(11, 0.85f, 1, 2, 0f, 15f), L(13, 0.80f, 2, 2, 0f, 15f), L(16, 0.75f, 2, 3, 0f, 16f),
                    L(19, 0.70f, 3, 3, 0f, 16f), L(23, 0.60f, 3, 5, 0f, 17f)
                }
            }
        };

        private static PassiveDef P(string id, StatKind stat, ModifierKind kind, float perLevel) =>
            new PassiveDef { Id = id, NameKey = "passive." + id, DescKey = "passive." + id + ".desc", Stat = stat, Kind = kind, PerLevel = perLevel };

        private static PassiveDef[] Passives() => new[]
        {
            P("max_hp", StatKind.MaxHp, ModifierKind.PercentAdd, 0.12f),
            P("move_speed", StatKind.MoveSpeed, ModifierKind.PercentAdd, 0.07f),
            P("magnet", StatKind.Magnet, ModifierKind.PercentAdd, 0.3f),
            P("might", StatKind.Might, ModifierKind.Flat, 0.1f),
            P("haste", StatKind.Haste, ModifierKind.Flat, 0.08f)
        };

        private static EnemyDef E(string id, EnemyBehavior behavior, float hp, float speed, float damage, float radius, int tier, float gold, float resist) =>
            new EnemyDef { Id = id, Behavior = behavior, Hp = hp, Speed = speed, ContactDamage = damage, Radius = radius, XpTier = tier, GoldChance = gold, KnockbackResist = resist };

        private static EnemyDef[] Enemies() => new[]
        {
            E("slime", EnemyBehavior.Walker, 12, 1.6f, 6, 0.38f, 1, 0.03f, 0f),
            E("bat", EnemyBehavior.ZigZag, 6, 3.1f, 4, 0.30f, 1, 0.02f, 0f),
            E("golem", EnemyBehavior.Tank, 70, 0.95f, 14, 0.62f, 2, 0.12f, 0.8f),
            E("archer", EnemyBehavior.Archer, 14, 1.4f, 5, 0.36f, 2, 0.08f, 0.2f),
            E("charger", EnemyBehavior.Charger, 28, 1.8f, 12, 0.5f, 2, 0.10f, 0.4f),
            E("boss_slime", EnemyBehavior.BossSlime, 1200, 1.3f, 20, 1.5f, 3, 1f, 0.95f),
            E("boss_necromancer", EnemyBehavior.BossNecromancer, 2600, 1.1f, 20, 0.9f, 3, 1f, 0.95f)
        };

        private static WaveEntry W(float start, float rate, float hp, float dmg, params float[] weights) =>
            new WaveEntry { StartSec = start, SpawnPerSec = rate, HpMult = hp, DamageMult = dmg, Weights = weights };

        //                       start  rate  hp   dmg   slime bat golem archer charger boss boss
        // At most 150 enemies are alive (mobile 3D budget): late-game pressure comes from tougher enemies rather than more.
        private static WaveEntry[] Waves() => new[]
        {
            W(0, 0.9f, 1.0f, 1.0f, 1f, 0f, 0f, 0f, 0f, 0f, 0f),
            W(30, 1.5f, 1.1f, 1.0f, 1f, 0.4f, 0f, 0f, 0f, 0f, 0f),
            W(60, 2.1f, 1.35f, 1.05f, 1f, 0.6f, 0.1f, 0f, 0f, 0f, 0f),
            W(120, 2.7f, 1.8f, 1.1f, 1f, 0.6f, 0.2f, 0.25f, 0f, 0f, 0f),
            W(180, 3.2f, 2.3f, 1.2f, 1f, 0.6f, 0.3f, 0.3f, 0.15f, 0f, 0f),
            W(240, 3.7f, 2.9f, 1.3f, 0.9f, 0.6f, 0.4f, 0.35f, 0.25f, 0f, 0f),
            W(300, 3.0f, 3.4f, 1.4f, 0.8f, 0.5f, 0.4f, 0.35f, 0.3f, 0f, 0f),
            W(360, 4.0f, 4.0f, 1.5f, 0.8f, 0.6f, 0.5f, 0.4f, 0.35f, 0f, 0f),
            W(420, 4.4f, 4.7f, 1.6f, 0.7f, 0.6f, 0.55f, 0.45f, 0.4f, 0f, 0f),
            W(480, 4.8f, 5.5f, 1.75f, 0.7f, 0.6f, 0.6f, 0.5f, 0.45f, 0f, 0f),
            W(540, 5.2f, 6.4f, 1.9f, 0.6f, 0.6f, 0.6f, 0.5f, 0.5f, 0f, 0f)
        };

        private static ShopUpgradeDef S(string id, StatKind stat, ModifierKind kind, float perLevel, int cost) =>
            new ShopUpgradeDef { Id = id, NameKey = "shop." + id, Stat = stat, Kind = kind, PerLevel = perLevel, BaseCost = cost };

        private static ShopUpgradeDef[] Shop() => new[]
        {
            S("max_hp", StatKind.MaxHp, ModifierKind.Flat, 12f, 50),
            S("might", StatKind.Might, ModifierKind.Flat, 0.05f, 80),
            S("armor", StatKind.Armor, ModifierKind.Flat, 1f, 70),
            S("move_speed", StatKind.MoveSpeed, ModifierKind.PercentAdd, 0.04f, 60),
            S("regen", StatKind.Regen, ModifierKind.Flat, 0.25f, 90)
        };

        /// <summary>Sanity check used by tests: every wave has one weight per enemy.</summary>
        public static bool IsConsistent(ContentSet c) => c.Waves.All(w => w.Weights.Length == c.Enemies.Length);
    }
}
