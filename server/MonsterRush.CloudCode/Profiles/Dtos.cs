using System.Collections.Generic;
using MonsterRush.Core;

namespace MonsterRush.CloudCode.Profiles
{
    public sealed class ProfileDto
    {
        public int Gold { get; set; }
        public long BestScore { get; set; }
        public List<ShopLevelEntry> Levels { get; set; } = new List<ShopLevelEntry>();
        public string ServerTimeUtc { get; set; }
    }

    public sealed class SubmitRunResult
    {
        public bool Accepted { get; set; }

        /// <summary>Why the run was rejected (empty when accepted). Matches the Core validator's reason codes.</summary>
        public string Reason { get; set; } = string.Empty;

        public bool Duplicate { get; set; }
        public bool LeaderboardUpdated { get; set; }
        public long Score { get; set; }
        public int GoldAdded { get; set; }

        /// <summary>The hero the accepted run was recorded for.</summary>
        public string HeroId { get; set; } = string.Empty;
        public ProfileDto Profile { get; set; }
    }

    public sealed class BuyUpgradeResult
    {
        public string Result { get; set; }
        public ProfileDto Profile { get; set; }
    }

    public sealed class LeaderboardView
    {
        public List<LeaderboardRow> Top { get; set; } = new List<LeaderboardRow>();
        public LeaderboardRow Own { get; set; }

        /// <summary>False when the leaderboard service could not be reached (or is not set up).</summary>
        public bool Available { get; set; } = true;
    }
}
