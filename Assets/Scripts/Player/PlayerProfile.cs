using UnityEngine;

namespace Rimbara.Player
{
    /// <summary>
    /// The volunteer name the player chooses when a new run begins. Stored on
    /// its own PlayerPrefs key so it survives mission saves, replay and a
    /// cleared checkpoint.
    /// </summary>
    public static class PlayerProfile
    {
        public const string NamePrefKey = "Rimbara.PlayerName";
        public const string DefaultName = "RELAWAN";
        public const int MaxNameLength = 16;

        public static bool HasName => !string.IsNullOrEmpty(PlayerPrefs.GetString(NamePrefKey, string.Empty));

        public static string Name
        {
            get
            {
                string saved = PlayerPrefs.GetString(NamePrefKey, string.Empty);
                return string.IsNullOrEmpty(saved) ? DefaultName : saved;
            }
        }

        public static string Sanitize(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return string.Empty;
            string trimmed = value.Trim();
            if (trimmed.Length > MaxNameLength) trimmed = trimmed.Substring(0, MaxNameLength).TrimEnd();
            return trimmed;
        }

        public static bool TrySave(string value)
        {
            string sanitized = Sanitize(value);
            if (string.IsNullOrEmpty(sanitized)) return false;
            PlayerPrefs.SetString(NamePrefKey, sanitized);
            PlayerPrefs.Save();
            return true;
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(NamePrefKey);
            PlayerPrefs.Save();
        }
    }
}
