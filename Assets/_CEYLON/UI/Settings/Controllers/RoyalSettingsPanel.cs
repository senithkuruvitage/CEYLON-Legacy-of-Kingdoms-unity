using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Ceylon.Core;

namespace Ceylon.UI
{
    public sealed class RoyalSettingsPanel
    {
        private readonly VisualElement root;
        private readonly VisualElement menuScreen;

        private readonly Func<string, string, string, string> translate;

        private readonly Action onClosed;

        private readonly SettingsManager manager;

        private VisualElement overlay;
        private VisualElement panel;

        private StyleEnum<Visibility> savedMenuVisibility;

        private GameSettings draft;

        private bool draftMuted;

        private VisualElement displayConfirmation;
        private Label displayCountdown;

        private IVisualElementScheduledItem displayTimer;

        private float displayDeadline;

        private int previousWidth;
        private int previousHeight;

        private FullScreenMode previousMode;


        public bool IsOpen => overlay != null;

        public RoyalSettingsPanel(
            VisualElement root,
            VisualElement menuScreen,
            Func<string, string, string, string> translate,
            Action onClosed)
        {
            this.root = root;
            this.menuScreen = menuScreen;
            this.translate = translate;
            this.onClosed = onClosed;

            manager = SettingsManager.Instance;
        }

        private string T(string en, string si, string ta)
        {
            return translate(en, si, ta);
        }

        public void Open()
        {
            if (IsOpen || manager == null)
                return;

            draft = JsonUtility.FromJson<GameSettings>(
                JsonUtility.ToJson(manager.Settings)
            );

            draftMuted = manager.IsMuted();


            overlay = new VisualElement();

            overlay.AddToClassList("royal-settings-overlay");

            panel = new VisualElement();

            panel.AddToClassList("royal-settings-fullscreen-art");

            overlay.Add(panel);

            overlay.RegisterCallback<GeometryChangedEvent>(
                OnArtworkGeometryChanged
            );

            root.Add(overlay);

            FitArtwork(overlay.layout.width, overlay.layout.height);

            if (menuScreen != null)
            {
                savedMenuVisibility =
                    menuScreen.style.visibility;

                menuScreen.AddToClassList(
                    "ceylon-settings-suspended"
                );

                menuScreen.style.visibility =
                    Visibility.Hidden;

                menuScreen.SetEnabled(false);
            }

            Render();
        }

        private void Render(string feedback = "")
        {
            panel.Clear();

            var brand = new Label(
                "CEYLON: LEGACY OF KINGDOMS"
            );

            brand.AddToClassList("royal-settings-brand");

            panel.Add(brand);

            var header = new VisualElement();

            header.AddToClassList("royal-settings-header");

            var gear = new VisualElement();
            gear.AddToClassList("royal-settings-gear");

            var title = new Label(T(
                "SETTINGS",
                "සැකසුම්",
                "அமைப்புகள்"
            ));

            title.AddToClassList("royal-settings-title");

            header.Add(gear);
            header.Add(title);

            panel.Add(header);

            var content = new ScrollView();

            content.AddToClassList(
                "royal-settings-content"
            );

            BuildDisplay(AddSection(
                content,
                T("DISPLAY", "තිරය", "திரை")
            ));

            BuildGraphics(AddSection(
                content,
                T("GRAPHICS", "දර්ශන", "வரைகலை")
            ));

            BuildAudio(AddSection(
                content,
                T("AUDIO", "ශබ්ද", "ஒலி")
            ));

            BuildGameplay(AddSection(
                content,
                T(
                    "GAMEPLAY & CAMERA",
                    "ක්‍රීඩාව සහ කැමරාව",
                    "விளையாட்டு மற்றும் கேமரா"
                )
            ));

            BuildLanguage(AddSection(
                content,
                T("LANGUAGE", "භාෂාව", "மொழி")
            ));

            BuildAccessibility(AddSection(
                content,
                T("ACCESSIBILITY", "ප්‍රවේශ පහසුකම්", "அணுகல்தன்மை")
            ));

            panel.Add(content);

            InstallPillarScrollbar(content);

            var status = new Label(feedback);

            status.AddToClassList(
                "royal-settings-status"
            );

            panel.Add(status);

            var footer = new VisualElement();

            footer.AddToClassList(
                "royal-settings-footer"
            );

            AddFooterButton(
                footer,
                T("Reset Defaults", "යළි සකසන්න", "மீட்டமை"),
                ResetDraft
            );

            var applyButton = new Button(Apply)
            {
                text = T("Apply", "යොදන්න", "பயன்படுத்து")
            };

            applyButton.AddToClassList(
                "royal-settings-action"
            );

            applyButton.AddToClassList(
                "royal-settings-apply"
            );

            footer.Add(applyButton);

            AddFooterButton(
                footer,
                T("Back", "ආපසු", "பின்செல்"),
                () => Close()
            );

            panel.Add(footer);
        }

