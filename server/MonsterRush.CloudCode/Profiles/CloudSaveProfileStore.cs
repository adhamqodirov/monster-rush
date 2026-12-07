using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Model;

namespace MonsterRush.CloudCode.Profiles
{
    /// <summary>
    /// One <em>private custom item</em> per player in Cloud Save (customId = "profile_" + player id). Private custom data can only
    /// be read and written by server code, so a client can never grant itself gold or upgrades. The item's write lock gives
    /// optimistic concurrency.
    /// </summary>
    public sealed class CloudSaveProfileStore : IProfileStore
    {
        private const string Key = "profile";

        private readonly IGameApiClient _api;
        private readonly IExecutionContext _context;

        public CloudSaveProfileStore(IGameApiClient api, IExecutionContext context)
        {
            _api = api;
            _context = context;
        }

        private static string CustomId(string playerId) => "profile_" + playerId;

        public async Task<LoadedProfile> LoadAsync(string playerId)
        {
            try
            {
                var response = await _api.CloudSaveData.GetPrivateCustomItemsAsync(
                    _context, _context.ServiceToken, _context.ProjectId, CustomId(playerId), new List<string> { Key }, null);
                Item item = response.Data?.Results?.FirstOrDefault(i => i.Key == Key);
                if (item == null)
                {
                    return null;
                }

                string json = item.Value as string ?? JsonConvert.SerializeObject(item.Value);
                return new LoadedProfile(JsonConvert.DeserializeObject<ProfileState>(json), item.WriteLock);
            }
            catch (ApiException exception) when (IsStatus(exception, HttpStatusCode.NotFound))
            {
                return null;
            }
        }

        public async Task<bool> SaveAsync(string playerId, ProfileState state, string concurrencyToken)
        {
            string json = JsonConvert.SerializeObject(state);
            var body = new SetItemBody(Key, json, concurrencyToken ?? string.Empty);
            try
            {
                await _api.CloudSaveData.SetPrivateCustomItemAsync(_context, _context.ServiceToken, _context.ProjectId, CustomId(playerId), body);
                return true;
            }
            catch (ApiException exception) when (IsStatus(exception, HttpStatusCode.Conflict) || IsStatus(exception, HttpStatusCode.PreconditionFailed))
            {
                return false;
            }
        }

        private static bool IsStatus(ApiException exception, HttpStatusCode status) =>
            exception.Response != null && exception.Response.StatusCode == status;
    }
}
