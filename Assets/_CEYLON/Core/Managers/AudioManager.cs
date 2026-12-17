using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Ceylon.Core
{
    [AutoStaticsCleanup]
    public sealed partial class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private AudioSource musicSource;
        private AudioSource effectsSource;
        private AudioSource ambienceSource;

        private SettingsManager settingsManager;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;

            musicSource = CreateSource("Music", true);
            effectsSource = CreateSource("Effects", false);
            ambienceSource = CreateSource("Ambience", true);

            Debug.Log("[CEYLON] Audio Manager initialized.");
        }

        private void Start()
        {
            settingsManager = SettingsManager.Instance;

            if (settingsManager != null)
                settingsManager.SettingsChanged += ApplyVolumes;

            ApplyVolumes();
        }

        private AudioSource CreateSource(string sourceName, bool loop)
        {
            var child = new GameObject(sourceName);

            child.transform.SetParent(transform, false);

            var source = child.AddComponent<AudioSource>();

            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;

            return source;
        }

        public void ApplyVolumes()
        {
            var manager = SettingsManager.Instance;

            if (manager == null)
                return;

            var settings = manager.Settings;

            AudioListener.volume =
                Mathf.Clamp01(settings.masterVolume);

            musicSource.volume =
                Mathf.Clamp01(settings.musicVolume);

            effectsSource.volume =
                Mathf.Clamp01(settings.effectsVolume);

            ambienceSource.volume =
                Mathf.Clamp01(settings.ambienceVolume);
        }

        public void PlayMusic(AudioClip clip)
        {
            if (clip == null)
                return;

            if (musicSource.clip == clip && musicSource.isPlaying)
                return;

            musicSource.clip = clip;
            musicSource.Play();
        }

        public void PlayEffect(AudioClip clip)
        {
            if (clip != null)
                effectsSource.PlayOneShot(clip);
        }

        public void PlayAmbience(AudioClip clip)
        {
            if (clip == null)
                return;

            ambienceSource.clip = clip;
            ambienceSource.Play();
        }

        public void StopMusic()
        {
            musicSource.Stop();
        }

        public void StopAmbience()
        {
            ambienceSource.Stop();
        }

        private void OnDestroy()
        {
            if (settingsManager != null)
                settingsManager.SettingsChanged -= ApplyVolumes;

            if (Instance == this)
                Instance = null;
        }
    }
}
