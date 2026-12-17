using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Mystie
{
    public static class LanguageSettings
    {
        public static Action<Locale> onLocaleSet;

        public const string LOCALE_KEY = "locale";

        public static int LoadLocale()
        {
            //Get locale code
            string localeCode = PlayerPrefs.GetString(LOCALE_KEY);

            //Find locale index
            int localeIndex = 0;
            for (int i = 0; i < LocalizationSettings.AvailableLocales.Locales.Count; ++i)
            {
                Locale locale = LocalizationSettings.AvailableLocales.Locales[i];
                if (locale.Identifier.Code == localeCode)
                {
                    localeIndex = i;
                    LocalizationSettings.SelectedLocale = locale;
                    return localeIndex;
                }
            }

            //If locale was not found, reset locale to default
            LocaleSelected(localeIndex);
            return localeIndex;
        }

        public static void LocaleSelected(int index)
        {
            if (index < 0 || index >= LocalizationSettings.AvailableLocales.Locales.Count)
            {
                Debug.LogWarning("Locale at index " + index + " not found.");
                return;
            }

            Locale locale = LocalizationSettings.AvailableLocales.Locales[index];
            string localeCode = locale.Identifier.Code;
            PlayerPrefs.SetString(LOCALE_KEY, localeCode);
            PlayerPrefs.Save(); // browsers give Unity no reliable quit event, so flush explicitly (WebGL)

            LocalizationSettings.SelectedLocale = locale;
            onLocaleSet?.Invoke(locale);
        }
    }
}
