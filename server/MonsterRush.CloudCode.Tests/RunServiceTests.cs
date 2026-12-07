using MonsterRush.CloudCode.Profiles;
using MonsterRush.Core;

namespace MonsterRush.CloudCode.Tests
{
    public class RunServiceTests
    {
        [Fact]
        public async Task GetProfile_ForANewPlayer_IsEmpty()
        {
            var kit = new RunServiceKit();
            ProfileDto profile = await kit.Service.GetProfileAsync("p1");
            Assert.Equal(0, profile.Gold);
            Assert.Equal(0, profile.BestScore);
            Assert.Empty(profile.Levels);
        }

        [Fact]
        public async Task ValidRun_IsAccepted_PaysGold_AndSubmitsTheScore()
        {
            var kit = new RunServiceKit();
            SubmitRunResult result = await kit.Service.SubmitRunAsync("p1", RunServiceKit.GoodRun());
            Assert.True(result.Accepted);
            Assert.Equal(120, result.GoldAdded);
            Assert.Equal(300_900, result.Score);
            Assert.Equal(120, result.Profile.Gold);
            Assert.Equal(300_900, (await kit.Board.GetOwnAsync("p1")).Score);
        }

        [Theory]
        [InlineData("too_long")]
        [InlineData("too_many_kills")]
        [InlineData("level_unreachable")]
        [InlineData("gold_too_high")]
        public async Task CheatedRun_IsRejected_WithTheCoreReason_AndPaysNothing(string reason)
        {
            var kit = new RunServiceKit();
            RunSummary run = RunServiceKit.GoodRun();
            switch (reason)
            {
                case "too_long": run.DurationSeconds = 900f; break;
                case "too_many_kills": run.Kills = 50_000; break;
                case "level_unreachable": run.Level = 99; break;
                case "gold_too_high": run.Gold = 999_999; break;
            }

            SubmitRunResult result = await kit.Service.SubmitRunAsync("p1", run);
            Assert.False(result.Accepted);
            Assert.Equal(reason, result.Reason);
            Assert.Equal(0, (await kit.Service.GetProfileAsync("p1")).Gold);
            Assert.Null(await kit.Board.GetOwnAsync("p1"));
        }

        [Fact]
        public async Task HeroId_IsAccepted_AndRecordedOnTheProfile()
        {
            var kit = new RunServiceKit();
            RunSummary run = RunServiceKit.GoodRun();
            run.HeroId = DefaultContent.Knight;
            SubmitRunResult result = await kit.Service.SubmitRunAsync("p1", run);
            Assert.True(result.Accepted);
            Assert.Equal(DefaultContent.Knight, result.HeroId);
            ProfileState state = (await kit.Store.LoadAsync("p1")).State;
            Assert.Equal(DefaultContent.Knight, state.LastHeroId);
            Assert.Equal(1, state.RunsByHero[DefaultContent.Knight]);
        }

        [Fact]
        public async Task RunWithoutAHero_FromAnOlderClient_CountsForTheDefaultHero()
        {
            var kit = new RunServiceKit();
            SubmitRunResult result = await kit.Service.SubmitRunAsync("p1", RunServiceKit.GoodRun());
            Assert.True(result.Accepted);
            Assert.Equal(DefaultContent.Wizard, result.HeroId);
        }

        [Fact]
        public async Task UnknownHero_IsRejected_AndPaysNothing()
        {
            var kit = new RunServiceKit();
            RunSummary run = RunServiceKit.GoodRun();
            run.HeroId = "god_mode";
            SubmitRunResult result = await kit.Service.SubmitRunAsync("p1", run);
            Assert.False(result.Accepted);
            Assert.Equal("unknown_hero", result.Reason);
            Assert.Equal(0, (await kit.Service.GetProfileAsync("p1")).Gold);
        }

        [Fact]
        public async Task NullSummary_IsRejected()
        {
            var kit = new RunServiceKit();
            SubmitRunResult result = await kit.Service.SubmitRunAsync("p1", null);
            Assert.False(result.Accepted);
            Assert.Equal("missing_summary", result.Reason);
        }

