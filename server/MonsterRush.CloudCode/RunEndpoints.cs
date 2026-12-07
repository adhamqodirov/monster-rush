using System.Threading.Tasks;
using MonsterRush.CloudCode.Profiles;
using MonsterRush.Core;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;

namespace MonsterRush.CloudCode
{
    /// <summary>
    /// The functions the game client calls. Each is a thin adapter: it builds a <see cref="RunService"/> for the call's
    /// execution context and forwards to it (the real logic and its tests live in the service).
    /// </summary>
    public sealed class RunEndpoints
    {
        private static readonly IClock Clock = new SystemClock();
        private static readonly ContentSet Content = DefaultContent.Create();

        private readonly IGameApiClient _api;

        public RunEndpoints(IGameApiClient api)
        {
            _api = api;
        }

        [CloudCodeFunction("GetProfile")]
        public Task<ProfileDto> GetProfile(IExecutionContext context) => Service(context).GetProfileAsync(context.PlayerId);

        [CloudCodeFunction("SubmitRun")]
        public Task<SubmitRunResult> SubmitRun(IExecutionContext context, RunSummary summary) =>
            Service(context).SubmitRunAsync(context.PlayerId, summary);

        [CloudCodeFunction("BuyUpgrade")]
        public Task<BuyUpgradeResult> BuyUpgrade(IExecutionContext context, string upgradeId) =>
            Service(context).BuyUpgradeAsync(context.PlayerId, upgradeId);

        [CloudCodeFunction("GetLeaderboard")]
        public Task<LeaderboardView> GetLeaderboard(IExecutionContext context) => Service(context).GetLeaderboardAsync(context.PlayerId);

        private RunService Service(IExecutionContext context) =>
            new RunService(new CloudSaveProfileStore(_api, context), new UgsLeaderboardGateway(_api, context), Content, Clock);
    }
}
