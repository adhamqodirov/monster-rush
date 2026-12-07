using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MonsterRush.Core;

namespace MonsterRush.Application
{
    /// <summary>Transport/service failure (offline, timeout, not deployed). Game-rule rejections come back as data instead.</summary>
    public sealed class BackendException : Exception
    {
        public BackendException(string message, Exception inner = null)
            : base(message, inner)
        {
        }
    }

    public sealed class ProfileData
    {
        public int Gold;
        public long BestScore;
        public List<ShopLevelEntry> Levels = new List<ShopLevelEntry>();
        public string ServerTimeUtc;
    }

    public sealed class SubmitRunData
    {
        public bool Accepted;
        public string Reason;
        public bool Duplicate;
        public bool LeaderboardUpdated;
        public long Score;
        public int GoldAdded;
        public string HeroId;
        public ProfileData Profile;
    }

    public sealed class BuyData
    {
        public string Result;
        public ProfileData Profile;
    }

    public sealed class LeaderboardRowData
    {
        public int Rank;
        public string PlayerName;
        public long Score;
        public bool IsYou;
    }

    public sealed class LeaderboardData
    {
        public List<LeaderboardRowData> Top = new List<LeaderboardRowData>();
        public LeaderboardRowData Own;

        /// <summary>False when the server could not reach the leaderboard service.</summary>
        public bool Available = true;
    }

    /// <summary>The online service as the game sees it. The production implementation calls the Cloud Code module.</summary>
    public interface IBackend
    {
        /// <summary>Initialises services and signs in; false when offline.</summary>
        Task<bool> EnsureReadyAsync();

        Task<ProfileData> GetProfileAsync();

        Task<SubmitRunData> SubmitRunAsync(RunSummary run);

        Task<BuyData> BuyUpgradeAsync(string upgradeId);

        Task<LeaderboardData> GetLeaderboardAsync();

        Task SetPlayerNameAsync(string name);
    }

    /// <summary>Local copy of the progress plus the queues of things that still have to reach the server.</summary>
    public interface IProfileRepository
    {
        MetaProfile Profile { get; }

        IReadOnlyList<RunSummary> PendingRuns { get; }

        IReadOnlyList<string> PendingBuys { get; }

        void DequeueRun();

        void DequeueBuy();

        void EnqueueBuy(string upgradeId);

        /// <summary>Replaces the local profile with the server's authoritative one.</summary>
        void Replace(MetaProfile profile);

        void Save();
    }
}
