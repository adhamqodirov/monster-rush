using System.Linq;
using MonsterRush.Application;
using MonsterRush.Core;
using NUnit.Framework;

namespace MonsterRush.Tests.EditMode
{
    public sealed class HeroTests
    {
        private static readonly ContentSet Content = DefaultContent.Create();

        private static RunSession Session(string hero, MetaProfile profile = null) =>
            new RunSession(Content, profile, new XorShiftRandom(1), hero);

        [Test]
        public void ThreeHeroes_HaveUniqueIdsAndRealStartingWeapons()
        {
            Assert.AreEqual(3, Content.Heroes.Length);
            Assert.AreEqual(3, Content.Heroes.Select(h => h.Id).Distinct().Count());
            foreach (HeroDef hero in Content.Heroes)
            {
                Assert.IsNotNull(Content.FindWeapon(hero.StartingWeaponId), hero.Id);
                Assert.Greater(hero.MaxHp, 0f);
                Assert.Greater(hero.MoveSpeed, 0f);
            }
        }

        [Test]
        public void EachHero_StartsWithOnlyItsOwnWeaponAtLevelOne()
        {
            foreach (HeroDef hero in Content.Heroes)
            {
                RunSession s = Session(hero.Id);
                Assert.AreEqual(1, s.GetLevel(hero.StartingWeaponId), hero.Id);
                Assert.AreEqual(1, s.Owned.Count, hero.Id);
            }
        }

        [Test]
        public void Knight_IsToughAndSlow_RangerIsFastAndFragile()
        {
            RunSession wizard = Session(DefaultContent.Wizard), knight = Session(DefaultContent.Knight), ranger = Session(DefaultContent.Ranger);
            Assert.Greater(knight.MaxHp, wizard.MaxHp);
            Assert.Greater(knight.Stats.Get(StatKind.Armor), wizard.Stats.Get(StatKind.Armor));
            Assert.Less(knight.Stats.Get(StatKind.MoveSpeed), wizard.Stats.Get(StatKind.MoveSpeed));
            Assert.Greater(ranger.Stats.Get(StatKind.MoveSpeed), wizard.Stats.Get(StatKind.MoveSpeed));
            Assert.Less(ranger.MaxHp, wizard.MaxHp);
        }

        [Test]
        public void ShopBonuses_StackOnTheHerosBaseStats()
        {
            var profile = new MetaProfile();
            profile.SetLevel("max_hp", 2);
            Assert.AreEqual(Session(DefaultContent.Knight).MaxHp + 24f, Session(DefaultContent.Knight, profile).MaxHp, 0.001f);
        }

        [Test]
        public void UnknownOrMissingHero_FallsBackToTheDefault()
        {
            Assert.AreEqual(DefaultContent.Wizard, Session(null).Hero.Id);
            Assert.AreEqual(DefaultContent.Wizard, Session("dragon").Hero.Id);
        }

        [Test]
        public void Summary_CarriesTheHeroId()
        {
            Assert.AreEqual(DefaultContent.Ranger, Session(DefaultContent.Ranger).Summary().HeroId);
        }

        [Test]
        public void Validator_AcceptsKnownAndEmptyHero_RejectsUnknown()
        {
            var run = new RunSummary { DurationSeconds = 60f, Kills = 20, Level = 2, Gold = 5 };
            Assert.IsTrue(RunValidator.Validate(run, Content).Ok);
            run.HeroId = DefaultContent.Knight;
            Assert.IsTrue(RunValidator.Validate(run, Content).Ok);
            run.HeroId = "god_mode";
            ValidationResult result = RunValidator.Validate(run, Content);
            Assert.IsFalse(result.Ok);
            Assert.AreEqual("unknown_hero", result.Reason);
        }

        [Test]
        public void EnemyCap_FitsTheMobile3DBudget() => Assert.LessOrEqual(Content.MaxAliveEnemies, 150);
    }

    public sealed class QualityGovernorTests
    {
        private static bool Feed(QualityGovernor g, float fps, float seconds)
        {
            bool fired = false;
            for (int i = 0; i < (int)(fps * seconds) + 1; i++)
            {
                fired |= g.Add(1f / fps);
            }

            return fired;
        }

        [Test]
        public void SlowForAWholeWindow_AsksForLowQuality() => Assert.IsTrue(Feed(new QualityGovernor(), 30f, 5f));

        [Test]
        public void FastEnough_NeverFires() => Assert.IsFalse(Feed(new QualityGovernor(), 60f, 20f));

        [Test]
        public void ShortSlowSpell_DoesNotFire() => Assert.IsFalse(Feed(new QualityGovernor(), 20f, 3f));

        [Test]
        public void Stalls_AreIgnored()
        {
            var g = new QualityGovernor();
            for (int i = 0; i < 30; i++)
            {
                Assert.IsFalse(g.Add(2f));
            }
        }
    }
}
