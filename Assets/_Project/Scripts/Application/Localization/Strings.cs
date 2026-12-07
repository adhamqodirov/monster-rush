using System.Collections.Generic;

namespace MonsterRush.Application
{
    /// <summary>All user-facing text. Each entry is { English, Russian } (index = <see cref="Language"/>).</summary>
    public static class Strings
    {
        public static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            // ----- common -----
            ["common.done"] = new[] { "DONE", "ГОТОВО" },
            ["common.cancel"] = new[] { "CANCEL", "ОТМЕНА" },
            ["common.back"] = new[] { "BACK", "НАЗАД" },
            ["common.ok"] = new[] { "OK", "ОК" },

            // ----- menu -----
            ["menu.title"] = new[] { "MONSTER RUSH", "МОНСТР РАШ" },
            ["menu.subtitle"] = new[] { "SURVIVE THE NIGHT", "ПЕРЕЖИВИ НОЧЬ" },
            ["menu.play"] = new[] { "PLAY", "ИГРАТЬ" },
            ["menu.settings"] = new[] { "SETTINGS", "НАСТРОЙКИ" },

            // ----- settings -----
            ["settings.title"] = new[] { "SETTINGS", "НАСТРОЙКИ" },
            ["settings.sound"] = new[] { "Sound effects", "Звуки" },
            ["settings.vibration"] = new[] { "Vibration", "Вибрация" },
            ["settings.debug"] = new[] { "Performance overlay", "Счётчик FPS" },
            ["settings.language"] = new[] { "Language", "Язык" },
            ["settings.name"] = new[] { "Hunter name", "Имя охотника" },
            ["name.prefix"] = new[] { "Hunter", "Охотник" },

            // ----- pause -----
            ["pause.title"] = new[] { "PAUSED", "ПАУЗА" },
            ["pause.resume"] = new[] { "RESUME", "ПРОДОЛЖИТЬ" },
            ["pause.quit"] = new[] { "QUIT RUN", "ВЫЙТИ ИЗ ЗАБЕГА" },
        };
    }
}
