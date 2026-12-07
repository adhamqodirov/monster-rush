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
        }

        public SettingsService Settings { get; }
        public AudioService Audio { get; }
        public HapticsService Haptics { get; }
    }
}
