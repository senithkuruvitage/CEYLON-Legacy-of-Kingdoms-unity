using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Ceylon.Core;

namespace Ceylon.UI
{
    public sealed class RoyalGameModePanel
    {
        private readonly VisualElement root;
        private readonly VisualElement menuScreen;

        private readonly Func<string, string, string, string>
            translate;

        private readonly Action onClosed;

        private readonly Func<bool> onHistoricalSelected;
        private readonly bool enableAnimations;

        private VisualElement overlay;
        private VisualElement artwork;

        private Label statusLabel;
        private RoyalCivilizationPage civilizationPage;

        private readonly List<Button> navigationButtons =
            new List<Button>();

        private StyleEnum<Visibility> savedMenuVisibility;

        private bool savedMenuEnabled;
        private bool wasSuspended;

        private IVisualElementScheduledItem openingTask;

        public bool IsOpen => overlay != null;

        public RoyalGameModePanel(
            VisualElement root,
            VisualElement menuScreen,
            Func<string, string, string, string> translate,
            bool enableAnimations,
            Action onClosed,
            Func<bool> onHistoricalSelected = null)
        {
            this.root = root;
            this.menuScreen = menuScreen;
            this.translate = translate;
            this.enableAnimations = enableAnimations;
            this.onClosed = onClosed;
            this.onHistoricalSelected = onHistoricalSelected;
        }

        private string T(string en, string si, string ta)
        {
            return translate(en, si, ta);
        }

        public void Open()
        {
            if (IsOpen || root == null)
                return;

            overlay = new VisualElement
            {
                name = "royal-game-modes-overlay"
            };

            overlay.AddToClassList("royal-modes-overlay");

            if (enableAnimations)
                overlay.AddToClassList("royal-modes-hidden");

            artwork = new VisualElement();

            artwork.AddToClassList("royal-modes-artwork");

            overlay.Add(artwork);

            BuildInterface();

            if (menuScreen != null)
            {
                savedMenuVisibility =
                    menuScreen.style.visibility;

                savedMenuEnabled =
                    menuScreen.enabledSelf;

                wasSuspended =
                    menuScreen.ClassListContains(
                        "ceylon-settings-suspended"
                    );

                menuScreen.AddToClassList(
                    "ceylon-settings-suspended"
                );

                menuScreen.style.visibility =
                    Visibility.Hidden;

                menuScreen.SetEnabled(false);
            }

            overlay.RegisterCallback<GeometryChangedEvent>(
                OnGeometryChanged
            );

            root.Add(overlay);

            FitArtwork(
                overlay.layout.width,
                overlay.layout.height
            );

            openingTask = overlay.schedule.Execute(() =>
            {
                if (!IsOpen)
                    return;

                overlay.RemoveFromClassList(
                    "royal-modes-hidden"
                );

                if (navigationButtons.Count > 0)
                    navigationButtons[0].Focus();

            }).StartingIn(enableAnimations ? 60 : 0);

            Debug.Log(
                "[CEYLON UI] Game Mode Selection opened."
            );
        }

        private void BuildInterface()
        {
            navigationButtons.Clear();

            AddLabel(
                artwork,
                T(
                    "SELECT GAME MODE",
                    "ක්‍රීඩා ආකාරය තෝරන්න",
                    "விளையாட்டு முறையைத் தேர்ந்தெடுக்கவும்"
                ),
                "royal-modes-heading"
            );

            BuildCard(
                GameMode.HistoricalCampaign,
                "royal-mode-historical",
                T(
                    "HISTORICAL CAMPAIGN",
                    "ඓතිහාසික කතා මාලාව",
                    "வரலாற்றுப் பிரச்சாரம்"
                ),
                T(
                    "Experience the history of Sri Lanka.",
                    "ශ්‍රී ලංකාවේ ඉතිහාසය අත්විඳින්න.",
                    "இலங்கையின் வரலாற்றை அனுபவியுங்கள்."
                ),
                T(
                    "SELECT CAMPAIGN",
                    "පරිච්ඡේදය තෝරන්න",
                    "பிரச்சாரத்தைத் தேர்ந்தெடுக்கவும்"
                )
            );

            BuildCard(
                GameMode.FreeKingdom,
                "royal-mode-free",
                T(
                    "FREE KINGDOM",
                    "නිදහස් රාජධානිය",
                    "சுதந்திர இராச்சியம்"
                ),
                T(
                    "Build your kingdom and shape your own legacy.",
                    "ඔබේම රාජධානිය ගොඩනඟා ඔබේ උරුමය නිර්මාණය කරන්න.",
                    "உங்கள் இராச்சியத்தையும் மரபையும் உருவாக்குங்கள்."
                ),
                T(
                    "CREATE KINGDOM",
                    "රාජධානිය නිර්මාණය කරන්න",
                    "இராச்சியத்தை உருவாக்கவும்"
                )
            );

            var backButton = new Button(() => Close())
            {
                text = T(
                    "BACK",
                    "ආපසු",
                    "பின்செல்"
                )
            };

            backButton.AddToClassList("royal-mode-back");

            artwork.Add(backButton);

            navigationButtons.Add(backButton);

            statusLabel = AddLabel(
                artwork,
                "",
                "royal-mode-status"
            );
        }

        private Label AddLabel(
            VisualElement parent,
            string text,
            string className)
        {
            var label = new Label(text)
            {
                pickingMode = PickingMode.Ignore
            };

            label.AddToClassList(className);

            parent.Add(label);

            return label;
        }

