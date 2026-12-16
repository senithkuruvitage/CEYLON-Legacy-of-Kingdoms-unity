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

            CreateStatusLabel();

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

            localization = LocalizationManager.Instance;
            localization.LanguageChanged += RefreshLanguage;

            RefreshLanguage(localization.CurrentLanguage);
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

        private void CreateStatusLabel()
        {
            statusLabel = new Label();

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
                statusLabel.text = message;

            Debug.Log($"[CEYLON UI] {message}");
        }

        private void ContinueGame()
        {
            ShowStatus("Continue Game — coming soon");
        }

        private void NewCampaign()
        {
            ShowStatus("Campaign Selection — coming soon");
        }

        private void LoadGame()
        {
            ShowStatus("Saved Games — coming soon");
        }

        private void OpenSettings()
        {
            ShowStatus("Settings — coming soon");
        }

        private void OpenEncyclopedia()
        {
            ShowStatus("Historical Encyclopedia — coming soon");
        }

        private void OpenCredits()
        {
            ShowStatus("Credits — coming soon");
        }

        private void ChangeLanguage(string code)
        {
            if (localization == null ||
                !localization.IsReady)
            {
                ShowStatus("Localization is not ready.");
                return;
            }

            if (localization.SetLanguage(code))
                ShowStatus($"Language selected: {code}");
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
                        "නව රාජධානිය",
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
                        "புதிய இராச்சியம்",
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
                        "New Campaign",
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

            Debug.Log($"[CEYLON UI] Language refreshed: {code}");
        }

        private void ShowExitConfirmation()
        {
            if (dialog != null)
                return;

            dialog = new VisualElement();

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

            panel.AddToClassList("royal-panel");
            panel.style.width = 460;

            var title = new Label("Exit Game");

            title.AddToClassList("royal-title");
            title.style.fontSize = 30;

            var message = new Label(
                "Are you sure you want to exit CEYLON?"
            );

            message.style.color = Color.white;
            message.style.marginTop = 20;
            message.style.marginBottom = 20;
            message.style.whiteSpace = WhiteSpace.Normal;

            var confirm = new Button(QuitGame)
            {
                text = "Exit Game"
            };

            confirm.AddToClassList("royal-button");
            confirm.AddToClassList("danger-button");

            var cancel = new Button(CloseDialog)
            {
                text = "Cancel"
            };

            cancel.AddToClassList("royal-button");

            panel.Add(title);
            panel.Add(message);
            panel.Add(confirm);
            panel.Add(cancel);

            dialog.Add(panel);
            root.Add(dialog);

            cancel.Focus();
        }

        private void CloseDialog()
        {
            dialog?.RemoveFromHierarchy();
            dialog = null;
        }

        private void QuitGame()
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
            StopAllCoroutines();

            foreach (var binding in bindings)
                binding.Key.clicked -= binding.Value;

            bindings.Clear();

            if (localization != null)
                localization.LanguageChanged -= RefreshLanguage;

            CloseDialog();

            statusLabel?.RemoveFromHierarchy();
            statusLabel = null;
        }
    }
}
