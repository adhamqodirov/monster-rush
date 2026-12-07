using System.Collections.Generic;
using System.Linq;
using MonsterRush.Core;
using NUnit.Framework;

namespace MonsterRush.Tests.EditMode
{
    public class StatSheetTests
    {
        [Test]
        public void FlatPercentAndMultiplier_StackInOrder()
        {
            var s = new StatSheet();
            s.SetBase(StatKind.MaxHp, 100f);
            s.Add(new StatModifier("a", StatKind.MaxHp, ModifierKind.Flat, 20f));
            s.Add(new StatModifier("b", StatKind.MaxHp, ModifierKind.PercentAdd, 0.10f));
            s.Add(new StatModifier("c", StatKind.MaxHp, ModifierKind.PercentAdd, 0.20f));
            s.Add(new StatModifier("d", StatKind.MaxHp, ModifierKind.Multiply, 1.5f));
            // (100 + 20) * (1 + 0.1 + 0.2) * 1.5
            Assert.AreEqual(234f, s.Get(StatKind.MaxHp), 0.001f);
        }

        [Test]
        public void Set_ReplacesTheModifierOfTheSameSource()
        {
            var s = new StatSheet();
            s.Set(new StatModifier("passive:might", StatKind.Might, ModifierKind.Flat, 0.1f));
            s.Set(new StatModifier("passive:might", StatKind.Might, ModifierKind.Flat, 0.2f));
            Assert.AreEqual(0.2f, s.Get(StatKind.Might), 0.0001f);
        }

        [Test]
        public void RemoveSource_DropsOnlyThatSource()
        {
            var s = new StatSheet();
            s.Add(new StatModifier("x", StatKind.Armor, ModifierKind.Flat, 2f));
            s.Add(new StatModifier("y", StatKind.Armor, ModifierKind.Flat, 3f));
            s.RemoveSource("x");
            Assert.AreEqual(3f, s.Get(StatKind.Armor), 0.0001f);
        }

        [Test]
        public void Haste_ShortensCooldowns()
        {
            var s = new StatSheet();
            s.Add(new StatModifier("h", StatKind.Haste, ModifierKind.Flat, 0.5f));
            Assert.AreEqual(1f / 1.5f, s.CooldownScale, 0.0001f);
        }
    }

    public class DamageAndXpTests
    {
        [Test]
        public void Outgoing_AppliesMight_AndNeverCritsAtZeroChance()
        {
            var rng = new XorShiftRandom(1);
            for (int i = 0; i < 100; i++)
            {
                DamageResult r = DamageFormula.Outgoing(10f, 0.5f, 0f, rng);
                Assert.AreEqual(15f, r.Amount, 0.001f);
                Assert.IsFalse(r.IsCrit);
            }
        }

        [Test]
        public void Outgoing_AlwaysCritsAtFullChance_AndDoubles()
        {
            DamageResult r = DamageFormula.Outgoing(10f, 0f, 1f, new XorShiftRandom(2));
            Assert.IsTrue(r.IsCrit);
            Assert.AreEqual(20f, r.Amount, 0.001f);
        }

        [Test]
        public void Outgoing_CritRateMatchesChance()
        {
            var rng = new XorShiftRandom(7);
            int crits = 0;
            for (int i = 0; i < 20000; i++)
            {
                crits += DamageFormula.Outgoing(1f, 0f, 0.25f, rng).IsCrit ? 1 : 0;
            }

            Assert.AreEqual(5000, crits, 300);
        }

        [TestCase(10f, 0f, 10f)]
        [TestCase(10f, 4f, 6f)]
        [TestCase(10f, 50f, 1f)]
        public void Incoming_SubtractsArmor_WithMinimumOne(float raw, float armor, float expected) =>
            Assert.AreEqual(expected, DamageFormula.Incoming(raw, armor), 0.001f);

        [Test]
        public void XpCurve_IsIncreasing_AndConsistentWithLevelLookup()
        {
            int previous = 0;
            for (int level = 1; level <= 40; level++)
            {
                int need = XpCurve.XpToNext(level);
                Assert.Greater(need, previous);
                previous = need;
                int total = XpCurve.TotalXpForLevel(level);
                Assert.AreEqual(level, XpCurve.LevelFromTotalXp(total));
                if (level > 1)
                {
                    Assert.AreEqual(level - 1, XpCurve.LevelFromTotalXp(total - 1));
                }
            }
        }

        [Test]
        public void XpCurve_FirstLevelNeedsFiveXp() => Assert.AreEqual(5, XpCurve.XpToNext(1));
    }

    public class UpgradeRollerTests
    {
        private static readonly ContentSet Content = DefaultContent.Create();

        [Test]
        public void Roll_ReturnsThreeDistinctCards()
        {
            var cards = UpgradeRoller.Roll(Content, new Dictionary<string, int>(), 3, new XorShiftRandom(3));
            Assert.AreEqual(3, cards.Count);
            Assert.AreEqual(3, cards.Select(c => c.Id).Distinct().Count());
        }

