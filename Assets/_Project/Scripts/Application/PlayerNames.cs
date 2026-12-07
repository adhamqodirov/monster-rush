using System.Linq;

namespace MonsterRush.Application
{
    /// <summary>Display-name rules shared by the settings screen and the online flow (the server applies the same rules).</summary>
    public static class PlayerNames
    {
        public const int MaxLength = 16;

        /// <summary>Trims, removes control characters and markup brackets, caps the length. Null when nothing is left.</summary>
        public static string Clean(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            string cleaned = new string(name.Where(c => !char.IsControl(c) && c != '<' && c != '>').ToArray()).Trim();
            if (cleaned.Length > MaxLength)
            {
                cleaned = cleaned.Substring(0, MaxLength).TrimEnd();
            }

            return cleaned.Length == 0 ? null : cleaned;
        }

        /// <summary>A default nickname such as "Hunter 4821" / "Охотник 4821" (number 1000-9999).</summary>
        public static string Generate(int number) => Loc.T("name.prefix") + " " + (1000 + (number & int.MaxValue) % 9000);
    }
}