        private void OnArtworkGeometryChanged(
            GeometryChangedEvent evt)
        {
            FitArtwork(
                evt.newRect.width,
                evt.newRect.height
            );
        }

        private void FitArtwork(float width, float height)
        {
            if (panel == null ||
                float.IsNaN(width) ||
                float.IsNaN(height) ||
                width <= 0f ||
                height <= 0f)
                return;

            float factor = Mathf.Min(
                width / 1672f,
                height / 941f
            );

            panel.style.scale = new Scale(
                new Vector3(factor, factor, 1f)
            );
        }

        private void AddFooterButton(
            VisualElement container,
            string title,
            Action callback,
            bool primary = false)
        {
            var button = new Button(callback);

            button.text = title;

            button.AddToClassList("royal-settings-action");

            if (primary)
                button.AddToClassList("royal-settings-apply");

            container.Add(button);
        }

        private VisualElement AddSection(
            VisualElement parent,
            string title)
        {
            var section = new VisualElement();

            section.AddToClassList(
                "royal-settings-section"
            );

            var heading = new Label(title);

            heading.AddToClassList(
                "royal-settings-category-title"
            );

            section.Add(heading);

            parent.Add(section);

            return section;
        }

        private VisualElement AddRow(
            VisualElement parent,
            string title)
        {
            var row = new VisualElement();

            row.AddToClassList("royal-settings-row");

            var label = new Label(title);

            label.AddToClassList("royal-settings-label");

            row.Add(label);

            parent.Add(row);

            return row;
        }

        private void AddChoiceGroup(
            VisualElement parent,
            string title,
            List<string> choices,
            int index,
            Action<int> callback)
        {
            var row = AddRow(parent, title);

            row.AddToClassList("royal-settings-choice-row");

            var group = new VisualElement();

            group.AddToClassList(
                "royal-settings-choice-group"
            );

            var buttons = new List<Button>();

            int selectedIndex = Mathf.Clamp(
                index, 0, choices.Count - 1
            );

            for (int i = 0; i < choices.Count; i++)
            {
                int option = i;

                var button = new Button();

                button.AddToClassList(
                    "royal-settings-choice"
                );

                var check = new VisualElement
                {
                    pickingMode = PickingMode.Ignore
                };

                check.AddToClassList(
                    "royal-settings-choice-check"
                );

                var label = new Label(choices[i])
                {
                    pickingMode = PickingMode.Ignore
                };

                label.AddToClassList(
                    "royal-settings-choice-label"
                );

                button.Add(check);
                button.Add(label);

                button.EnableInClassList(
                    "royal-settings-choice-selected",
                    i == selectedIndex
                );

                button.clicked += () =>
                {
                    for (int j = 0; j < buttons.Count; j++)
                    {
                        buttons[j].EnableInClassList(
                            "royal-settings-choice-selected",
                            j == option
                        );
                    }

                    callback(option);
                };

                buttons.Add(button);

                group.Add(button);
            }

            row.Add(group);
        }

        private void AddToggle(
            VisualElement parent,
            string title,
            bool value,
            Action<bool> callback)
        {
            AddChoiceGroup(
                parent,
                title,
                new List<string>
                {
                    T("Enabled", "සක්‍රීය", "இயக்கப்பட்டது"),
                    T("Disabled", "අක්‍රීය", "முடக்கப்பட்டது")
                },
                value ? 0 : 1,
                index => callback(index == 0)
            );
        }

        private void AddVolume(
            VisualElement parent,
            string title,
            float value,
            Action<float> callback)
        {
            var row = AddRow(parent, title);

            var slider = new Slider(0f, 1f);

            slider.value = Mathf.Clamp01(value);

            slider.AddToClassList("royal-settings-field");

            var percentage = new Label(
                $"{Mathf.RoundToInt(slider.value * 100)}%"
            );

            percentage.AddToClassList("royal-settings-value");

            slider.RegisterValueChangedCallback(evt =>
            {
                callback(evt.newValue);

                percentage.text =
                    $"{Mathf.RoundToInt(evt.newValue * 100)}%";
            });

            row.Add(slider);
            row.Add(percentage);
        }

