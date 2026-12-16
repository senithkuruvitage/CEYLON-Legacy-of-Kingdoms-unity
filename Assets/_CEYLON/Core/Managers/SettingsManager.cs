using System;
using System.IO;
using UnityEngine;

namespace Ceylon.Core
{
    public sealed class SettingsManager : MonoBehaviour
    {
        public static SettingsManager Instance
        {
            get;
            private set;
        }

        public GameSettings Settings
        {
            get;
            private set;
        } = new GameSettings();

        public event Action SettingsChanged;

        private string SettingsPath =>
            Path.Combine(
                Application.persistentDataPath,
                "settings.json"
            );

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;

            LoadSettings();
        }

        private void Start()
        {
            ApplySettings();
        }

        public void LoadSettings()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    Settings = JsonUtility.FromJson<GameSettings>(
                        File.ReadAllText(SettingsPath)
                    ) ?? new GameSettings();
                }

                Debug.Log("[CEYLON] Settings loaded.");
            }
            catch (Exception exception)
            {
                Settings = new GameSettings();

                Debug.LogWarning(
                    $"[CEYLON] Settings load failed: {exception.Message}"
                );
            }
        }

        public void SaveSettings()
        {
            try
            {
                File.WriteAllText(
                    SettingsPath,
                    JsonUtility.ToJson(Settings, true)
                );

                Debug.Log("[CEYLON] Settings saved.");
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"[CEYLON] Settings save failed: {exception.Message}"
                );
            }
        }

        public void ApplySettings()
        {
            var performance = PerformanceManager.Instance;

            if (performance != null)
            {
                performance.ApplyPreset(Settings.graphicsPreset);

                performance.ApplyFrameRate(
                    Settings.targetFrameRate,
                    Settings.vSync
                );
            }

            AudioListener.volume =
                Mathf.Clamp01(Settings.masterVolume);

            SettingsChanged?.Invoke();

            Debug.Log("[CEYLON] Settings applied.");
        }

        public void SetGraphicsPreset(GraphicsPreset preset)
        {
            Settings.graphicsPreset = preset;

            Settings.targetFrameRate = preset switch
            {
                GraphicsPreset.Low => 30,
                GraphicsPreset.Medium => 60,
                GraphicsPreset.High => 60,
                GraphicsPreset.Ultra => -1,
                _ => 30
            };

            ApplySettings();
            SaveSettings();
        }

        public void ResetSettings()
        {
            Settings = new GameSettings();

            ApplySettings();
            SaveSettings();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
