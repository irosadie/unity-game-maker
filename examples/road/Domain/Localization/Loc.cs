using System;

namespace Example.Domain.Localization
{
    public enum Language
    {
        English,
        Indonesian
    }

    /// <summary>
    /// Every word the player reads, by key, in the language chosen in the settings. The same idea as a
    /// strings file per language, kept as one table so a missing translation is seen at once.
    /// </summary>
    public static class Loc
    {
        public static Language Language { get; set; }

        public static string T(string key) => Or(key, key);

        public static string T(string key, params object[] args) => string.Format(T(key), args);

        /// <summary>For names that come from data: what has no entry is shown as it is.</summary>
        public static string Or(string key, string fallback) =>
            Strings.Table.TryGetValue(key, out var entry)
                ? Language == Language.Indonesian ? entry.Id : entry.En
                : fallback;

        /// <summary>Minutes since midnight, written the way each language writes a time.</summary>
        public static string Clock(int minutes) =>
            $"{minutes / 60 % 24:00}{(Language == Language.Indonesian ? "." : ":")}{minutes % 60:00}";
    }
}
