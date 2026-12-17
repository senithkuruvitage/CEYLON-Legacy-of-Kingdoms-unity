using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections;
using UnityEngine;
using Unity.Localization;

namespace Ceylon.Core
{
    [AutoStaticsCleanup]
    public sealed partial class LocalizationManager : MonoBehaviour
    {
        public static LocalizationManager Instance
        {
            get;
            private set;
        }

        public string CurrentLanguage
        {
            get;
            private set;
        } = "en";

        public bool IsReady { get; private set; }

        public event Action<string> LanguageChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
        }

        private IEnumerator Start()
        {
            yield return null;

            if (LocalizationSettings.Instance == null)
            {
                Debug.LogError("[CEYLON] Native Localization Settings missing.");
                yield break;
            }

            IsReady = true;

            string language =
                SettingsManager.Instance != null
                ? SettingsManager.Instance.Settings.language
                : "en";

            if (!SetLanguage(language, false))
            {
                IsReady = false;
                Debug.LogError("[CEYLON] Localization initialization failed.");
                yield break;
            }

            Debug.Log("[CEYLON] Localization Manager initialized.");
        }

        public bool SetLanguage(
            string languageCode,
            bool savePreference = true)
        {
            if (!IsReady)
                return false;

            if (languageCode != "en" &&
                languageCode != "si" &&
                languageCode != "ta")
                return false;

            Locale locale =
                LocalizationSettings.Instance.GetLocale(languageCode);

            if (locale == null)
            {
                Debug.LogWarning(
                    $"[CEYLON] Locale unavailable: {languageCode}"
                );

                return false;
            }

            LocalizationSettings.SelectedLocale = locale;

            CurrentLanguage = languageCode;

            if (savePreference &&
                SettingsManager.Instance != null)
            {
                SettingsManager.Instance.Settings.language =
                    languageCode;

                SettingsManager.Instance.SaveSettings();
            }

            LanguageChanged?.Invoke(languageCode);

            Debug.Log(
                $"[CEYLON] Language: {languageCode}"
            );

            return true;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
