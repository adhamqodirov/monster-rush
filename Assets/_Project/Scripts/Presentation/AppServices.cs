using MonsterRush.Application;
using MonsterRush.Core;
using MonsterRush.Infrastructure;
using UnityEngine;

namespace MonsterRush.Presentation
{
    /// <summary>Long-lived services, constructed once by the <see cref="Bootstrapper"/> and passed down explicitly.</summary>
    public sealed class AppServices
    {
        public AppServices(GameObject host)
        {
            Settings = new SettingsService();
            Audio = new AudioService(host, Settings.Current);
            Haptics = new HapticsService(Settings.Current);
            Profile = new ProfileService();
            Content = ContentAsset.Load();
            Backend = new UgsBackend();
            Sync = new ProgressSync(Backend, Profile);
        }

        public SettingsService Settings { get; }
        public AudioService Audio { get; }
        public HapticsService Haptics { get; }
        public ProfileService Profile { get; }
        public ContentSet Content { get; }
        public IBackend Backend { get; }
        public ProgressSync Sync { get; }

        /// <summary>Tells the backend the player's current nickname (shown on the leaderboard). Fire and forget; failures are logged.</summary>
        public async void PushPlayerName()
        {
            await Backend.SetPlayerNameAsync(Settings.Current.PlayerName);
        }
    }
}