        private void BuildCard(
            GameMode mode,
            string positionClass,
            string title,
            string description,
            string buttonText)
        {
            var card = new VisualElement();

            card.AddToClassList("royal-mode-card");
            card.AddToClassList(positionClass);

            AddLabel(
                card,
                title,
                "royal-mode-title"
            );

            AddLabel(
                card,
                description,
                "royal-mode-description"
            );

            var button = new Button(() => SelectMode(mode))
            {
                text = buttonText
            };

            button.AddToClassList("royal-mode-action");

            card.Add(button);

            navigationButtons.Add(button);

            artwork.Add(card);
        }

        private void SelectMode(GameMode mode)
        {
            var manager = GameModeManager.Instance;

            if (manager == null || !manager.SelectMode(mode))
            {
                statusLabel.text = T(
                    "Game mode unavailable.",
                    "ක්‍රීඩා ආකාරය ලබාගත නොහැක.",
                    "விளையாட்டு முறை கிடைக்கவில்லை."
                );

                return;
            }

            if (mode == GameMode.FreeKingdom)
            {
                OpenCivilizations();
                return;
            }

            if (mode == GameMode.HistoricalCampaign &&
                onHistoricalSelected != null &&
                onHistoricalSelected())
            {
                return;
            }

            if (mode == GameMode.HistoricalCampaign)
            {
                statusLabel.text = T(
                    "Historical Atlas — coming soon.",
                    "ඓතිහාසික සිතියම — ළඟදීම.",
                    "வரலாற்று வரைபடம் — விரைவில்."
                );
            }
        }

        private void OpenCivilizations()
        {
            artwork.Clear();
            navigationButtons.Clear();

            artwork.AddToClassList("royal-civilization-background");
            civilizationPage = new RoyalCivilizationPage(
                artwork, translate, navigationButtons, ReturnToModes, enableAnimations
            );

            civilizationPage.Build();
            if (navigationButtons.Count > 0)
                navigationButtons[0].Focus();
        }

        private void ReturnToModes()
        {
            civilizationPage = null;
            artwork.Clear();
            artwork.RemoveFromClassList("royal-civilization-background");
            GameModeManager.Instance?.ClearSelection();
            BuildInterface();

            if (navigationButtons.Count > 0)
                navigationButtons[0].Focus();
        }

        private void OnGeometryChanged(
            GeometryChangedEvent evt)
        {
            FitArtwork(
                evt.newRect.width,
                evt.newRect.height
            );
        }

        private void FitArtwork(float width, float height)
        {
            if (artwork == null ||
                float.IsNaN(width) ||
                float.IsNaN(height) ||
                width <= 0f ||
                height <= 0f)
            {
                return;
            }

            float scale = Mathf.Min(
                width / 1672f,
                height / 941f
            );

            artwork.style.scale = new Scale(
                new Vector3(scale, scale, 1f)
            );
        }

        private void MoveFocus(int direction)
        {
            if (navigationButtons.Count == 0)
                return;

            var current =
                root.focusController?.focusedElement as Button;

            int index = navigationButtons.IndexOf(current);

            if (index < 0)
                index = direction > 0 ? -1 : 0;

            index =
                (index + direction + navigationButtons.Count)
                % navigationButtons.Count;

            navigationButtons[index].Focus();
        }

        public void HandleKeyboard(KeyDownEvent evt)
        {
            if (!IsOpen)
                return;

            if (civilizationPage != null && evt.keyCode != KeyCode.Escape)
                return;

            switch (evt.keyCode)
            {
                case KeyCode.Escape:
                    if (civilizationPage != null)
                        ReturnToModes();
                    else
                        Close();
                    break;

                case KeyCode.LeftArrow:
                case KeyCode.UpArrow:
                    MoveFocus(-1);
                    break;

                case KeyCode.RightArrow:
                case KeyCode.DownArrow:
                    MoveFocus(1);
                    break;

                case KeyCode.Tab:
                    MoveFocus(evt.shiftKey ? -1 : 1);
                    break;

                default:
                    return;
            }

            evt.StopImmediatePropagation();
        }

        public void SetCovered(bool covered)
        {
            if (overlay == null)
                return;

            overlay.style.visibility = covered
                ? Visibility.Hidden
                : Visibility.Visible;

            overlay.SetEnabled(!covered);

            if (!covered && navigationButtons.Count > 0)
                navigationButtons[0].Focus();
        }

        public void Close(bool notify = true)
        {
            if (!IsOpen)
                return;

            openingTask?.Pause();
            openingTask = null;

            overlay.UnregisterCallback<GeometryChangedEvent>(
                OnGeometryChanged
            );

            overlay.RemoveFromHierarchy();

            overlay = null;
            artwork = null;
            statusLabel = null;
            civilizationPage = null;

            navigationButtons.Clear();

            if (menuScreen != null)
            {
                menuScreen.style.visibility =
                    savedMenuVisibility;

                menuScreen.SetEnabled(savedMenuEnabled);

                if (!wasSuspended)
                    menuScreen.RemoveFromClassList(
                        "ceylon-settings-suspended"
                    );
            }

            if (notify)
            {
                GameModeManager.Instance?.ClearSelection();

                onClosed?.Invoke();
            }

            Debug.Log(
                "[CEYLON UI] Game Mode Selection closed."
            );
        }
    }
}
