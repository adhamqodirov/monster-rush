using System;
using MonsterRush.Application;
using UnityEngine;

namespace MonsterRush.Infrastructure
{
    /// <summary>Loads and saves <see cref="GameSettings"/> in PlayerPrefs (GAME_DESIGN.md §7).</summary>
    public sealed class SettingsService
    {
        private const string Key = "monsterrush.settings.v1";

        public SettingsService()
        {
            Current = Load();
        }

        public event Action<GameSettings> Changed;

        public GameSettings Current { get; }

        public void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Current));
            PlayerPrefs.Save();
            Changed?.Invoke(Current);
        }

        private static GameSettings Load()
        {
            string json = PlayerPrefs.GetString(Key, string.Empty);
            if (string.IsNullOrEmpty(json))
            {
                return new GameSettings();
            }

            try
            {
                return JsonUtility.FromJson<GameSettings>(json) ?? new GameSettings();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Settings] Could not read saved settings, using defaults. {exception.Message}");
                return new GameSettings();
            }
        }
    }
}