        private void InstallPillarScrollbar(ScrollView content)
        {
            content.verticalScrollerVisibility =
                ScrollerVisibility.Hidden;

            content.horizontalScrollerVisibility =
                ScrollerVisibility.Hidden;

            var scrollbar = new Slider(
                0f,
                1f,
                SliderDirection.Vertical
            );

            scrollbar.inverted = true;

            scrollbar.AddToClassList(
                "royal-pillar-scroll"
            );

            var track = new VisualElement
            {
                pickingMode = PickingMode.Ignore
            };

            track.AddToClassList("royal-pillar-scroll-track");

            panel.Add(track);
            panel.Add(scrollbar);

            scrollbar.RegisterValueChangedCallback(evt =>
            {
                content.scrollOffset = new Vector2(
                    content.scrollOffset.x,
                    evt.newValue
                );
            });

            content.verticalScroller.valueChanged += value =>
            {
                scrollbar.SetValueWithoutNotify(value);
            };

            void SyncRange()
            {
                float total =
                    content.contentContainer.layout.height;

                float visible =
                    content.contentViewport.layout.height;

                if (float.IsNaN(total) ||
                    float.IsNaN(visible) ||
                    visible <= 0f)
                    return;

                float range = Mathf.Max(
                    0f,
                    total - visible
                );

                scrollbar.highValue =
                    Mathf.Max(1f, range);

                scrollbar.SetValueWithoutNotify(
                    content.scrollOffset.y
                );

                var visibility = range > 0.5f
                    ? DisplayStyle.Flex
                    : DisplayStyle.None;

                scrollbar.style.display = visibility;
                track.style.display = visibility;
            }

            content.contentContainer
                .RegisterCallback<GeometryChangedEvent>(
                    evt => SyncRange()
                );

            content.contentViewport
                .RegisterCallback<GeometryChangedEvent>(
                    evt => SyncRange()
                );

            content.schedule.Execute(SyncRange)
                .StartingIn(50);
        }

        private void BuildGraphics(VisualElement content)
        {
            AddChoiceGroup(
                content,
                T("Graphics Quality", "දර්ශන ගුණාත්මකභාවය", "வரைகலை தரம்"),
                new List<string>
                {
                    T("Low", "අඩු", "குறைந்த"),
                    T("Medium", "මධ්‍යම", "நடுத்தர"),
                    T("High", "ඉහළ", "உயர்"),
                    T("Ultra", "ඉතා ඉහළ", "மிக உயர்ந்த")
                },
                (int)draft.graphicsPreset,
                index => draft.graphicsPreset =
                    (GraphicsPreset)index
            );

            var fpsValues = new List<int>
            {
                30, 60, 120, -1
            };

            if (!fpsValues.Contains(draft.targetFrameRate))
                fpsValues.Insert(0, draft.targetFrameRate);

            var fpsLabels = new List<string>();

            foreach (int fps in fpsValues)
            {
                fpsLabels.Add(
                    fps == -1
                        ? T("Unlimited", "සීමාවක් නැත", "வரம்பற்றது")
                        : $"{fps} FPS"
                );
            }

            AddChoiceGroup(
                content,
                "FPS Limit",
                fpsLabels,
                fpsValues.IndexOf(draft.targetFrameRate),
                index => draft.targetFrameRate =
                    fpsValues[index]
            );

            AddToggle(
                content,
                "VSync",
                draft.vSync,
                value => draft.vSync = value
            );
        }

