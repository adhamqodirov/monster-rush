using System;
using System.Collections.Generic;

namespace MonsterRush.Core
{
    [Serializable]
    public sealed class ShopLevelEntry
    {
        public string Id;
        public int Level;
    }

    public enum BuyResult
    {
        Bought,
        UnknownUpgrade,
        MaxLevel,
        NotEnoughGold
    }

    /// <summary>Permanent progression: gold and shop levels. The server owns the authoritative copy (Cloud Save).</summary>
    [Serializable]
    public sealed class MetaProfile
    {
        public int Gold;
        public List<ShopLevelEntry> Levels = new List<ShopLevelEntry>();

        /// <summary>Best leaderboard score so far (for the result screen).</summary>
        public long BestScore;

        public int GetLevel(string id)
        {
            foreach (ShopLevelEntry e in Levels)
            {
                if (e.Id == id)
                {
                    return e.Level;
                }
            }

            return 0;
        }

        public void SetLevel(string id, int level)
        {
            foreach (ShopLevelEntry e in Levels)
            {
                if (e.Id == id)
                {
                    e.Level = level;
                    return;
                }
            }

            Levels.Add(new ShopLevelEntry { Id = id, Level = level });
        }

        public BuyResult TryBuy(ContentSet content, string id)
        {
            ShopUpgradeDef def = content.FindShop(id);
            if (def == null)
            {
                return BuyResult.UnknownUpgrade;
            }

            int level = GetLevel(id);
            if (level >= def.MaxLevel)
            {
                return BuyResult.MaxLevel;
            }

            int cost = MetaRules.Cost(def, level);
            if (Gold < cost)
            {
                return BuyResult.NotEnoughGold;
            }

            Gold -= cost;
            SetLevel(id, level + 1);
            return BuyResult.Bought;
        }

        /// <summary>Adds the permanent shop bonuses to a fresh stat sheet.</summary>
        public void ApplyTo(StatSheet stats, ContentSet content)
        {
            foreach (ShopUpgradeDef def in content.Shop)
            {
                int level = GetLevel(def.Id);
                if (level > 0)
                {
                    stats.Set(new StatModifier("shop:" + def.Id, def.Stat, def.Kind, def.PerLevel * level));
                }
            }
        }
    }

    public static class MetaRules
    {
        /// <summary>Price of the next level (<paramref name="currentLevel"/> is the level already owned).</summary>
        public static int Cost(ShopUpgradeDef def, int currentLevel) =>
            (int)Math.Round(def.BaseCost * Math.Pow(def.CostGrowth, currentLevel));
    }
}
