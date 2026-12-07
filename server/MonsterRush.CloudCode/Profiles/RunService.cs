using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MonsterRush.Core;

namespace MonsterRush.CloudCode.Profiles
{
    /// <summary>
    /// The module's logic, independent of Cloud Code types so it is unit-testable: runs are validated with the shared Core rules
    /// before any gold or score is granted, and every profile change is a read-modify-write with optimistic concurrency.
    /// </summary>
    public sealed class RunService
    {
        public const int MaxAttempts = 4;
        public const int RememberedRuns = 30;
        public const int LeaderboardSize = 20;

        /// <summary>A run cannot be submitted much faster than it could have been played.</summary>
        public const float MinRealTimeFraction = 0.8f;
        public const float RealTimeSlackSeconds = 20f;

        private readonly IProfileStore _store;
        private readonly ILeaderboardGateway _board;
        private readonly ContentSet _content;
        private readonly IClock _clock;

        public RunService(IProfileStore store, ILeaderboardGateway board, ContentSet content, IClock clock)
        {
            _store = store;
            _board = board;
            _content = content;
            _clock = clock;
        }

        public async Task<ProfileDto> GetProfileAsync(string playerId)
        {
            LoadedProfile loaded = await _store.LoadAsync(playerId);
            return ToDto(loaded?.State ?? new ProfileState());
        }

        public async Task<SubmitRunResult> SubmitRunAsync(string playerId, RunSummary summary)
        {
            ValidationResult validation = RunValidator.Validate(summary, _content);
            if (!validation.Ok)
            {
                await CountRejectionAsync(playerId);
                return new SubmitRunResult { Accepted = false, Reason = validation.Reason };
            }

            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                LoadedProfile loaded = await _store.LoadAsync(playerId);
                ProfileState state = loaded?.State ?? new ProfileState();
                long now = new DateTimeOffset(_clock.UtcNow).ToUnixTimeSeconds();

                if (!string.IsNullOrEmpty(summary.RunId) && state.RecentRunIds.Contains(summary.RunId))
                {
                    return new SubmitRunResult { Accepted = true, Duplicate = true, Score = RunScoring.Score(summary), Profile = ToDto(state) };
                }

                if (state.LastRunUnixSeconds > 0)
                {
                    float needed = summary.DurationSeconds * MinRealTimeFraction - RealTimeSlackSeconds;
                    if (now - state.LastRunUnixSeconds < needed)
                    {
                        state.RunsRejected++;
                        await _store.SaveAsync(playerId, state, loaded?.ConcurrencyToken);
                        return new SubmitRunResult { Accepted = false, Reason = "submitted_too_fast" };
                    }
                }

                long score = RunScoring.Score(summary);
                state.Meta.Gold += summary.Gold;
                if (score > state.Meta.BestScore)
                {
                    state.Meta.BestScore = score;
                }

                state.LastRunUnixSeconds = now;
                state.RunsAccepted++;
                if (!string.IsNullOrEmpty(summary.RunId))
                {
                    state.RecentRunIds.Add(summary.RunId);
                    while (state.RecentRunIds.Count > RememberedRuns)
                    {
                        state.RecentRunIds.RemoveAt(0);
                    }
                }

                if (await _store.SaveAsync(playerId, state, loaded?.ConcurrencyToken))
                {
                    await _board.SubmitScoreAsync(playerId, score);
                    return new SubmitRunResult { Accepted = true, Score = score, GoldAdded = summary.Gold, Profile = ToDto(state) };
                }
            }

            return new SubmitRunResult { Accepted = false, Reason = "conflict" };
        }

        public async Task<BuyUpgradeResult> BuyUpgradeAsync(string playerId, string upgradeId)
        {
            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                LoadedProfile loaded = await _store.LoadAsync(playerId);
                ProfileState state = loaded?.State ?? new ProfileState();
                BuyResult result = state.Meta.TryBuy(_content, upgradeId);
                if (result != BuyResult.Bought)
                {
                    return new BuyUpgradeResult { Result = result.ToString(), Profile = ToDto(state) };
                }

                if (await _store.SaveAsync(playerId, state, loaded?.ConcurrencyToken))
                {
                    return new BuyUpgradeResult { Result = result.ToString(), Profile = ToDto(state) };
                }
            }

            return new BuyUpgradeResult { Result = "Conflict", Profile = await GetProfileAsync(playerId) };
        }

        public async Task<LeaderboardView> GetLeaderboardAsync(string playerId)
        {
            IReadOnlyList<LeaderboardRow> top = await _board.GetTopAsync(LeaderboardSize);
            LeaderboardRow own = await _board.GetOwnAsync(playerId);
            var view = new LeaderboardView();
            foreach (LeaderboardRow row in top)
            {
                row.IsYou = own != null && row.Rank == own.Rank && row.Score == own.Score;
                view.Top.Add(row);
            }

            if (own != null)
            {
                own.IsYou = true;
                view.Own = own;
            }

            return view;
        }

        private async Task CountRejectionAsync(string playerId)
        {
            LoadedProfile loaded = await _store.LoadAsync(playerId);
            ProfileState state = loaded?.State ?? new ProfileState();
            state.RunsRejected++;
            await _store.SaveAsync(playerId, state, loaded?.ConcurrencyToken);
        }

        private ProfileDto ToDto(ProfileState state) => new ProfileDto
        {
            Gold = state.Meta.Gold,
            BestScore = state.Meta.BestScore,
            Levels = new List<ShopLevelEntry>(state.Meta.Levels),
            ServerTimeUtc = _clock.UtcNow.ToString("O")
        };
    }
}