        private void BuildDisplay(VisualElement content)
        {
            var resolutions = new List<Vector2Int>
            {
                new Vector2Int(1280, 720)
            };

            var desktop = Screen.currentResolution;

            if (desktop.width >= 1600 &&
                desktop.height >= 900)
            {
                resolutions.Add(
                    new Vector2Int(1600, 900)
                );
            }

            if (desktop.width >= 1920 &&
                desktop.height >= 1080)
            {
                resolutions.Add(
                    new Vector2Int(1920, 1080)
                );
            }

            var current = new Vector2Int(
                draft.screenWidth,
                draft.screenHeight
            );

            if (!resolutions.Contains(current))
                resolutions.Add(current);

            var labels = new List<string>();

            foreach (var resolution in resolutions)
            {
                labels.Add(
                    $"{resolution.x} x {resolution.y}"
                );
            }

            AddChoiceGroup(
                content,
                T(
                    "Resolution",
                    "තිර විභේදනය",
                    "திரை தெளிவுத்திறன்"
                ),
                labels,
                resolutions.IndexOf(current),
                index =>
                {
                    draft.screenWidth = resolutions[index].x;
                    draft.screenHeight = resolutions[index].y;
                }
            );

            AddChoiceGroup(
                content,
                T(
                    "Display Mode",
                    "තිර ආකාරය",
                    "திரை முறை"
                ),
                new List<string>
                {
                    T("Fullscreen", "සම්පූර්ණ තිරය", "முழுத்திரை"),
                    T("Windowed", "කවුළු ආකාරය", "சாளரம்")
                },
                draft.fullscreen ? 0 : 1,
                index => draft.fullscreen = index == 0
            );
        }

        private void BuildAudio(VisualElement content)
        {
            AddVolume(
                content,
                T("Master Volume", "ප්‍රධාන ශබ්දය", "முதன்மை ஒலி"),
                draft.masterVolume,
                value => draft.masterVolume = value
            );

            AddVolume(
                content,
                T("Music", "සංගීතය", "இசை"),
                draft.musicVolume,
                value => draft.musicVolume = value
            );

            AddVolume(
                content,
                T("Sound Effects", "ශබ්ද ප්‍රයෝග", "ஒலி விளைவுகள்"),
                draft.effectsVolume,
                value => draft.effectsVolume = value
            );

            AddVolume(
                content,
                T("Ambience", "පරිසර ශබ්ද", "சுற்றுப்புற ஒலி"),
                draft.ambienceVolume,
                value => draft.ambienceVolume = value
            );

            AddToggle(
                content,
                T("Mute", "නිහඬ කරන්න", "ஒலியை முடக்கு"),
                draftMuted,
                value => draftMuted = value
            );
        }

        private void AddSpeed(
            VisualElement parent,
            string title,
            float minimum,
            float maximum,
            float value,
            Action<float> callback)
        {
            var row = AddRow(parent, title);

            var slider = new Slider(
                minimum,
                maximum
            );

            slider.value = Mathf.Clamp(
                value,
                minimum,
                maximum
            );

            slider.AddToClassList(
                "royal-settings-field"
            );

            var number = new Label(
                slider.value.ToString("0.0")
            );

            number.AddToClassList(
                "royal-settings-value"
            );

            slider.RegisterValueChangedCallback(evt =>
            {
                callback(evt.newValue);

                number.text = evt.newValue.ToString("0.0");
            });

            row.Add(slider);
            row.Add(number);
        }

        private void BuildGameplay(VisualElement content)
        {
            AddSpeed(
                content,
                T(
                    "Camera Movement Speed",
                    "කැමරා චලන වේගය",
                    "கேமரா நகர்வு வேகம்"
                ),
                5f,
                35f,
                draft.cameraMoveSpeed,
                value => draft.cameraMoveSpeed = value
            );

            AddSpeed(
                content,
                T(
                    "Camera Zoom Speed",
                    "කැමරා විශාලන වේගය",
                    "கேமரா பெரிதாக்கும் வேகம்"
                ),
                2f,
                25f,
                draft.cameraZoomSpeed,
                value => draft.cameraZoomSpeed = value
            );
        }

        private void BuildAccessibility(VisualElement content)
        {
            AddToggle(
                content,
                T(
                    "Menu Animations",
                    "මෙනු සජීවීකරණ",
                    "பட்டி அசைவூட்டம்"
                ),
                draft.uiAnimations,
                value => draft.uiAnimations = value
            );

            AddChoiceGroup(
                content,
                T(
                    "Cursor Style",
                    "මවුස් සලකුණ",
                    "சுட்டி வடிவம்"
                ),
                new List<string>
                {
                    T("Royal", "රාජකීය", "அரச"),
                    T("Simple", "සරල", "எளிய")
                },
                draft.useRoyalCursor ? 0 : 1,
                index => draft.useRoyalCursor = index == 0
            );
        }

