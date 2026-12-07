using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MonsterRush.Core;

namespace MonsterRush.CloudCode.Profiles
{
    /// <summary>The server's authoritative record of one player.</summary>
    public sealed class ProfileState
    {
        public MetaProfile Meta = new MetaProfile();

        /// <summary>Ids of the most recent accepted runs, so a resent run (offline queue retry) is never paid twice.</summary>
        public List<string> RecentRunIds = new List<string>();

        public long LastRunUnixSeconds;
        public int RunsAccepted;
        public int RunsRejected;

        /// <summary>Hero of the most recent accepted run, and how many accepted runs each hero has.</summary>
        public string LastHeroId;
        public Dictionary<string, int> RunsByHero = new Dictionary<string, int>();
    }

    public sealed class LoadedProfile
    {
        public LoadedProfile(ProfileState state, string concurrencyToken)
        {
            State = state;
            ConcurrencyToken = concurrencyToken;
        }

        public ProfileState State { get; }
        public string ConcurrencyToken { get; }
    }

    /// <summary>Where profiles live. Production: Cloud Save (private custom items). Tests: memory.</summary>
    public interface IProfileStore
    {
        /// <summary>Null when the player has no profile yet.</summary>
        Task<LoadedProfile> LoadAsync(string playerId);

        /// <summary>
        /// <paramref name="concurrencyToken"/> is null when creating and the token from LoadAsync when updating.
        /// Returns false on a write conflict.
        /// </summary>
        Task<bool> SaveAsync(string playerId, ProfileState state, string concurrencyToken);
    }

    public sealed class LeaderboardRow
    {
        public int Rank;
        public string PlayerName;
        public long Score;
        public bool IsYou;
    }

    /// <summary>The leaderboard service as the module needs it.</summary>
    public interface ILeaderboardGateway
    {
        /// <summary>Submits the score; the leaderboard itself keeps only the player's best.</summary>
        Task SubmitScoreAsync(string playerId, long score);

        Task<IReadOnlyList<LeaderboardRow>> GetTopAsync(int limit);

        /// <summary>The player's own row, or null when they have no score.</summary>
        Task<LeaderboardRow> GetOwnAsync(string playerId);
    }

    public interface IClock
    {
        DateTime UtcNow { get; }
    }

    public sealed class SystemClock : IClock
    {
        public DateTime UtcNow => DateTime.UtcNow;
    }
}
