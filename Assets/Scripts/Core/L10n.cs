using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Thin static helper wrapping Unity Localization (com.unity.localization) StringDatabase
    /// and SelectedLocale. Never maintains hand-rolled locale state: LocalizationSettings.SelectedLocale
    /// is always the single source of truth.
    /// </summary>
    public static class L10n
    {
        public const string DefaultTable = "GameStrings";

        private static bool _subscribed;

        public static event Action LocaleChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            if (_subscribed)
            {
                LocalizationSettings.SelectedLocaleChanged -= HandleSelectedLocaleChanged;
                _subscribed = false;
            }
            LocaleChanged = null;
        }

        public static void EnsureInitialized()
        {
            if (!LocalizationSettings.HasSettings) return;

            var init = LocalizationSettings.InitializationOperation;
            if (init.IsValid() && !init.IsDone)
            {
                init.WaitForCompletion();
            }

            if (!_subscribed)
            {
                LocalizationSettings.SelectedLocaleChanged += HandleSelectedLocaleChanged;
                _subscribed = true;
            }
        }

        public static string CurrentCode
        {
            get
            {
                EnsureInitialized();
                var loc = LocalizationSettings.SelectedLocale;
                return loc != null ? loc.Identifier.Code : "ja";
            }
        }

        public static bool IsEnglish => CurrentCode.StartsWith("en", StringComparison.OrdinalIgnoreCase);

        public static bool SetLocale(string code)
        {
            if (string.IsNullOrEmpty(code) || !LocalizationSettings.HasSettings) return false;
            EnsureInitialized();

            var locales = LocalizationSettings.AvailableLocales;
            if (locales == null) return false;

            Locale target = locales.GetLocale(new LocaleIdentifier(code));
            if (target == null) return false;

            if (LocalizationSettings.SelectedLocale != target)
            {
                LocalizationSettings.SelectedLocale = target;
            }
            return true;
        }

        public static void ToggleLocale()
        {
            SetLocale(IsEnglish ? "ja" : "en");
        }

        public static string Get(string key, string fallback = "")
        {
            if (string.IsNullOrEmpty(key)) return fallback;
            if (!LocalizationSettings.HasSettings) return !string.IsNullOrEmpty(fallback) ? fallback : key;

            EnsureInitialized();
            string val = LocalizationSettings.StringDatabase.GetLocalizedString(DefaultTable, key);
            if (string.IsNullOrEmpty(val) || val.StartsWith("No translation found", StringComparison.Ordinal))
            {
                return !string.IsNullOrEmpty(fallback) ? fallback : key;
            }
            return val;
        }

        public static string Format(string key, string fallbackFmt, params object[] args)
        {
            string fmt = Get(key, fallbackFmt);
            if (args == null || args.Length == 0) return fmt;
            try
            {
                return string.Format(CultureInfo.InvariantCulture, fmt, args);
            }
            catch (FormatException)
            {
                return fmt;
            }
        }

        private static void HandleSelectedLocaleChanged(Locale newLocale)
        {
            LocaleChanged?.Invoke();
        }
    }
}
