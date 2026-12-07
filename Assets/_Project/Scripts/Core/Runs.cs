using System;

namespace MonsterRush.Core
{
    /// <summary>What a client reports after a run. The server validates it with <see cref="RunValidator"/> before trusting it.</summary>
    [Serializable]
    public sealed class RunSummary
    {
        /// <summary>Unique id per run so a resent run (offline queue) is never paid twice.</summary>
        public string RunId;
        public float DurationSeconds;
        public int Kills;
        public int Level;
        public int Gold;
        public int BossesKilled;
        public bool Victory;

        /// <summary>Which hero played. Empty in runs queued by v1.0 (treated as the default hero).</summary>
        public string HeroId;
    }

    public readonly struct ValidationResult
    {
        public ValidationResult(bool ok, string reason)
        {
            Ok = ok;
            Reason = reason;
        }

        public bool Ok { get; }
        public string Reason { get; }

        public static ValidationResult Pass => new ValidationResult(true, null);

        public static ValidationResult Fail(string reason) => new ValidationResult(false, reason);
    }

    public static class RunScoring
    {
        /// <summary>Leaderboard score: survival seconds × 1000 + kills.</summary>
        public static long Score(RunSummary s) => (long)Math.Floor(s.DurationSeconds) * 1000L + s.Kills;
    }

    /// <summary>Plausibility limits shared by the game (to size drops) and the server (to reject cheated runs).</summary>
    public static class RunRules
    {
        public const float TimeTolerance = 5f;
        public const float MaxKillsPerSecond = 14f;
        public const int KillBurstAllowance = 40;
        public const int MaxXpPerKill = 8;
        public const int BossXp = 300;
        public const int MaxGoldPerKill = 3;
        public const int BossGold = 150;
        public const int GoldSlack = 50;
        public const int MaxBosses = 2;
    }

    public static class RunValidator
    {
        public static ValidationResult Validate(RunSummary s, ContentSet content)
        {
            if (s == null)
            {
                return ValidationResult.Fail("missing_summary");
            }

            if (float.IsNaN(s.DurationSeconds) || s.DurationSeconds < 0f || s.Kills < 0 || s.Gold < 0 || s.Level < 1 || s.BossesKilled < 0)
            {
                return ValidationResult.Fail("negative_values");
            }

            if (!string.IsNullOrEmpty(s.HeroId) && content.FindHero(s.HeroId) == null)
            {
                return ValidationResult.Fail("unknown_hero");
            }

            if (s.DurationSeconds > content.RunLengthSeconds + RunRules.TimeTolerance)
            {
                return ValidationResult.Fail("too_long");
            }

            if (s.BossesKilled > RunRules.MaxBosses)
            {
                return ValidationResult.Fail("too_many_bosses");
            }

            if (s.Kills > s.DurationSeconds * RunRules.MaxKillsPerSecond + RunRules.KillBurstAllowance)
            {
                return ValidationResult.Fail("too_many_kills");
            }

            long maxXp = (long)s.Kills * RunRules.MaxXpPerKill + (long)s.BossesKilled * RunRules.BossXp;
            if (s.Level > XpCurve.LevelFromTotalXp(maxXp))
            {
                return ValidationResult.Fail("level_unreachable");
            }

            long maxGold = (long)s.Kills * RunRules.MaxGoldPerKill + (long)s.BossesKilled * RunRules.BossGold + RunRules.GoldSlack;
            if (s.Gold > maxGold)
            {
                return ValidationResult.Fail("gold_too_high");
            }

            if (s.Victory && s.DurationSeconds < content.BossTimes[content.BossTimes.Length - 1])
            {
                return ValidationResult.Fail("victory_too_early");
            }

            return ValidationResult.Pass;
        }
    }
}
