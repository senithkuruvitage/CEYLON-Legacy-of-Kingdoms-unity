using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Ceylon.Core;

namespace Ceylon.UI
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class MainMenuAudioController : MonoBehaviour
    {
        [Header("Main Theme")]
        [SerializeField] private AudioClip mainTheme;

        [SerializeField, Range(0f, 1f)]
        private float musicVolume = 0.65f;

        [Header("Environmental Audio")]
        [SerializeField] private AudioClip oceanAmbience;
        [SerializeField] private AudioClip windAmbience;
        [SerializeField] private AudioClip shipAmbience;
        [SerializeField] private AudioClip templeBell;

        [SerializeField, Range(0f, 1f)]
        private float oceanVolume = 0.30f;

        [SerializeField, Range(0f, 1f)]
        private float windVolume = 0.15f;

        [SerializeField, Range(0f, 1f)]
        private float shipVolume = 0.10f;

        [SerializeField, Range(0f, 1f)]
        private float templeVolume = 0.15f;

        [Header("UI Audio")]
        [SerializeField] private AudioClip hoverSound;
        [SerializeField] private AudioClip clickSound;
        [SerializeField] private AudioClip transitionSound;

        [SerializeField, Range(0f, 1f)]
        private float hoverVolume = 0.20f;

        [SerializeField, Range(0f, 1f)]
        private float clickVolume = 0.35f;

        [SerializeField, Range(0f, 1f)]
        private float transitionVolume = 0.30f;

        [Header("Audio Behaviour")]
        [SerializeField, Min(0.1f)]
        private float fadeDuration = 3f;

        [SerializeField]
        private bool pauseWhenUnfocused = true;

        [SerializeField]
        private Vector2 templeBellInterval =
            new Vector2(35f, 80f);

        private AudioSource musicSource;
        private AudioSource oceanSource;
        private AudioSource windSource;
        private AudioSource shipSource;
        private AudioSource templeSource;
        private AudioSource uiSource;

        private GameObject audioRoot;
        private VisualElement root;
        private SettingsManager settingsManager;

        private readonly List<AudioSource> sources =
            new List<AudioSource>();

        private float fade;
        private float nextBellTime;
        private float nextHoverTime;
        private bool paused;
        private Button lastHoveredButton;

        private void OnEnable()
        {
            fade = 0f;
            paused = false;
            lastHoveredButton = null;
            nextHoverTime = 0f;

            audioRoot = new GameObject("Main Menu Audio");
            audioRoot.transform.SetParent(transform, false);

            musicSource = CreateSource(
                "Historical Theme", mainTheme, true);

            oceanSource = CreateSource(
                "Ocean Waves", oceanAmbience, true);

            windSource = CreateSource(
                "Natural Wind", windAmbience, true);

            shipSource = CreateSource(
                "Wooden Ships", shipAmbience, true);

            templeSource = CreateSource(
                "Temple Bells", null, false);

            uiSource = CreateSource(
                "UI Sounds", null, false);

            root = GetComponent<UIDocument>()
                .rootVisualElement;

            if (root != null)
            {
                root.RegisterCallback<PointerOverEvent>(
                    OnPointerOver);

                root.RegisterCallback<PointerOutEvent>(
                    OnPointerOut);

                root.RegisterCallback<ClickEvent>(
                    OnButtonClick,
                    TrickleDown.TrickleDown);

                root.RegisterCallback<NavigationSubmitEvent>(
                    OnNavigationSubmit,
                    TrickleDown.TrickleDown);
            }

            BindSettings();
            ApplyVolumes();

            PlayLoop(musicSource);
            PlayLoop(oceanSource);
            PlayLoop(windSource);
            PlayLoop(shipSource);

            ScheduleTempleBell();

            Debug.Log(
                "[CEYLON AUDIO] Main Menu audio initialized."
            );
        }

        private AudioSource CreateSource(
            string sourceName,
            AudioClip clip,
            bool loop)
        {
            GameObject child = new GameObject(sourceName);

            child.transform.SetParent(
                audioRoot.transform, false);

            AudioSource source =
                child.AddComponent<AudioSource>();

            source.clip = clip;
            source.loop = loop;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            source.dopplerLevel = 0f;

            sources.Add(source);

            return source;
        }

        private void BindSettings()
        {
            if (settingsManager == SettingsManager.Instance)
                return;

            if (settingsManager != null)
                settingsManager.SettingsChanged -= ApplyVolumes;

            settingsManager = SettingsManager.Instance;

            if (settingsManager != null)
                settingsManager.SettingsChanged += ApplyVolumes;
        }

        private void PlayLoop(AudioSource source)
        {
            if (source != null && source.clip != null)
                source.Play();
        }

        private void Update()
        {
            BindSettings();

            if (paused)
                return;

            fade = Mathf.MoveTowards(
                fade,
                1f,
                Time.unscaledDeltaTime /
                Mathf.Max(0.1f, fadeDuration)
            );

            ApplyVolumes();

            if (Time.unscaledTime >= nextBellTime)
            {
                if (templeBell != null)
                    templeSource.PlayOneShot(templeBell);

                ScheduleTempleBell();
            }
        }

        private void ApplyVolumes()
        {
            GameSettings settings =
                settingsManager != null
                    ? settingsManager.Settings
                    : null;

            float music = Mathf.Clamp01(
                settings?.musicVolume ?? 0.7f);

            float ambience = Mathf.Clamp01(
                settings?.ambienceVolume ?? 0.7f);

            float effects = Mathf.Clamp01(
                settings?.effectsVolume ?? 0.8f);

            if (settings != null)
            {
                AudioListener.volume =
                    Mathf.Clamp01(settings.masterVolume);
            }

            musicSource.volume =
                musicVolume * music * fade;

            oceanSource.volume =
                oceanVolume * ambience * fade;

            windSource.volume =
                windVolume * ambience * fade;

            shipSource.volume =
                shipVolume * ambience * fade;

            templeSource.volume =
                templeVolume * ambience * fade;

            uiSource.volume = effects;
        }

        private void ScheduleTempleBell()
        {
            float min = Mathf.Max(
                1f, templeBellInterval.x);

            float max = Mathf.Max(
                min, templeBellInterval.y);

            nextBellTime = Time.unscaledTime +
                Random.Range(min, max);
        }

        private Button FindButton(object target)
        {
            VisualElement element =
                target as VisualElement;

            while (element != null)
            {
                if (element is Button button)
                    return button;

                element = element.parent;
            }

            return null;
        }

        private void OnPointerOver(PointerOverEvent evt)
        {
            Button button = FindButton(evt.target);

            if (button == null ||
                !button.enabledInHierarchy ||
                button == lastHoveredButton)
                return;

            lastHoveredButton = button;

            if (Time.unscaledTime < nextHoverTime)
                return;

            nextHoverTime = Time.unscaledTime + 0.08f;

            PlayUISound(hoverSound, hoverVolume);
        }

        private void OnPointerOut(PointerOutEvent evt)
        {
            Button previous = FindButton(evt.target);

            if (previous == lastHoveredButton)
                lastHoveredButton = null;
        }

        private void OnButtonClick(ClickEvent evt)
        {
            PlayButtonSound(FindButton(evt.target));
        }

        private void OnNavigationSubmit(
            NavigationSubmitEvent evt)
        {
            PlayButtonSound(FindButton(evt.target));
        }

        private void PlayButtonSound(Button button)
        {
            if (button != null && button.enabledInHierarchy)
                PlayUISound(clickSound, clickVolume);
        }

        private void PlayUISound(
            AudioClip clip,
            float volume)
        {
            if (clip != null && uiSource != null && !paused)
                uiSource.PlayOneShot(clip, volume);
        }

        public void PlayTransitionSound()
        {
            PlayUISound(
                transitionSound, transitionVolume);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!pauseWhenUnfocused)
                return;

            paused = !hasFocus;

            foreach (AudioSource source in sources)
            {
                if (source == null)
                    continue;

                if (paused)
                    source.Pause();
                else
                    source.UnPause();
            }

            if (hasFocus)
                ScheduleTempleBell();
        }

        private void OnDisable()
        {
            if (root != null)
            {
                root.UnregisterCallback<PointerOverEvent>(
                    OnPointerOver);

                root.UnregisterCallback<PointerOutEvent>(
                    OnPointerOut);

                root.UnregisterCallback<ClickEvent>(
                    OnButtonClick,
                    TrickleDown.TrickleDown);

                root.UnregisterCallback<NavigationSubmitEvent>(
                    OnNavigationSubmit,
                    TrickleDown.TrickleDown);
            }

            if (settingsManager != null)
                settingsManager.SettingsChanged -= ApplyVolumes;

            settingsManager = null;

            foreach (AudioSource source in sources)
            {
                if (source != null)
                    source.Stop();
            }

            sources.Clear();

            if (audioRoot != null)
                Destroy(audioRoot);

            root = null;
        }
    }
}