        [Fact]
        public async Task ResentRun_IsNotPaidTwice()
        {
            var kit = new RunServiceKit();
            await kit.Service.SubmitRunAsync("p1", RunServiceKit.GoodRun("same"));
            SubmitRunResult again = await kit.Service.SubmitRunAsync("p1", RunServiceKit.GoodRun("same"));
            Assert.True(again.Accepted);
            Assert.True(again.Duplicate);
            Assert.Equal(120, (await kit.Service.GetProfileAsync("p1")).Gold);
        }

        [Fact]
        public async Task SecondRun_SubmittedFasterThanItCouldBePlayed_IsRejected()
        {
            var kit = new RunServiceKit();
            await kit.Service.SubmitRunAsync("p1", RunServiceKit.GoodRun("a"));
            kit.Clock.Advance(5);
            SubmitRunResult result = await kit.Service.SubmitRunAsync("p1", RunServiceKit.GoodRun("b"));
            Assert.False(result.Accepted);
            Assert.Equal("submitted_too_fast", result.Reason);
            Assert.Equal(120, (await kit.Service.GetProfileAsync("p1")).Gold);
        }

        [Fact]
        public async Task SecondRun_AfterEnoughRealTime_IsAccepted_AndBestScoreOnlyGoesUp()
        {
            var kit = new RunServiceKit();
            await kit.Service.SubmitRunAsync("p1", RunServiceKit.GoodRun("a"));
            kit.Clock.Advance(400);
            RunSummary worse = RunServiceKit.GoodRun("b");
            worse.DurationSeconds = 120f;
            worse.Kills = 100;
            worse.Level = 6;
            worse.Gold = 10;
            worse.BossesKilled = 0;
            SubmitRunResult result = await kit.Service.SubmitRunAsync("p1", worse);
            Assert.True(result.Accepted);
            Assert.Equal(130, result.Profile.Gold);
            Assert.Equal(300_900, result.Profile.BestScore);
        }

        [Fact]
        public async Task WriteConflicts_AreRetried()
        {
            var kit = new RunServiceKit { };
            kit.Store.ForcedConflicts = 2;
            SubmitRunResult result = await kit.Service.SubmitRunAsync("p1", RunServiceKit.GoodRun());
            Assert.True(result.Accepted);
            Assert.Equal(120, (await kit.Service.GetProfileAsync("p1")).Gold);
        }

        [Fact]
        public async Task PersistentConflicts_EndInAConflictReason()
        {
            var kit = new RunServiceKit();
            kit.Store.ForcedConflicts = 100;
            SubmitRunResult result = await kit.Service.SubmitRunAsync("p1", RunServiceKit.GoodRun());
            Assert.False(result.Accepted);
            Assert.Equal("conflict", result.Reason);
        }

        [Fact]
        public async Task Players_AreIsolated()
        {
            var kit = new RunServiceKit();
            await kit.Service.SubmitRunAsync("p1", RunServiceKit.GoodRun());
            Assert.Equal(0, (await kit.Service.GetProfileAsync("p2")).Gold);
        }
    }

    public class BuyUpgradeTests
    {
        private static async Task<RunServiceKit> KitWithGold()
        {
            var kit = new RunServiceKit();
            await kit.Service.SubmitRunAsync("p1", RunServiceKit.GoodRun());
            return kit;
        }

        [Fact]
        public async Task Buy_SpendsGold_AndRaisesTheLevel()
        {
            RunServiceKit kit = await KitWithGold();
            ShopUpgradeDef def = kit.Content.Shop[0];
            int cost = MetaRules.Cost(def, 0);
            BuyUpgradeResult result = await kit.Service.BuyUpgradeAsync("p1", def.Id);
            Assert.Equal("Bought", result.Result);
            Assert.Equal(120 - cost, result.Profile.Gold);
            Assert.Equal(1, result.Profile.Levels.Single(l => l.Id == def.Id).Level);
        }

        [Fact]
        public async Task Buy_WithoutEnoughGold_IsRefused_AndChangesNothing()
        {
            var kit = new RunServiceKit();
            BuyUpgradeResult result = await kit.Service.BuyUpgradeAsync("p1", kit.Content.Shop[0].Id);
            Assert.Equal("NotEnoughGold", result.Result);
            Assert.Equal(0, result.Profile.Gold);
            Assert.Empty(result.Profile.Levels);
        }

        [Fact]
        public async Task Buy_UnknownUpgrade_IsRefused()
        {
            RunServiceKit kit = await KitWithGold();
            Assert.Equal("UnknownUpgrade", (await kit.Service.BuyUpgradeAsync("p1", "free_gold")).Result);
        }

