using System.Collections.Generic;
using System.Threading.Tasks;
using MonsterRush.Application;
using MonsterRush.Core;
using NUnit.Framework;

namespace MonsterRush.Tests.EditMode
{
    internal sealed class MemoryRepository : IProfileRepository
    {
        public MetaProfile Profile { get; private set; } = new MetaProfile();
        public List<RunSummary> Runs { get; } = new List<RunSummary>();
        public List<string> Buys { get; } = new List<string>();
        public IReadOnlyList<RunSummary> PendingRuns => Runs;
        public IReadOnlyList<string> PendingBuys => Buys;
        public void DequeueRun() => Runs.RemoveAt(0);
        public void DequeueBuy() => Buys.RemoveAt(0);
        public void EnqueueBuy(string upgradeId) => Buys.Add(upgradeId);
        public void Replace(MetaProfile profile) => Profile = profile;
        public void Save() { }
    }

    internal sealed class FakeBackend : IBackend
    {
        public bool Reachable = true;
        public int ServerGold = 500;
        public List<string> Submitted = new List<string>();
        public List<string> Bought = new List<string>();
        public bool RejectRuns;

        public Task<bool> EnsureReadyAsync() => Task.FromResult(Reachable);

        public Task<ProfileData> GetProfileAsync() => Task.FromResult(new ProfileData { Gold = ServerGold, BestScore = 42 });

        public Task<SubmitRunData> SubmitRunAsync(RunSummary run)
        {
            if (!Reachable) throw new BackendException("offline");
            Submitted.Add(run.RunId);
            return Task.FromResult(new SubmitRunData { Accepted = !RejectRuns, Reason = RejectRuns ? "too_many_kills" : null });
        }

        public Task<BuyData> BuyUpgradeAsync(string upgradeId)
        {
            if (!Reachable) throw new BackendException("offline");
            Bought.Add(upgradeId);
            return Task.FromResult(new BuyData { Result = "Bought" });
        }

        public Task<LeaderboardData> GetLeaderboardAsync() => Task.FromResult(new LeaderboardData());
        public Task SetPlayerNameAsync(string name) => Task.CompletedTask;
    }

    public class ProgressSyncTests
    {
        private static readonly ContentSet Content = DefaultContent.Create();

        private static RunSummary Run(string id) => new RunSummary { RunId = id, DurationSeconds = 60f, Kills = 10, Level = 3, Gold = 5 };

        [Test]
        public void Sync_SendsPendingRunsInOrder_ThenAdoptsTheServerProfile()
        {
            var repo = new MemoryRepository();
            repo.Runs.Add(Run("a"));
            repo.Runs.Add(Run("b"));
            var backend = new FakeBackend { ServerGold = 777 };
            var sync = new ProgressSync(backend, repo);

            Assert.IsTrue(sync.SyncAsync().Result);
            CollectionAssert.AreEqual(new[] { "a", "b" }, backend.Submitted);
            Assert.AreEqual(0, repo.Runs.Count);
            Assert.AreEqual(777, repo.Profile.Gold);
            Assert.IsTrue(sync.Online);
        }

        [Test]
        public void Sync_Offline_KeepsTheQueue_AndStaysPlayable()
        {
            var repo = new MemoryRepository();
            repo.Runs.Add(Run("a"));
            var backend = new FakeBackend { Reachable = false };
            var sync = new ProgressSync(backend, repo);

            Assert.IsFalse(sync.SyncAsync().Result);
            Assert.AreEqual(1, repo.Runs.Count);
            Assert.IsFalse(sync.Online);
        }

        [Test]
        public void Sync_ADroppedConnectionMidway_KeepsTheUnsentRuns()
        {
            var repo = new MemoryRepository();
            repo.Runs.Add(Run("a"));
            var backend = new FakeBackend { Reachable = true };
            var sync = new ProgressSync(backend, repo);
            backend.Reachable = false;
            sync.SyncAsync().Wait();
            backend.Reachable = true;
            Assert.IsTrue(sync.SyncAsync().Result);
            CollectionAssert.AreEqual(new[] { "a" }, backend.Submitted);
        }

        [Test]
        public void Sync_RejectedRun_IsDropped_AndServerGoldWins()
        {
            var repo = new MemoryRepository();
            repo.Profile.Gold = 99999; // a tampered local value
            repo.Runs.Add(Run("cheat"));
            var backend = new FakeBackend { RejectRuns = true, ServerGold = 10 };
            var sync = new ProgressSync(backend, repo);

            sync.SyncAsync().Wait();
            Assert.AreEqual(0, repo.Runs.Count);
            Assert.AreEqual("too_many_kills", sync.LastRejection);
            Assert.AreEqual(10, repo.Profile.Gold);
        }

        [Test]
        public void Buy_AppliesLocallyAtOnce_AndSyncsLater()
        {
            var repo = new MemoryRepository();
            repo.Profile.Gold = 500;
            var backend = new FakeBackend { Reachable = false };
            var sync = new ProgressSync(backend, repo);
            string id = Content.Shop[0].Id;

            Assert.AreEqual(BuyResult.Bought, sync.Buy(Content, id));
            Assert.AreEqual(1, repo.Profile.GetLevel(id));
            Assert.AreEqual(1, repo.Buys.Count);

            backend.Reachable = true;
            sync.SyncAsync().Wait();
            CollectionAssert.AreEqual(new[] { id }, backend.Bought);
            Assert.AreEqual(0, repo.Buys.Count);
        }

        [Test]
        public void Buy_WithoutGold_ChangesNothing()
        {
            var repo = new MemoryRepository();
            var sync = new ProgressSync(new FakeBackend(), repo);
            Assert.AreEqual(BuyResult.NotEnoughGold, sync.Buy(Content, Content.Shop[0].Id));
            Assert.AreEqual(0, repo.Buys.Count);
        }
    }
}
