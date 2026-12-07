using System;
using System.Collections.Generic;
using MonsterRush.Application;
using MonsterRush.Core;
using UnityEngine;

namespace MonsterRush.Infrastructure
{
    [Serializable]
    internal sealed class ProfileSave
    {
        public MetaProfile Profile = new MetaProfile();
        public List<RunSummary> PendingRuns = new List<RunSummary>();
        public List<string> PendingBuys = new List<string>();
    }

    /// <summary>
    /// Local copy of the player's permanent progress (gold, shop levels, best score) plus runs waiting to be sent to the server.
    /// In online mode the server is authoritative and overwrites this copy; offline the game stays fully playable from it.
    /// </summary>
    public sealed class ProfileService : IProfileRepository
    {
        private const string Key = "monsterrush.profile.v1";
        private readonly ProfileSave _save;

        public ProfileService()
        {
            _save = Load();
        }

        public event Action Changed;

        public MetaProfile Profile => _save.Profile;
        public IReadOnlyList<RunSummary> PendingRuns => _save.PendingRuns;
        public IReadOnlyList<string> PendingBuys => _save.PendingBuys;

        public void DequeueRun()
        {
            if (_save.PendingRuns.Count > 0)
            {
                _save.PendingRuns.RemoveAt(0);
                Save();
            }
        }

        public void DequeueBuy()
        {
            if (_save.PendingBuys.Count > 0)
            {
                _save.PendingBuys.RemoveAt(0);
                Save();
            }
        }

        public void EnqueueBuy(string upgradeId)
        {
            _save.PendingBuys.Add(upgradeId);
            Save();
        }

        /// <summary>Applies a finished run locally (gold, best score) and queues it for the server.</summary>
        public void CommitRun(RunSummary summary, bool queueForServer)
        {
            _save.Profile.Gold += summary.Gold;
            long score = RunScoring.Score(summary);
            if (score > _save.Profile.BestScore)
            {
                _save.Profile.BestScore = score;
            }

            if (queueForServer)
            {
                _save.PendingRuns.Add(summary);
            }

            Save();
        }

        /// <summary>Replaces the local profile with the server's authoritative one.</summary>
        public void Replace(MetaProfile profile)
        {
            _save.Profile.Gold = profile.Gold;
            _save.Profile.BestScore = Math.Max(profile.BestScore, 0);
            _save.Profile.Levels = profile.Levels ?? new List<ShopLevelEntry>();
            Save();
        }

        public void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(_save));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        private static ProfileSave Load()
        {
            string json = PlayerPrefs.GetString(Key, string.Empty);
            if (string.IsNullOrEmpty(json))
            {
                return new ProfileSave();
            }

            try
            {
                return JsonUtility.FromJson<ProfileSave>(json) ?? new ProfileSave();
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Profile] Could not read the saved profile, starting fresh. " + exception.Message);
                return new ProfileSave();
            }
        }
    }
}