        [Fact]
        public async Task Buy_PastTheMaxLevel_IsRefused()
        {
            RunServiceKit kit = await KitWithGold();
            var state = (await kit.Store.LoadAsync("p1"));
            state.State.Meta.Gold = 1_000_000;
            state.State.Meta.SetLevel(kit.Content.Shop[0].Id, kit.Content.Shop[0].MaxLevel);
            await kit.Store.SaveAsync("p1", state.State, state.ConcurrencyToken);
            Assert.Equal("MaxLevel", (await kit.Service.BuyUpgradeAsync("p1", kit.Content.Shop[0].Id)).Result);
        }

        [Fact]
        public async Task Buy_RetriesOnConflict()
        {
            RunServiceKit kit = await KitWithGold();
            kit.Store.ForcedConflicts = 1;
            Assert.Equal("Bought", (await kit.Service.BuyUpgradeAsync("p1", kit.Content.Shop[0].Id)).Result);
        }
    }

    public class LeaderboardTests
    {
        [Fact]
        public async Task Leaderboard_ListsTopRuns_AndMarksOwnRow()
        {
            var kit = new RunServiceKit();
            for (int i = 0; i < 25; i++)
            {
                RunSummary run = RunServiceKit.GoodRun("r" + i);
                run.Kills = 100 + i;
                await kit.Service.SubmitRunAsync("p" + i, run);
            }

            LeaderboardView view = await kit.Service.GetLeaderboardAsync("p3");
            Assert.Equal(RunService.LeaderboardSize, view.Top.Count);
            Assert.Equal(1, view.Top[0].Rank);
            Assert.True(view.Top[0].Score >= view.Top[1].Score);
            Assert.NotNull(view.Own);
            Assert.True(view.Own.IsYou);
            Assert.Equal(300_000 + 103, view.Own.Score);
        }

        [Fact]
        public async Task Leaderboard_ForAPlayerWithoutScore_HasNoOwnRow()
        {
            var kit = new RunServiceKit();
            LeaderboardView view = await kit.Service.GetLeaderboardAsync("nobody");
            Assert.Null(view.Own);
            Assert.Empty(view.Top);
        }
    }

    public class LeaderboardOutageTests
    {
        [Fact]
        public async Task RunIsStillAccepted_WhenTheLeaderboardIsDown()
        {
            var kit = new RunServiceKit();
            kit.Board.Broken = true;
            SubmitRunResult result = await kit.Service.SubmitRunAsync("p1", RunServiceKit.GoodRun());
            Assert.True(result.Accepted);
            Assert.False(result.LeaderboardUpdated);
            Assert.Equal(120, result.Profile.Gold);
        }

        [Fact]
        public async Task ResendingTheRun_PutsTheScoreOnTheBoardOnceItIsBack()
        {
            var kit = new RunServiceKit();
            kit.Board.Broken = true;
            await kit.Service.SubmitRunAsync("p1", RunServiceKit.GoodRun("same"));
            kit.Board.Broken = false;
            SubmitRunResult again = await kit.Service.SubmitRunAsync("p1", RunServiceKit.GoodRun("same"));
            Assert.True(again.Duplicate);
            Assert.True(again.LeaderboardUpdated);
            Assert.Equal(120, again.Profile.Gold);
            Assert.NotNull(await kit.Board.GetOwnAsync("p1"));
        }

        [Fact]
        public async Task GetLeaderboard_ReportsUnavailable_InsteadOfFailing()
        {
            var kit = new RunServiceKit();
            kit.Board.Broken = true;
            LeaderboardView view = await kit.Service.GetLeaderboardAsync("p1");
            Assert.False(view.Available);
            Assert.Empty(view.Top);
        }
    }

    public class SharedCoreTests
    {
        [Fact]
        public void Server_UsesTheSameCoreRules_AsTheGame()
        {
            ContentSet content = DefaultContent.Create();
            Assert.True(DefaultContent.IsConsistent(content));
            Assert.True(RunValidator.Validate(RunServiceKit.GoodRun(), content).Ok);
            Assert.Equal(1_000L * 60 + 5, RunScoring.Score(new RunSummary { DurationSeconds = 60.9f, Kills = 5 }));
        }
    }
}
