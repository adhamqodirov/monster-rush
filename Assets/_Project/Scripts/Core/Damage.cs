using System;

namespace MonsterRush.Core
{
    public readonly struct DamageResult
    {
        public DamageResult(float amount, bool isCrit)
        {
            Amount = amount;
            IsCrit = isCrit;
        }

        public float Amount { get; }
        public bool IsCrit { get; }
    }

    public static class DamageFormula
    {
        public const float CritMultiplier = 2f;

        /// <summary>Damage dealt to an enemy: base × (1 + might), doubled on a crit.</summary>
        public static DamageResult Outgoing(float baseDamage, float might, float critChance, IRandom rng)
        {
            float amount = baseDamage * (1f + Math.Max(-0.9f, might));
            bool crit = critChance > 0f && rng.NextFloat() < critChance;
            return new DamageResult(crit ? amount * CritMultiplier : amount, crit);
        }

        /// <summary>Damage taken by the hero: flat armor reduction, but a hit always deals at least 1.</summary>
        public static float Incoming(float rawDamage, float armor) => Math.Max(1f, rawDamage - Math.Max(0f, armor));
    }

    public static class XpCurve
    {
        /// <summary>XP needed to go from <paramref name="level"/> to the next one (level starts at 1).</summary>
        public static int XpToNext(int level)
        {
            if (level < 1)
            {
                level = 1;
            }

            int n = level - 1;
            return 5 + 4 * n + n * n / 2;
        }

        /// <summary>Total XP collected when just reaching <paramref name="level"/>.</summary>
        public static int TotalXpForLevel(int level)
        {
            int total = 0;
            for (int l = 1; l < level; l++)
            {
                total += XpToNext(l);
            }

            return total;
        }

        /// <summary>Highest level reachable with <paramref name="totalXp"/> collected.</summary>
        public static int LevelFromTotalXp(long totalXp)
        {
            int level = 1;
            long remaining = totalXp;
            while (remaining >= XpToNext(level))
            {
                remaining -= XpToNext(level);
                level++;
            }

            return level;
        }
    }
}