        private void BuildLanguage(VisualElement content)
        {
            var codes = new List<string>
            {
                "en", "si", "ta"
            };

            AddChoiceGroup(
                content,
                T("Game Language", "ක්‍රීඩාවේ භාෂාව", "விளையாட்டு மொழி"),
                new List<string>
                {
                    "English",
                    "සිංහල",
                    "தமிழ்"
                },
                codes.IndexOf(draft.language),
                index => draft.language = codes[index]
            );
        }

        private void Apply()
        {
            if (displayConfirmation != null)
                return;

            var current = manager.Settings;

            bool displayChanged =
                current.screenWidth != draft.screenWidth ||
                current.screenHeight != draft.screenHeight ||
                current.fullscreen != draft.fullscreen;

            if (displayChanged)
            {
                BeginDisplayPreview();
                return;
            }

            CommitDraft();
        }

        private void BeginDisplayPreview()
        {
            previousWidth = Screen.width;
            previousHeight = Screen.height;
            previousMode = Screen.fullScreenMode;

            foreach (var child in panel.Children())
                child.SetEnabled(false);

            displayConfirmation = new VisualElement();

            displayConfirmation.AddToClassList(
                "royal-display-confirm-overlay"
            );

            var window = new VisualElement();

            window.AddToClassList(
                "royal-display-confirm-window"
            );

            var title = new Label(T(
                "Keep display changes?",
                "තිර වෙනස්කම් තබාගන්නද?",
                "திரை மாற்றங்களை வைத்திருக்கவா?"
            ));

            title.AddToClassList(
                "royal-display-confirm-title"
            );

            window.Add(title);

            displayCountdown = new Label();

            displayCountdown.AddToClassList(
                "royal-display-confirm-countdown"
            );

            window.Add(displayCountdown);

            var buttons = new VisualElement();

            buttons.AddToClassList(
                "royal-display-confirm-buttons"
            );

            var revert = new Button(() =>
                CancelDisplayPreview(true))
            {
                text = T(
                    "Revert", "ආපසු හරවන්න", "மீட்டமை"
                )
            };

            revert.AddToClassList("royal-settings-action");

            var keep = new Button(ConfirmDisplay)
            {
                text = T(
                    "Keep Changes",
                    "වෙනස්කම් තබාගන්න",
                    "மாற்றங்களை வைத்திரு"
                )
            };

            keep.AddToClassList("royal-settings-action");
            keep.AddToClassList("royal-settings-apply");

            buttons.Add(revert);
            buttons.Add(keep);

            window.Add(buttons);

            displayConfirmation.Add(window);
            panel.Add(displayConfirmation);

            displayDeadline =
                Time.realtimeSinceStartup + 15f;

            manager.ApplyDisplaySettings(
                draft.screenWidth,
                draft.screenHeight,
                draft.fullscreen
            );

            UpdateDisplayTimer();

            displayTimer = displayConfirmation.schedule
                .Execute(UpdateDisplayTimer)
                .Every(100);

            revert.Focus();
        }

        private void UpdateDisplayTimer()
        {
            if (displayConfirmation == null)
                return;

            int seconds = Mathf.CeilToInt(
                displayDeadline -
                Time.realtimeSinceStartup
            );

            if (seconds <= 0)
            {
                CancelDisplayPreview(true);
                return;
            }

            displayCountdown.text = T(
                $"Reverting in {seconds} seconds...",
                $"තත්පර {seconds}කින් ආපසු හරවයි...",
                $"{seconds} வினாடிகளில் மீட்டமைக்கப்படும்..."
            );
        }

        private void ClearDisplayConfirmation()
        {
            displayTimer?.Pause();
            displayTimer = null;

            displayConfirmation?.RemoveFromHierarchy();
            displayConfirmation = null;

            displayCountdown = null;
        }

        private void RestorePreviousDisplay()
        {
            if (!Application.isEditor)
            {
                Screen.SetResolution(
                    previousWidth,
                    previousHeight,
                    previousMode
                );
            }

            draft.screenWidth =
                manager.Settings.screenWidth;

            draft.screenHeight =
                manager.Settings.screenHeight;

            draft.fullscreen =
                manager.Settings.fullscreen;
        }

        private void ConfirmDisplay()
        {
            if (displayConfirmation == null)
                return;

            ClearDisplayConfirmation();

            if (!CommitDraft())
            {
                RestorePreviousDisplay();

                Render(T(
                    "Changes could not be applied.",
                    "වෙනස්කම් යෙදිය නොහැක.",
                    "மாற்றங்களைப் பயன்படுத்த முடியவில்லை."
                ));
            }
        }