        [Test]
        public void Roll_ExcludesMaxedItems()
        {
            var owned = Content.Weapons.ToDictionary(w => w.Id, w => w.MaxLevel);
            for (int seed = 0; seed < 50; seed++)
            {
                var cards = UpgradeRoller.Roll(Content, owned, 3, new XorShiftRandom(seed));
                Assert.IsFalse(cards.Any(c => c.Kind == UpgradeKind.Weapon));
            }
        }

        [Test]
        public void Roll_NewItemsAreExcludedWhenSlotsAreFull()
        {
            var owned = new Dictionary<string, int> { ["magic_bolt"] = 1, ["axes"] = 1, ["lightning"] = 1, ["aura"] = 1 };
            for (int seed = 0; seed < 50; seed++)
            {
                foreach (UpgradeChoice c in UpgradeRoller.Roll(Content, owned, 3, new XorShiftRandom(seed)))
                {
                    if (c.Kind == UpgradeKind.Weapon)
                    {
                        Assert.Greater(c.NewLevel, 1);
                    }
                }
            }
        }

        [Test]
        public void Roll_FallsBackToHealAndGold_WhenEverythingIsMaxed()
        {
            var owned = new Dictionary<string, int>();
            foreach (WeaponDef w in Content.Weapons) owned[w.Id] = w.MaxLevel;
            foreach (PassiveDef p in Content.Passives) owned[p.Id] = p.MaxLevel;
            var cards = UpgradeRoller.Roll(Content, owned, 3, new XorShiftRandom(1));
            CollectionAssert.AreEquivalent(new[] { UpgradeKind.Heal, UpgradeKind.Gold }, cards.Select(c => c.Kind));
        }

        [Test]
        public void Roll_IsDeterministicForASeed()
        {
            var a = UpgradeRoller.Roll(Content, new Dictionary<string, int>(), 3, new XorShiftRandom(99)).Select(c => c.Id);
            var b = UpgradeRoller.Roll(Content, new Dictionary<string, int>(), 3, new XorShiftRandom(99)).Select(c => c.Id);
            CollectionAssert.AreEqual(a, b);
        }
    }

    public class WaveDirectorTests
    {
        private static readonly ContentSet Content = DefaultContent.Create();

        [Test]
        public void DefaultContent_IsConsistent() => Assert.IsTrue(DefaultContent.IsConsistent(Content));

        [Test]
        public void SpawnRate_GrowsOverTime()
        {
            var d = new WaveDirector(Content);
            Assert.Less(d.Evaluate(0f).SpawnPerSec, d.Evaluate(200f).SpawnPerSec);
            Assert.Less(d.Evaluate(200f).SpawnPerSec, d.Evaluate(580f).SpawnPerSec);
            Assert.Less(d.Evaluate(0f).HpMult, d.Evaluate(580f).HpMult);
        }

        [Test]
        public void Swarm_RunsInWindowsEveryInterval()
        {
            var d = new WaveDirector(Content);
            Assert.IsFalse(d.IsSwarm(10f));
            Assert.IsTrue(d.IsSwarm(Content.SwarmFirstSec + 1f));
            Assert.IsFalse(d.IsSwarm(Content.SwarmFirstSec + Content.SwarmDurationSec + 1f));
            Assert.IsTrue(d.IsSwarm(Content.SwarmFirstSec + Content.SwarmIntervalSec + 1f));
            Assert.Greater(d.Evaluate(Content.SwarmFirstSec + 1f).SpawnPerSec, d.Evaluate(Content.SwarmFirstSec + 20f).SpawnPerSec);
        }

        [Test]
        public void SpawnCount_AccumulatesFractionsAndRespectsTheCap()
        {
            var d = new WaveDirector(Content);
            int total = 0;
            for (int i = 0; i < 600; i++)
            {
                total += d.SpawnCount(1f, 1f / 60f, 0);
            }

            // ~10 s at about 1 enemy/s early on.
            Assert.That(total, Is.InRange(8, 20));
            Assert.AreEqual(0, d.SpawnCount(100f, 1f, Content.MaxAliveEnemies));
            Assert.LessOrEqual(d.SpawnCount(500f, 5f, Content.MaxAliveEnemies - 3), 3);
        }

        [Test]
        public void PickEnemy_EarlyGameOnlyProducesSlimes()
        {
            var d = new WaveDirector(Content);
            var rng = new XorShiftRandom(5);
            for (int i = 0; i < 200; i++)
            {
                Assert.AreEqual(DefaultContent.Slime, d.PickEnemy(10f, rng));
            }
        }

        [Test]
        public void PickEnemy_NeverReturnsABossAndCoversTheMix()
        {
            var d = new WaveDirector(Content);
            var rng = new XorShiftRandom(11);
            var seen = new HashSet<int>();
            for (int i = 0; i < 2000; i++)
            {
                int e = d.PickEnemy(400f, rng);
                Assert.IsFalse(Content.Enemies[e].IsBoss);
                seen.Add(e);
            }

            Assert.GreaterOrEqual(seen.Count, 5);
        }

