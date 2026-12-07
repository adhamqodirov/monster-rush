using System;

namespace MonsterRush.Application
{
    /// <summary>Player preferences (stored locally).</summary>
    [Serializable]
    public sealed class GameSettings
    {
        public bool SoundEnabled = true;
        public bool VibrationEnabled = true;

        /// <summary>FPS / enemy-count overlay (performance work, see README).</summary>
        public bool DebugOverlay;

        /// <summary>True once the player (or first-run detection) picked a language.</summary>
        public bool LanguageChosen;

        public Language Language = Language.English;

        /// <summary>Leaderboard nickname; generated on first launch, editable in Settings.</summary>
        public string PlayerName = string.Empty;

        /// <summary>Last hero picked on the hero select screen.</summary>
        public string HeroId = string.Empty;

        /// <summary>Low graphics preset: no real-time shadows, minimal post-processing. Also set automatically on slow devices.</summary>
        public bool LowQuality;
    }
}
