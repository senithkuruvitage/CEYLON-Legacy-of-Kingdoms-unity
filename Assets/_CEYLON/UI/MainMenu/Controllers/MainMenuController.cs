using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Ceylon.Core;

namespace Ceylon.UI
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class MainMenuController : MonoBehaviour
    {
        private UIDocument document;
        private VisualElement root;
        private VisualElement dialog;
        private Label statusLabel;

        private LocalizationManager localization;

        [SerializeField]
        private bool enableAnimations = true;

        private IVisualElementScheduledItem statusHideTask;

        private readonly List<IVisualElementScheduledItem>
            animationTasks =
                new List<IVisualElementScheduledItem>();

        private Button previousFocus;
        private Button dialogConfirm;
        private Button dialogCancel;
        private VisualElement menuScreen;

        private string CurrentLanguage =>
            localization != null
                ? localization.CurrentLanguage
                : "en";

        private readonly string[] navigationOrder =
        {
            "continue-button",
            "new-campaign-button",
            "load-game-button",
            "settings-button",
            "encyclopedia-button",
            "credits-button",
            "exit-button",
            "language-en",
            "language-si",
            "language-ta"
        };

        private string Translate(
            string english,
            string sinhala,
            string tamil)
        {
            switch (CurrentLanguage)
            {
                case "si": return sinhala;
                case "ta": return tamil;
                default: return english;
            }
        }

        private readonly Dictionary<Button, Action> bindings =
            new Dictionary<Button, Action>();

        private void OnEnable()
        {
            document = GetComponent<UIDocument>();
            root = document.rootVisualElement;

            if (root == null)
            {
                Debug.LogError("[CEYLON UI] UI root unavailable.");
                return;
            }

            Bind("continue-button", ContinueGame);
            Bind("new-campaign-button", NewCampaign);
            Bind("load-game-button", LoadGame);
            Bind("settings-button", OpenSettings);
            Bind("encyclopedia-button", OpenEncyclopedia);
            Bind("credits-button", OpenCredits);
            Bind("exit-button", ShowExitConfirmation);

            Bind("language-en", () => ChangeLanguage("en"));
            Bind("language-si", () => ChangeLanguage("si"));
            Bind("language-ta", () => ChangeLanguage("ta"));

            menuScreen = root.Q<VisualElement>("main-menu-root");

            CreateStatusLabel();

            BindPresentationSettings();

            PlayEntranceAnimation();

            root.RegisterCallback<KeyDownEvent>(
                KeyboardNavigationHandler,
                TrickleDown.TrickleDown
            );

            RefreshContinueButton();

            StartCoroutine(InitializeLocalization());

            Debug.Log("[CEYLON UI] Main Menu initialized.");
        }

        private IEnumerator InitializeLocalization()
        {
            while (LocalizationManager.Instance == null ||
                   !LocalizationManager.Instance.IsReady)
            {
                yield return null;
            }

            BindPresentationSettings();

            localization = LocalizationManager.Instance;
            localization.LanguageChanged += RefreshLanguage;

            RefreshLanguage(localization.CurrentLanguage);

            RefreshContinueButton();

            root.schedule.Execute(() =>
            {
                Button first = root.Q<Button>("continue-button");

                if (first == null || !first.enabledInHierarchy)
                    first = root.Q<Button>("new-campaign-button");

                first?.Focus();
            });
        }

        private void Bind(string name, Action action)
        {
            Button button = root.Q<Button>(name);

            if (button == null)
            {
                Debug.LogWarning(
                    $"[CEYLON UI] Button missing: {name}"
                );
                return;
            }

            button.clicked += action;
            bindings[button] = action;
        }

        private void AnimateEntrance(
            VisualElement element,
            string animationClass,
            long delay)
        {
            if (element == null || !enableAnimations)
                return;

            element.RemoveFromClassList(
                "ceylon-enter-visible"
            );

            element.AddToClassList(animationClass);

            var task = element.schedule.Execute(() =>
            {
                element.AddToClassList(
                    "ceylon-enter-visible"
                );
            }).StartingIn(delay);

            animationTasks.Add(task);
        }

        private void PlayEntranceAnimation()
        {
            if (!enableAnimations || root == null)
                return;

            AnimateEntrance(
                root.Q<Label>(className: "game-title"),
                "ceylon-enter-title",
                80
            );

            AnimateEntrance(
                root.Q<Label>(className: "royal-subtitle"),
                "ceylon-enter-subtitle",
                220
            );

            VisualElement navigation =
                root.Q<VisualElement>("navigation");

            if (navigation == null)
                return;

            long delay = 300;

            navigation.Query<Button>().ForEach(button =>
            {
                AnimateEntrance(
                    button,
                    "ceylon-enter-button",
                    delay
                );

                delay += 65;
            });
        }

        private void CreateStatusLabel()
        {
            statusLabel = new Label();

            statusLabel.AddToClassList(
                "ceylon-status-message"
            );

            statusLabel.pickingMode = PickingMode.Ignore;

            statusLabel.style.position = Position.Absolute;
            statusLabel.style.bottom = 65;
            statusLabel.style.right = 32;
            statusLabel.style.color =
                new StyleColor((Color)new Color32(201, 164, 92, 255));

            statusLabel.style.fontSize = 18;

            root.Add(statusLabel);
        }

        private void ShowStatus(string message)
        {
            if (statusLabel != null)
            {
                statusHideTask?.Pause();

                statusLabel.text = message;

                statusLabel.AddToClassList(
                    "ceylon-status-visible"
                );

                if (!enableAnimations)
                    statusLabel.style.opacity = 1;

                statusHideTask =
                    statusLabel.schedule.Execute(() =>
                    {
                        if (statusLabel == null)
                            return;

                        statusLabel.RemoveFromClassList(
                            "ceylon-status-visible"
                        );

                        if (!enableAnimations)
                            statusLabel.style.opacity = 0;

                    }).StartingIn(3500);
            }

            Debug.Log($"[CEYLON UI] {message}");
        }

        private void ContinueGame()
        {
            ShowStatus(Translate("Continue Game — coming soon", "ක්‍රීඩාව ඉදිරියට ගෙනයෑම — ළඟදීම", "விளையாட்டைத் தொடருதல் — விரைவில்"));
        }

        [Header("Royal Game Mode Interface")]
        [SerializeField]
        private StyleSheet royalGameModeStyles;

        private RoyalGameModePanel gameModePanel;

        [Header("Historical Atlas Interface")]
        [SerializeField]
        private StyleSheet historicalAtlasStyles;

        private HistoricalAtlasPanel historicalAtlasPanel;

        private bool OpenHistoricalAtlas()
        {
            if (historicalAtlasPanel != null &&
                historicalAtlasPanel.IsOpen)
            {
                return true;
            }

            if (historicalAtlasStyles == null ||
                CampaignManager.Instance == null)
            {
                Debug.LogWarning(
                    "[CEYLON ATLAS] Atlas dependencies unavailable."
                );

                return false;
            }

            if (!root.styleSheets.Contains(historicalAtlasStyles))
                root.styleSheets.Add(historicalAtlasStyles);

            historicalAtlasPanel = new HistoricalAtlasPanel(
                root,
                Translate,
                () => gameModePanel?.SetCovered(false)
            );

            historicalAtlasPanel.Open();

            if (!historicalAtlasPanel.IsOpen)
                return false;

            gameModePanel?.SetCovered(true);

            return true;
        }


        private void NewCampaign()
        {
            if (dialog != null)
                return;

            if (settingsPanel != null && settingsPanel.IsOpen)
                return;

            if (gameModePanel != null && gameModePanel.IsOpen)
                return;

            if (GameModeManager.Instance == null)
            {
                ShowStatus("Game Mode Manager unavailable.");
                return;
            }

            if (royalGameModeStyles == null)
            {
                ShowStatus("Royal Game Mode stylesheet is not assigned.");
                return;
            }

            if (!root.styleSheets.Contains(royalGameModeStyles))
                root.styleSheets.Add(royalGameModeStyles);

            gameModePanel = new RoyalGameModePanel(
                root,
                menuScreen,
                Translate,
                enableAnimations,
                () =>
                {
                    RefreshContinueButton();

                    root?.Q<Button>(
                        "new-campaign-button"
                    )?.Focus();
                },
                OpenHistoricalAtlas
            );

            gameModePanel.Open();
        }

        private void LoadGame()
        {
            ShowStatus(Translate("Saved Games — coming soon", "සුරැකි ක්‍රීඩා — ළඟදීම", "சேமித்த விளையாட்டுகள் — விரைவில்"));
        }

        [Header("Royal Settings Interface")]

        [SerializeField]
        private StyleSheet royalSettingsStyles;

        private RoyalSettingsPanel settingsPanel;

        private SettingsManager presentationSettings;

        private void BindPresentationSettings()
        {
            var manager = SettingsManager.Instance;

            if (manager == null)
                return;

            if (presentationSettings != manager)
            {
                if (presentationSettings != null)
                {
                    presentationSettings.SettingsChanged -=
                        ApplyPresentationSettings;
                }

                presentationSettings = manager;

                presentationSettings.SettingsChanged +=
                    ApplyPresentationSettings;
            }

            ApplyPresentationSettings();
        }

        private void ApplyPresentationSettings()
        {
            if (presentationSettings == null)
                return;

            var settings = presentationSettings.Settings;

            enableAnimations = settings.uiAnimations;

            root?.EnableInClassList(
                "ceylon-simple-cursor",
                !settings.useRoyalCursor
            );

            menuScreen?.EnableInClassList(
                "ceylon-simple-cursor",
                !settings.useRoyalCursor
            );
        }

        private void OpenSettings()
        {
            if (gameModePanel != null && gameModePanel.IsOpen)
                return;


            if (dialog != null)
                return;

            if (settingsPanel != null && settingsPanel.IsOpen)
                return;

            if (SettingsManager.Instance == null)
            {
                ShowStatus(Translate(
                    "Settings unavailable.",
                    "සැකසුම් ලබාගත නොහැක.",
                    "அமைப்புகள் கிடைக்கவில்லை."
                ));

                return;
            }

            if (royalSettingsStyles == null)
            {
                ShowStatus("Royal Settings stylesheet is not assigned.");
                return;
            }

            if (!root.styleSheets.Contains(royalSettingsStyles))
                root.styleSheets.Add(royalSettingsStyles);

            var panelRoot = root.panel?.visualTree;

            if (panelRoot != null &&
                !panelRoot.styleSheets.Contains(royalSettingsStyles))
            {
                panelRoot.styleSheets.Add(royalSettingsStyles);
            }

            settingsPanel = new RoyalSettingsPanel(
                root,
                menuScreen,
                Translate,
                () =>
                {
                    RefreshContinueButton();

                    root?.Q<Button>("settings-button")?.Focus();
                }
            );

            settingsPanel.Open();
        }

        private void OpenEncyclopedia()
        {
            ShowStatus(Translate("Historical Encyclopedia — coming soon", "ඓතිහාසික විශ්වකෝෂය — ළඟදීම", "வரலாற்றுக் கலைக்களஞ்சியம் — விரைவில்"));
        }

        private void OpenCredits()
        {
            ShowStatus(Translate("Credits — coming soon", "නිර්මාණ දායකත්වය — ළඟදීම", "பங்களிப்பாளர்கள் — விரைவில்"));
        }

        private void ChangeLanguage(string code)
        {
            if (localization == null ||
                !localization.IsReady)
            {
                ShowStatus(Translate("Localization is not ready.", "භාෂා පද්ධතිය තවම සූදානම් නැත.", "மொழி அமைப்பு இன்னும் தயாராகவில்லை."));
                return;
            }

            if (localization.SetLanguage(code))
                ShowStatus(Translate(
                    "Language selected: English",
                    "තෝරාගත් භාෂාව: සිංහල",
                    "தேர்ந்தெடுக்கப்பட்ட மொழி: தமிழ்"
                ));
        }

        private void RefreshLanguage(string code)
        {
            string[] names =
            {
                "continue-button",
                "new-campaign-button",
                "load-game-button",
                "settings-button",
                "encyclopedia-button",
                "credits-button",
                "exit-button"
            };

            string[] labels;

            switch (code)
            {
                case "si":
                    labels = new[]
                    {
                        "ක්‍රීඩාව ඉදිරියට ගෙනයන්න",
                        "නව ක්‍රීඩාව",
                        "සුරැකි ක්‍රීඩා",
                        "සැකසුම්",
                        "ඓතිහාසික විශ්වකෝෂය",
                        "නිර්මාණ දායකත්වය",
                        "ක්‍රීඩාවෙන් ඉවත් වන්න"
                    };
                    break;

                case "ta":
                    labels = new[]
                    {
                        "விளையாட்டைத் தொடரவும்",
                        "புதிய விளையாட்டு",
                        "சேமித்த விளையாட்டுகள்",
                        "அமைப்புகள்",
                        "வரலாற்றுக் கலைக்களஞ்சியம்",
                        "பங்களிப்பாளர்கள்",
                        "வெளியேறு"
                    };
                    break;

                default:
                    labels = new[]
                    {
                        "Continue Game",
                        "New Game",
                        "Load Game",
                        "Settings",
                        "Historical Encyclopedia",
                        "Credits",
                        "Exit Game"
                    };
                    break;
            }

            for (int i = 0; i < names.Length; i++)
            {
                Button button = root.Q<Button>(names[i]);

                if (button != null)
                    button.text = labels[i];
            }

            
            foreach (string language in new[] { "en", "si", "ta" })
            {
                Button languageButton =
                    root.Q<Button>($"language-{language}");

                if (languageButton != null)
                {
                    languageButton.EnableInClassList(
                        "language-active",
                        language == code
                    );
                }
            }

            Debug.Log($"[CEYLON UI] Language refreshed: {code}");
        }

        private bool dialogClosing;

        private VisualElement dialogPanel;

        private IVisualElementScheduledItem dialogOpenTask;
        private IVisualElementScheduledItem dialogCloseTask;

        private void ShowExitConfirmation()
        {
            if (dialog != null)
                return;

            previousFocus =
                root.focusController?.focusedElement as Button;

            dialog = new VisualElement();

            dialogClosing = false;

            if (enableAnimations)
                dialog.AddToClassList("ceylon-dialog-overlay");

            dialog.style.position = Position.Absolute;
            dialog.style.top = 0;
            dialog.style.bottom = 0;
            dialog.style.left = 0;
            dialog.style.right = 0;

            dialog.style.backgroundColor =
                new Color(0, 0, 0, 0.8f);

            dialog.style.alignItems = Align.Center;
            dialog.style.justifyContent = Justify.Center;

            var panel = new VisualElement();

            dialogPanel = panel;

            panel.AddToClassList("royal-panel");

            if (enableAnimations)
                panel.AddToClassList(
                    "ceylon-dialog-enter"
                );
            panel.style.width = 460;

            var title = new Label(Translate(
                "Exit Game",
                "ක්‍රීඩාවෙන් ඉවත් වීම",
                "விளையாட்டிலிருந்து வெளியேறு"
            ));

            title.AddToClassList("royal-title");
            title.style.fontSize = 30;

            var message = new Label(
                Translate(
                    "Are you sure you want to exit CEYLON?",
                    "ඔබට CEYLON ක්‍රීඩාවෙන් ඉවත් වීමට අවශ්‍යද?",
                    "CEYLON விளையாட்டிலிருந்து வெளியேற விரும்புகிறீர்களா?"
                )
            );

            message.style.color = Color.white;
            message.style.marginTop = 20;
            message.style.marginBottom = 20;
            message.style.whiteSpace = WhiteSpace.Normal;

            var confirm = new Button(QuitGame)
            {
                text = Translate(
                    "Exit Game",
                    "ඉවත් වන්න",
                    "வெளியேறு"
                )
            };

            confirm.AddToClassList("royal-button");
            confirm.AddToClassList("danger-button");

            var cancel = new Button(CloseDialog)
            {
                text = Translate(
                    "Cancel",
                    "අවලංගු කරන්න",
                    "ரத்துசெய்"
                )
            };

            cancel.AddToClassList("royal-button");

            panel.Add(title);
            panel.Add(message);
            panel.Add(confirm);
            panel.Add(cancel);

            dialog.Add(panel);
            root.Add(dialog);

            if (enableAnimations)
            {
                var activeDialog = dialog;

                dialogOpenTask = panel.schedule.Execute(() =>
                {
                    dialogOpenTask = null;

                    if (dialog != activeDialog || dialogClosing)
                        return;

                    activeDialog.AddToClassList(
                        "ceylon-dialog-overlay-visible"
                    );

                    panel.AddToClassList(
                        "ceylon-dialog-visible"
                    );

                }).StartingIn(60);
            }

            dialogConfirm = confirm;
            dialogCancel = cancel;

            menuScreen?.SetEnabled(false);

            cancel.Focus();
        }

        private void CloseDialog()
        {
            if (dialog == null || dialogClosing)
                return;

            dialogOpenTask?.Pause();
            dialogOpenTask = null;

            if (!enableAnimations)
            {
                FinishCloseDialog();
                return;
            }

            dialogClosing = true;

            var activeDialog = dialog;

            activeDialog.SetEnabled(false);

            dialogPanel?.RemoveFromClassList(
                "ceylon-dialog-visible"
            );

            activeDialog.RemoveFromClassList(
                "ceylon-dialog-overlay-visible"
            );

            dialogCloseTask = activeDialog.schedule.Execute(() =>
            {
                if (dialog == activeDialog)
                    FinishCloseDialog();

            }).StartingIn(270);
        }

        private void FinishCloseDialog(bool restoreFocus = true)
        {
            dialogOpenTask?.Pause();
            dialogOpenTask = null;

            dialogCloseTask?.Pause();
            dialogCloseTask = null;

            if (dialog == null)
                return;

            dialog.RemoveFromHierarchy();
            dialog = null;

            dialogPanel = null;
            dialogConfirm = null;
            dialogCancel = null;

            dialogClosing = false;

            menuScreen?.SetEnabled(true);

            if (restoreFocus)
            {
                RefreshContinueButton();

                if (previousFocus != null &&
                    previousFocus.enabledInHierarchy)
                {
                    previousFocus.Focus();
                }
                else
                {
                    root?.Q<Button>("exit-button")?.Focus();
                }
            }

            previousFocus = null;
        }

        private void RefreshContinueButton()
        {
            Button button = root?.Q<Button>("continue-button");

            if (button == null)
                return;

            bool hasValidSave = false;
            SaveManager manager = SaveManager.Instance;

            if (manager != null)
            {
                for (int slot = 0;
                     slot <= SaveManager.MaximumSlots;
                     slot++)
                {
                    if (manager.HasSave(slot) &&
                        manager.LoadGame(slot) != null)
                    {
                        hasValidSave = true;
                        break;
                    }
                }
            }

            button.SetEnabled(hasValidSave);
        }

        private List<Button> GetNavigationButtons()
        {
            var buttons = new List<Button>();

            if (dialog != null)
            {
                if (dialogConfirm != null)
                    buttons.Add(dialogConfirm);

                if (dialogCancel != null)
                    buttons.Add(dialogCancel);

                return buttons;
            }

            foreach (string name in navigationOrder)
            {
                Button button = root.Q<Button>(name);

                if (button != null &&
                    button.enabledInHierarchy)
                {
                    buttons.Add(button);
                }
            }

            return buttons;
        }

        private void MoveKeyboardFocus(int direction)
        {
            List<Button> buttons = GetNavigationButtons();

            if (buttons.Count == 0)
                return;

            Button current =
                root.focusController?.focusedElement as Button;

            int index = buttons.IndexOf(current);

            if (index < 0)
                index = direction > 0 ? -1 : 0;

            index = (index + direction + buttons.Count)
                    % buttons.Count;

            buttons[index].Focus();
        }

        private void KeyboardNavigationHandler(KeyDownEvent evt)
        {

            if (historicalAtlasPanel != null &&
                historicalAtlasPanel.IsOpen)
            {
                historicalAtlasPanel.HandleKeyboard(evt);
                return;
            }


            if (gameModePanel != null &&
                gameModePanel.IsOpen)
            {
                gameModePanel.HandleKeyboard(evt);
                return;
            }


            if (settingsPanel != null &&
                settingsPanel.IsOpen)
            {
                if (evt.keyCode == KeyCode.Escape)
                {
                    settingsPanel.Close();
                    evt.StopImmediatePropagation();
                }

                return;
            }



            var screenTransition =
                GetComponent<Ceylon.UI.CinematicScreenTransition>();

            if (screenTransition != null &&
                screenTransition.IsBlockingInput)
            {
                evt.StopImmediatePropagation();
                return;
            }

            switch (evt.keyCode)
            {
                case KeyCode.UpArrow:
                case KeyCode.LeftArrow:
                    MoveKeyboardFocus(-1);
                    break;

                case KeyCode.DownArrow:
                case KeyCode.RightArrow:
                    MoveKeyboardFocus(1);
                    break;

                case KeyCode.Tab:
                    MoveKeyboardFocus(evt.shiftKey ? -1 : 1);
                    break;

                case KeyCode.Escape:
                    if (dialog != null)
                        CloseDialog();
                    else
                        ShowExitConfirmation();
                    break;

                default:
                    // Enter and Space use native Button activation.
                    return;
            }

            evt.StopImmediatePropagation();
            
        }

        private void QuitGame()
        {
            if (dialogClosing)
                return;

            var transition =
                GetComponent<Ceylon.UI.CinematicScreenTransition>();

            if (transition != null &&
                transition.IsBlockingInput)
                return;

            if (enableAnimations &&
                transition != null &&
                transition.TryFadeToBlack(QuitGameImmediately))
            {
                dialog?.SetEnabled(false);
                return;
            }

            QuitGameImmediately();
        }

        private void QuitGameImmediately()
        {
            Debug.Log("[CEYLON UI] Exit requested.");

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnDisable()
        {
            if (presentationSettings != null)
            {
                presentationSettings.SettingsChanged -=
                    ApplyPresentationSettings;
            }

            presentationSettings = null;

            historicalAtlasPanel?.Close(false);
            historicalAtlasPanel = null;

            gameModePanel?.Close(false);
            gameModePanel = null;

            settingsPanel?.Close(false);
            settingsPanel = null;

            StopAllCoroutines();

            statusHideTask?.Pause();
            statusHideTask = null;

            foreach (var task in animationTasks)
                task?.Pause();

            animationTasks.Clear();

            root?.UnregisterCallback<KeyDownEvent>(
                KeyboardNavigationHandler,
                TrickleDown.TrickleDown
            );

            foreach (var binding in bindings)
                binding.Key.clicked -= binding.Value;

            bindings.Clear();

            if (localization != null)
                localization.LanguageChanged -= RefreshLanguage;

            FinishCloseDialog(false);

            statusLabel?.RemoveFromHierarchy();
            statusLabel = null;
        }
    }
}
