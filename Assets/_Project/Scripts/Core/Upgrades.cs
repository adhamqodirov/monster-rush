using System.Collections.Generic;

namespace MonsterRush.Core
{
    public enum UpgradeKind
    {
        Weapon,
        Passive,
        Heal,
        Gold
    }

    /// <summary>One level-up card.</summary>
    public readonly struct UpgradeChoice
    {
        public UpgradeChoice(UpgradeKind kind, string id, int newLevel)
        {
            Kind = kind;
            Id = id;
            NewLevel = newLevel;
        }

        public UpgradeKind Kind { get; }
        public string Id { get; }

        /// <summary>Level after taking the card (1 = new item); 0 for Heal/Gold.</summary>
        public int NewLevel { get; }
    }

    public static class UpgradeRoller
    {
        public const int MaxWeapons = 4;
        public const int MaxPassives = 5;

        /// <summary>
        /// Rolls up to <paramref name="count"/> distinct cards. Maxed items are excluded, new items are excluded once the
        /// slots are full. When fewer than <paramref name="count"/> upgrades remain, Heal and Gold fallbacks fill the rest.
        /// </summary>
        public static List<UpgradeChoice> Roll(ContentSet content, IReadOnlyDictionary<string, int> owned, int count, IRandom rng)
        {
            var candidates = new List<UpgradeChoice>();
            int weaponsOwned = 0, passivesOwned = 0;
            foreach (WeaponDef w in content.Weapons)
            {
                if (owned.TryGetValue(w.Id, out int lv) && lv > 0)
                {
                    weaponsOwned++;
                }
            }

            foreach (PassiveDef p in content.Passives)
            {
                if (owned.TryGetValue(p.Id, out int lv) && lv > 0)
                {
                    passivesOwned++;
                }
            }

            foreach (WeaponDef w in content.Weapons)
            {
                owned.TryGetValue(w.Id, out int lv);
                if (lv >= w.MaxLevel || (lv == 0 && weaponsOwned >= MaxWeapons))
                {
                    continue;
                }

                candidates.Add(new UpgradeChoice(UpgradeKind.Weapon, w.Id, lv + 1));
            }

            foreach (PassiveDef p in content.Passives)
            {
                owned.TryGetValue(p.Id, out int lv);
                if (lv >= p.MaxLevel || (lv == 0 && passivesOwned >= MaxPassives))
                {
                    continue;
                }

                candidates.Add(new UpgradeChoice(UpgradeKind.Passive, p.Id, lv + 1));
            }

            var result = new List<UpgradeChoice>(count);
            while (result.Count < count && candidates.Count > 0)
            {
                int i = rng.NextInt(candidates.Count);
                result.Add(candidates[i]);
                candidates.RemoveAt(i);
            }

            if (result.Count < count)
            {
                result.Add(new UpgradeChoice(UpgradeKind.Heal, "heal", 0));
            }

            if (result.Count < count)
            {
                result.Add(new UpgradeChoice(UpgradeKind.Gold, "gold", 0));
            }

            return result;
        }
    }
}
