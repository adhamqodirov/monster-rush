using System;
using System.Collections.Generic;

namespace MonsterRush.Application
{
    /// <summary>
    /// Tiny localisation facade: string keys to English/Russian tables (<see cref="Strings"/>).
    /// A static class keeps UI code terse; <see cref="Changed"/> lets live screens refresh their text.
    /// </summary>
    public static class Loc
    {
        // Languages whose speakers should get Russian by default (CIS region).
        private static readonly HashSet<string> RussianDefaultCodes = new HashSet<string>
        {
            "ru", "uk", "be", "uz", "kk", "ky", "tg", "tk", "az", "hy", "ka", "mo"
        };

        public static Language Current { get; private set; } = Language.English;

        public static event Action Changed;

        public static void Set(Language language)
        {
            if (language == Current)
            {
                return;
            }

            Current = language;
            Changed?.Invoke();
        }

        /// <summary>Set without raising <see cref="Changed"/> (startup, before any UI exists).</summary>
        public static void SetSilently(Language language) => Current = language;

        /// <summary>Russian for Russian/CIS ISO-639-1 codes ("ru", "uz", ...), otherwise English.</summary>
        public static Language DetectDefault(string isoTwoLetterCode)
        {
            if (!string.IsNullOrEmpty(isoTwoLetterCode) && RussianDefaultCodes.Contains(isoTwoLetterCode.ToLowerInvariant()))
            {
                return Language.Russian;
            }

            return Language.English;
        }

        /// <summary>Translated text for <paramref name="key"/>; a missing key shows the key itself so gaps are visible.</summary>
        public static string T(string key) => T(key, Current);

        public static string T(string key, Language language)
        {
            if (Strings.Table.TryGetValue(key, out string[] values))
            {
                string text = values[(int)language];
                return string.IsNullOrEmpty(text) ? values[0] : text;
            }

            return key;
        }

        public static string F(string key, params object[] args) => string.Format(T(key), args);
    }
}