        [Test]
        public void BossDue_FiresOnceAtEachBossTime()
        {
            var d = new WaveDirector(Content);
            Assert.AreEqual(-1, d.BossDue(100f, 101f));
            Assert.AreEqual(0, d.BossDue(299.99f, 300.01f));
            Assert.AreEqual(-1, d.BossDue(300.01f, 301f));
            Assert.AreEqual(1, d.BossDue(539f, 541f));
        }
    }

    public class RunValidatorTests
    {
        private static readonly ContentSet Content = DefaultContent.Create();

        private static RunSummary Good() => new RunSummary { DurationSeconds = 300f, Kills = 900, Level = 14, Gold = 120, BossesKilled = 1, Victory = false };

        [Test]
        public void ReasonableRun_IsAccepted() => Assert.IsTrue(RunValidator.Validate(Good(), Content).Ok);

        [Test]
        public void FullVictory_IsAccepted()
        {
            var s = new RunSummary { DurationSeconds = 600f, Kills = 2800, Level = 30, Gold = 400, BossesKilled = 2, Victory = true };
            Assert.IsTrue(RunValidator.Validate(s, Content).Ok, RunValidator.Validate(s, Content).Reason);
        }

        [TestCase("too_long")]
        [TestCase("too_many_kills")]
        [TestCase("level_unreachable")]
        [TestCase("gold_too_high")]
        [TestCase("victory_too_early")]
        [TestCase("too_many_bosses")]
        [TestCase("negative_values")]
        public void CheatedRuns_AreRejectedWithAReason(string reason)
        {
            RunSummary s = Good();
            switch (reason)
            {
                case "too_long": s.DurationSeconds = 900f; break;
                case "too_many_kills": s.Kills = 50000; break;
                case "level_unreachable": s.Level = 99; break;
                case "gold_too_high": s.Gold = 999999; break;
                case "victory_too_early": s.Victory = true; s.DurationSeconds = 60f; s.Kills = 50; s.Level = 3; s.Gold = 0; s.BossesKilled = 0; break;
                case "too_many_bosses": s.BossesKilled = 5; break;
                case "negative_values": s.Kills = -1; break;
            }

            ValidationResult r = RunValidator.Validate(s, Content);
            Assert.IsFalse(r.Ok);
            Assert.AreEqual(reason, r.Reason);
        }

        [Test]
        public void NullSummary_IsRejected() => Assert.AreEqual("missing_summary", RunValidator.Validate(null, Content).Reason);

        [Test]
        public void Score_IsSecondsTimesThousandPlusKills() =>
            Assert.AreEqual(300_000L + 900, RunScoring.Score(Good()));
    }

    public class MetaProfileTests
    {
        private static readonly ContentSet Content = DefaultContent.Create();

        [Test]
        public void Cost_RisesWithLevel()
        {
            ShopUpgradeDef def = Content.Shop[0];
            for (int level = 0; level < def.MaxLevel - 1; level++)
            {
                Assert.Less(MetaRules.Cost(def, level), MetaRules.Cost(def, level + 1));
            }
        }

        [Test]
        public void TryBuy_SpendsGold_AndLevelsUp()
        {
            var p = new MetaProfile { Gold = 1000 };
            int cost = MetaRules.Cost(Content.Shop[0], 0);
            Assert.AreEqual(BuyResult.Bought, p.TryBuy(Content, Content.Shop[0].Id));
            Assert.AreEqual(1000 - cost, p.Gold);
            Assert.AreEqual(1, p.GetLevel(Content.Shop[0].Id));
        }

        [Test]
        public void TryBuy_RejectsUnknownBrokeAndMaxed()
        {
            var p = new MetaProfile { Gold = 0 };
            Assert.AreEqual(BuyResult.UnknownUpgrade, p.TryBuy(Content, "nope"));
            Assert.AreEqual(BuyResult.NotEnoughGold, p.TryBuy(Content, Content.Shop[0].Id));
            p.Gold = 100000;
            p.SetLevel(Content.Shop[0].Id, Content.Shop[0].MaxLevel);
            Assert.AreEqual(BuyResult.MaxLevel, p.TryBuy(Content, Content.Shop[0].Id));
        }

        [Test]
        public void ApplyTo_AddsShopBonusesToStats()
        {
            var p = new MetaProfile();
            p.SetLevel("max_hp", 3);
            var stats = new StatSheet();
            p.ApplyTo(stats, Content);
            Assert.AreEqual(100f + 36f, stats.Get(StatKind.MaxHp), 0.001f);
        }
    }

    public class RandomTests
    {
        [Test]
        public void XorShift_IsDeterministic_AndInRange()
        {
            var a = new XorShiftRandom(42);
            var b = new XorShiftRandom(42);
            for (int i = 0; i < 1000; i++)
            {
                float x = a.NextFloat();
                Assert.AreEqual(x, b.NextFloat());
                Assert.That(x, Is.GreaterThanOrEqualTo(0f).And.LessThan(1f));
                Assert.That(a.NextInt(7), Is.InRange(0, 6));
                b.NextInt(7);
            }
        }
    }
}
