using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Shared;
using Unity.Services.Leaderboards.Model;

namespace MonsterRush.CloudCode.Profiles
{
    /// <summary>Unity Leaderboards <c>best_runs</c> (sort descending, keep best). Names come from the player's UGS profile.</summary>
    public sealed class UgsLeaderboardGateway : ILeaderboardGateway
    {
        public const string LeaderboardId = "best_runs";

        private readonly IGameApiClient _api;
        private readonly IExecutionContext _context;

        public UgsLeaderboardGateway(IGameApiClient api, IExecutionContext context)
        {
            _api = api;
            _context = context;
        }

        private Guid Project => Guid.Parse(_context.ProjectId);

        public async Task SubmitScoreAsync(string playerId, long score)
        {
            await _api.Leaderboards.AddLeaderboardPlayerScoreAsync(
                _context, _context.ServiceToken, Project, LeaderboardId, playerId, new AddLeaderboardScore(score));
        }

        public async Task<IReadOnlyList<LeaderboardRow>> GetTopAsync(int limit)
        {
            try
            {
                var response = await _api.Leaderboards.GetLeaderboardScoresAsync(
                    _context, _context.ServiceToken, Project, LeaderboardId, null, 0, limit);
                return (response.Data?.Results ?? new List<LeaderboardEntry>()).Select(e => ToRow(e.PlayerName, e.Rank, e.Score)).ToList();
            }
            catch (ApiException exception) when (IsStatus(exception, HttpStatusCode.NotFound))
            {
                return new List<LeaderboardRow>();
            }
        }

        public async Task<LeaderboardRow> GetOwnAsync(string playerId)
        {
            try
            {
                var response = await _api.Leaderboards.GetLeaderboardPlayerScoreAsync(
                    _context, _context.ServiceToken, Project, LeaderboardId, playerId, null);
                return response.Data == null ? null : ToRow(response.Data.PlayerName, response.Data.Rank, response.Data.Score);
            }
            catch (ApiException exception) when (IsStatus(exception, HttpStatusCode.NotFound))
            {
                return null;
            }
        }

        private static LeaderboardRow ToRow(string playerName, int rank, double score)
        {
            string name = playerName ?? string.Empty;
            int hash = name.IndexOf('#');
            return new LeaderboardRow
            {
                Rank = rank + 1,
                PlayerName = hash > 0 ? name.Substring(0, hash) : name,
                Score = (long)score
            };
        }

        private static bool IsStatus(ApiException exception, HttpStatusCode status) =>
            exception.Response != null && exception.Response.StatusCode == status;
    }
}
