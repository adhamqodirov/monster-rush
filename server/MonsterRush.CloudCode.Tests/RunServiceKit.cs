using MonsterRush.CloudCode.Profiles;
using MonsterRush.Core;

namespace MonsterRush.CloudCode.Tests
{
    internal sealed class MemoryProfileStore : IProfileStore
    {
        private readonly Dictionary<string, (string Json, int Version)> _data = new();

        public int ForcedConflicts { get; set; }

        public Task<LoadedProfile> LoadAsync(string playerId)
        {
            if (!_data.TryGetValue(playerId, out var entry))
            {
                return Task.FromResult<LoadedProfile>(null);
            }

            var state = Newtonsoft.Json.JsonConvert.DeserializeObject<ProfileState>(entry.Json);
            return Task.FromResult(new LoadedProfile(state, entry.Version.ToString()));
        }

        public Task<bool> SaveAsync(string playerId, ProfileState state, string concurrencyToken)
        {
            if (ForcedConflicts > 0)
            {
                ForcedConflicts--;
                return Task.FromResult(false);
            }

            bool exists = _data.TryGetValue(playerId, out var entry);
            if (exists && concurrencyToken != entry.Version.ToString())
            {
                return Task.FromResult(false);
            }

            if (!exists && !string.IsNullOrEmpty(concurrencyToken))
            {
                return Task.FromResult(false);
            }

            _data[playerId] = (Newtonsoft.Json.JsonConvert.SerializeObject(state), (exists ? entry.Version : 0) + 1);
            return Task.FromResult(true);
        }
    }

    internal sealed class MemoryLeaderboard : ILeaderboardGateway
    {
        private readonly Dictionary<string, long> _best = new();

        public bool Broken { get; set; }

        public Task SubmitScoreAsync(string playerId, long score)
        {
            if (Broken) throw new InvalidOperationException("leaderboard down");
            if (!_best.TryGetValue(playerId, out long old) || score > old)
            {
                _best[playerId] = score;
            }

            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<LeaderboardRow>> GetTopAsync(int limit)
        {
            if (Broken) throw new InvalidOperationException("leaderboard down");
            var rows = _best.OrderByDescending(p => p.Value).Take(limit)
                .Select((p, i) => new LeaderboardRow { Rank = i + 1, PlayerName = "Hunter " + p.Key, Score = p.Value }).ToList();
            return Task.FromResult<IReadOnlyList<LeaderboardRow>>(rows);
        }

        public async Task<LeaderboardRow> GetOwnAsync(string playerId)
        {
            var top = await GetTopAsync(1000);
            return top.FirstOrDefault(r => r.PlayerName == "Hunter " + playerId);
        }
    }

    internal sealed class FakeClock : IClock
    {
        public DateTime UtcNow { get; set; } = new DateTime(2026, 12, 7, 12, 0, 0, DateTimeKind.Utc);

        public void Advance(double seconds) => UtcNow = UtcNow.AddSeconds(seconds);
    }

    internal sealed class RunServiceKit
    {
        public MemoryProfileStore Store { get; } = new();
        public MemoryLeaderboard Board { get; } = new();
        public FakeClock Clock { get; } = new();
        public ContentSet Content { get; } = DefaultContent.Create();
        public RunService Service { get; }

        public RunServiceKit()
        {
            Service = new RunService(Store, Board, Content, Clock);
        }

        public static RunSummary GoodRun(string id = "run-1") => new RunSummary
        {
            RunId = id, DurationSeconds = 300f, Kills = 900, Level = 14, Gold = 120, BossesKilled = 1, Victory = false
        };
    }
}
