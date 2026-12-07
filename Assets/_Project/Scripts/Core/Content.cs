using System;

namespace MonsterRush.Core
{
    // Plain, serializable data definitions. Unity stores them in a ScriptableObject (designers can rebalance without code);
    // the server uses DefaultContent directly. Public fields on purpose: Unity's serializer needs them.

    [Serializable]
    public sealed class WeaponLevelDef
    {
        public float Damage;
        public float Cooldown;
        public int Count;
        public int Pierce;
        public float Area;
        public float Speed;
        public int Chains;
    }

    [Serializable]
    public sealed class WeaponDef
    {
        public string Id;
        public string NameKey;
        public string DescKey;

        /// <summary>One entry per level (level 1 is index 0).</summary>
        public WeaponLevelDef[] Levels;

        public int MaxLevel => Levels.Length;
    }

    [Serializable]
    public sealed class PassiveDef
    {
        public string Id;
        public string NameKey;
        public string DescKey;
        public StatKind Stat;
        public ModifierKind Kind;

        /// <summary>Modifier value per level; the applied value is PerLevel × level.</summary>
        public float PerLevel;

        public int MaxLevel = 5;
    }

    public enum EnemyBehavior
    {
        Walker,
        ZigZag,
        Tank,
        Archer,
        Charger,
        BossSlime,
        BossNecromancer
    }

    [Serializable]
    public sealed class EnemyDef
    {
        public string Id;
        public EnemyBehavior Behavior;
        public float Hp;
        public float Speed;
        public float ContactDamage;
        public float Radius = 0.4f;

        /// <summary>Gem tier dropped: 1 small, 2 medium, 3 large.</summary>
        public int XpTier = 1;

        public float GoldChance = 0.04f;

        /// <summary>0 = full knockback, 1 = immune.</summary>
        public float KnockbackResist;

        public bool IsBoss => Behavior == EnemyBehavior.BossSlime || Behavior == EnemyBehavior.BossNecromancer;
    }

    [Serializable]
    public sealed class WaveEntry
    {
        public float StartSec;
        public float SpawnPerSec;
        public float HpMult = 1f;
        public float DamageMult = 1f;

        /// <summary>Spawn weights, one per enemy in <see cref="ContentSet.Enemies"/> (bosses never spawn from weights).</summary>
        public float[] Weights;
    }

    [Serializable]
    public sealed class ShopUpgradeDef
    {
        public string Id;
        public string NameKey;
        public StatKind Stat;
        public ModifierKind Kind;
        public float PerLevel;
        public int MaxLevel = 5;
        public int BaseCost = 50;
        public float CostGrowth = 1.8f;
    }

    /// <summary>A playable hero: base stats (before shop and passive modifiers) and the weapon the run starts with.</summary>
    [Serializable]
    public sealed class HeroDef
    {
        public string Id;
        public string NameKey;
        public string DescKey;
        public string StartingWeaponId;
        public float MaxHp = 100f;
        public float MoveSpeed = 4.2f;
        public float Armor;
        public float CritChance = 0.05f;

        public void ApplyTo(StatSheet stats)
        {
            stats.SetBase(StatKind.MaxHp, MaxHp);
            stats.SetBase(StatKind.MoveSpeed, MoveSpeed);
            stats.SetBase(StatKind.Armor, Armor);
            stats.SetBase(StatKind.CritChance, CritChance);
        }
    }

    [Serializable]
    public sealed class ContentSet
    {
        public float RunLengthSeconds = 600f;
        public int MaxAliveEnemies = 150;
        public float[] BossTimes = { 300f, 540f };
        public int[] BossEnemyIndex = { 5, 6 };

        public float SwarmFirstSec = 75f;
        public float SwarmIntervalSec = 90f;
        public float SwarmDurationSec = 12f;
        public float SwarmRateMultiplier = 2.5f;
        public int SwarmEnemyIndex = 1;

        public WeaponDef[] Weapons;
        public PassiveDef[] Passives;
        public EnemyDef[] Enemies;
        public WaveEntry[] Waves;
        public ShopUpgradeDef[] Shop;

        /// <summary>The first hero is the default.</summary>
        public HeroDef[] Heroes;

        public WeaponDef FindWeapon(string id) => Array.Find(Weapons, w => w.Id == id);

        public PassiveDef FindPassive(string id) => Array.Find(Passives, p => p.Id == id);

        public ShopUpgradeDef FindShop(string id) => Array.Find(Shop, s => s.Id == id);

        /// <summary>The hero with this id, or null when there is none.</summary>
        public HeroDef FindHero(string id) => Array.Find(Heroes, h => h.Id == id);

        /// <summary>Like <see cref="FindHero"/> but falls back to the default hero (empty or unknown ids, old saves).</summary>
        public HeroDef HeroOrDefault(string id) => FindHero(id) ?? Heroes[0];
    }
}
