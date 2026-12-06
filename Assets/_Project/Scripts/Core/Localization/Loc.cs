using System;
using System.Collections.Generic;

namespace CSManager.Core.Localization
{
    public enum GameLanguage
    {
        Ru = 0,
        En = 1
    }

    /// <summary>
    /// Lightweight pure-C# localization registry supporting runtime language switching
    /// while preserving standard English Counter-Strike terminology across all locales.
    /// </summary>
    public static class Loc
    {
        private static readonly Dictionary<GameLanguage, Dictionary<string, string>> Tables =
            new Dictionary<GameLanguage, Dictionary<string, string>>();

        private static GameLanguage _currentLanguage = GameLanguage.Ru;
        private static bool _initialized;

        public static event Action<GameLanguage> LanguageChanged;

        public static GameLanguage CurrentLanguage
        {
            get
            {
                EnsureInitialized();
                return _currentLanguage;
            }
            set
            {
                EnsureInitialized();
                if (_currentLanguage == value)
                {
                    return;
                }
                _currentLanguage = value;
                LanguageChanged?.Invoke(_currentLanguage);
            }
        }

        public static void SetLanguage(GameLanguage lang)
        {
            CurrentLanguage = lang;
        }

        public static void ToggleLanguage()
        {
            CurrentLanguage = CurrentLanguage == GameLanguage.Ru ? GameLanguage.En : GameLanguage.Ru;
        }

        public static string LanguageCode => CurrentLanguage == GameLanguage.Ru ? "RU" : "EN";

        public static string Get(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return string.Empty;
            }

            EnsureInitialized();

            if (Tables.TryGetValue(_currentLanguage, out Dictionary<string, string> dict) &&
                dict.TryGetValue(key, out string localized))
            {
                return localized;
            }

            if (Tables.TryGetValue(GameLanguage.En, out Dictionary<string, string> enDict) &&
                enDict.TryGetValue(key, out string enFallback))
            {
                return enFallback;
            }

            return key;
        }

        public static string Format(string key, params object[] args)
        {
            string pattern = Get(key);
            if (args == null || args.Length == 0)
            {
                return pattern;
            }

            try
            {
                return string.Format(pattern, args);
            }
            catch (FormatException)
            {
                return pattern;
            }
        }

        public static void RegisterTable(GameLanguage language, Dictionary<string, string> entries)
        {
            if (entries == null) return;
            if (!Tables.TryGetValue(language, out Dictionary<string, string> target))
            {
                target = new Dictionary<string, string>(StringComparer.Ordinal);
                Tables[language] = target;
            }

            foreach (KeyValuePair<string, string> kv in entries)
            {
                target[kv.Key] = kv.Value;
            }
        }

        private static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            UiTranslations.RegisterAll();
        }
    }
}
