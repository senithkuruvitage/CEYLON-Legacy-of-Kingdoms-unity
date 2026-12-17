using Unity.Scripting.LifecycleManagement;
using System;
using System.IO;
using UnityEngine;

namespace Ceylon.Core
{
    [AutoStaticsCleanup]
    public sealed partial class SettingsManager : MonoBehaviour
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

            ApplyDisplaySettings(
                Settings.screenWidth,
                Settings.screenHeight,
                Settings.fullscreen
            );
        }

        public void LoadSettings()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    Settings = new GameSettings();

                    JsonUtility.FromJsonOverwrite(
                        File.ReadAllText(SettingsPath),
                        Settings
                    );
                }

                if (Settings.screenWidth <= 0)
                    Settings.screenWidth = 1280;

                if (Settings.screenHeight <= 0)
                    Settings.screenHeight = 720;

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

            AudioListener.pause = Settings.muted;

            SettingsChanged?.Invoke();

            Debug.Log("[CEYLON] Settings applied.");
        }

        public void ApplyDisplaySettings(
            int width,
            int height,
            bool fullscreen)
        {
            width = Mathf.Max(640, width);
            height = Mathf.Max(360, height);

            var mode = fullscreen
                ? FullScreenMode.FullScreenWindow
                : FullScreenMode.Windowed;

            if (!Application.isEditor)
            {
                Screen.SetResolution(
                    width,
                    height,
                    mode
                );
            }

            Debug.Log(
                $"[CEYLON] Display: {width}x{height}, {mode}"
            );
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


        // Advanced Audio Settings

        public void SetMasterVolume(float volume)
        {
            Settings.masterVolume = Mathf.Clamp01(volume);
            CommitAudioSettings();
        }

        public void SetMusicVolume(float volume)
        {
            Settings.musicVolume = Mathf.Clamp01(volume);
            CommitAudioSettings();
        }

        public void SetAmbienceVolume(float volume)
        {
            Settings.ambienceVolume = Mathf.Clamp01(volume);
            CommitAudioSettings();
        }

        public void SetEffectsVolume(float volume)
        {
            Settings.effectsVolume = Mathf.Clamp01(volume);
            CommitAudioSettings();
        }

        public void SetAudioVolumes(
            float master,
            float music,
            float ambience,
            float effects)
        {
            Settings.masterVolume = Mathf.Clamp01(master);
            Settings.musicVolume = Mathf.Clamp01(music);
            Settings.ambienceVolume = Mathf.Clamp01(ambience);
            Settings.effectsVolume = Mathf.Clamp01(effects);

            CommitAudioSettings();
        }

        public void SetMuted(bool muted)
        {
            Settings.muted = muted;

            AudioListener.pause = muted;

            SaveSettings();
        }

        public bool IsMuted()
        {
            return Settings.muted;
        }

        public void ResetAudioSettings()
        {
            GameSettings defaults = new GameSettings();

            Settings.masterVolume = defaults.masterVolume;
            Settings.musicVolume = defaults.musicVolume;
            Settings.ambienceVolume = defaults.ambienceVolume;
            Settings.effectsVolume = defaults.effectsVolume;

            Settings.muted = false;

            AudioListener.pause = false;

            CommitAudioSettings();
        }

        private void CommitAudioSettings()
        {
            AudioListener.volume =
                Mathf.Clamp01(Settings.masterVolume);

            SettingsChanged?.Invoke();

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