        private void CancelDisplayPreview(bool showMessage)
        {
            if (displayConfirmation == null)
                return;

            ClearDisplayConfirmation();

            RestorePreviousDisplay();

            if (showMessage)
            {
                Render(T(
                    "Display changes reverted.",
                    "තිර වෙනස්කම් ආපසු හරවන ලදී.",
                    "திரை மாற்றங்கள் மீட்டமைக்கப்பட்டன."
                ));
            }
        }

        private bool CommitDraft()
        {
            var local = LocalizationManager.Instance;

            if (local == null || !local.IsReady)
            {
                Render(T(
                    "Language system is not ready.",
                    "භාෂා පද්ධතිය තවම සූදානම් නැත.",
                    "மொழி அமைப்பு தயாராகவில்லை."
                ));

                return false;
            }

            if (local.CurrentLanguage != draft.language)
            {
                if (!local.SetLanguage(draft.language, false))
                {
                    Render(T(
                        "Language could not be changed.",
                        "භාෂාව වෙනස් කළ නොහැක.",
                        "மொழியை மாற்ற முடியவில்லை."
                    ));

                    return false;
                }
            }

            var settings = manager.Settings;

            settings.graphicsPreset = draft.graphicsPreset;
            settings.targetFrameRate = draft.targetFrameRate;
            settings.vSync = draft.vSync;

            settings.masterVolume = draft.masterVolume;
            settings.musicVolume = draft.musicVolume;
            settings.effectsVolume = draft.effectsVolume;
            settings.ambienceVolume = draft.ambienceVolume;

            settings.language = draft.language;

            settings.cameraMoveSpeed = draft.cameraMoveSpeed;
            settings.cameraZoomSpeed = draft.cameraZoomSpeed;

            settings.uiAnimations = draft.uiAnimations;
            settings.useRoyalCursor = draft.useRoyalCursor;

            settings.screenWidth = draft.screenWidth;
            settings.screenHeight = draft.screenHeight;
            settings.fullscreen = draft.fullscreen;

            settings.muted = draftMuted;

            manager.ApplySettings();
            manager.SaveSettings();

            Render(T(
                "Settings applied.",
                "සැකසුම් යොදන ලදී.",
                "அமைப்புகள் பயன்படுத்தப்பட்டன."
            ));

            return true;
        }

        private void ResetDraft()
        {
            var defaults = new GameSettings();

            draft.graphicsPreset = defaults.graphicsPreset;
            draft.targetFrameRate = defaults.targetFrameRate;
            draft.vSync = defaults.vSync;

            draft.masterVolume = defaults.masterVolume;
            draft.musicVolume = defaults.musicVolume;
            draft.effectsVolume = defaults.effectsVolume;
            draft.ambienceVolume = defaults.ambienceVolume;

            draft.language = defaults.language;

            draft.cameraMoveSpeed = defaults.cameraMoveSpeed;
            draft.cameraZoomSpeed = defaults.cameraZoomSpeed;

            draft.uiAnimations = defaults.uiAnimations;
            draft.useRoyalCursor = defaults.useRoyalCursor;

            draft.screenWidth = defaults.screenWidth;
            draft.screenHeight = defaults.screenHeight;
            draft.fullscreen = defaults.fullscreen;
            draftMuted = false;

            Render(T(
                "Press Apply to restore defaults.",
                "පෙරනිමි සැකසුම් සඳහා Apply ඔබන්න.",
                "இயல்புநிலைக்கு Apply அழுத்தவும்."
            ));
        }

        public void Close(bool restoreFocus = true)
        {
            if (displayConfirmation != null)
            {
                CancelDisplayPreview(restoreFocus);

                if (restoreFocus)
                    return;
            }

            if (!IsOpen)
                return;

            overlay.UnregisterCallback<GeometryChangedEvent>(
                OnArtworkGeometryChanged
            );

            overlay.RemoveFromHierarchy();

            overlay = null;
            panel = null;
            draft = null;

            if (menuScreen != null)
            {
                menuScreen.RemoveFromClassList(
                    "ceylon-settings-suspended"
                );

                menuScreen.style.visibility =
                    savedMenuVisibility;

                menuScreen.SetEnabled(true);
            }

            if (restoreFocus)
                onClosed?.Invoke();
        }
    }
}
