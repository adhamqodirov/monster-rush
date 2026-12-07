using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MonsterRush.Application;
using MonsterRush.Core;
using Unity.Services.Authentication;
using Unity.Services.CloudCode;
using Unity.Services.Core;
using UnityEngine;

namespace MonsterRush.Infrastructure
{
    /// <summary>
    /// <see cref="IBackend"/> over Unity Gaming Services: anonymous sign-in, then one Cloud Code function per call on the deployed
    /// <c>MonsterRush</c> module. Every transport failure is reported as a <see cref="BackendException"/>.
    /// </summary>
    public sealed class UgsBackend : IBackend
    {
        public const string ModuleName = "MonsterRush";

        private Task<bool> _ready;

        public Task<bool> EnsureReadyAsync()
        {
            if (_ready == null || _ready.IsCompleted && !_ready.Result)
            {
                _ready = InitializeAsync();
            }

            return _ready;
        }

        private static async Task<bool> InitializeAsync()
        {
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized)
                {
                    await UnityServices.InitializeAsync();
                }

                if (!AuthenticationService.Instance.IsSignedIn)
                {
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                }

                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Backend] Offline mode: " + exception.Message);
                return false;
            }
        }

        public Task<ProfileData> GetProfileAsync() => Call<ProfileData>("GetProfile", new Dictionary<string, object>());

        public Task<SubmitRunData> SubmitRunAsync(RunSummary run) =>
            Call<SubmitRunData>("SubmitRun", new Dictionary<string, object> { ["summary"] = run });

        public Task<BuyData> BuyUpgradeAsync(string upgradeId) =>
            Call<BuyData>("BuyUpgrade", new Dictionary<string, object> { ["upgradeId"] = upgradeId });

        public Task<LeaderboardData> GetLeaderboardAsync() => Call<LeaderboardData>("GetLeaderboard", new Dictionary<string, object>());

        public async Task SetPlayerNameAsync(string name)
        {
            if (!await EnsureReadyAsync() || string.IsNullOrWhiteSpace(name))
            {
                return;
            }

            try
            {
                // UGS player names cannot contain spaces; the leaderboard view turns underscores back into spaces.
                await AuthenticationService.Instance.UpdatePlayerNameAsync(name.Trim().Replace(' ', '_'));
            }
            catch (Exception exception)
            {
                Debug.Log("[Backend] Could not update the player name: " + exception.Message);
            }
        }

        private async Task<T> Call<T>(string function, Dictionary<string, object> args)
        {
            if (!await EnsureReadyAsync())
            {
                throw new BackendException("offline");
            }

            try
            {
                return await CloudCodeService.Instance.CallModuleEndpointAsync<T>(ModuleName, function, args);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Backend] " + function + " failed: " + exception.Message);
                throw new BackendException(exception.Message, exception);
            }
        }
    }
}
