using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Ceylon.Core;

namespace Ceylon.UI
{
    public sealed class HistoricalAtlasPanel
    {
        private readonly VisualElement root;

        private readonly Func<string, string, string, string>
            translate;

        private readonly Action onClosed;

        private VisualElement overlay;
        private VisualElement artwork;

        private VisualElement mapSurface;

        private VisualElement mapViewport;

        private Label mapNotice;

        private float mapZoom = 1f;

        private Vector2 mapPan = Vector2.zero;

        private Vector2 previousPointer;

        private int activePointer = -1;

        private const float MinimumZoom = 1f;
        private const float MaximumZoom = 4f;

        private const float CapitalFocusZoom = 1.8f;

        private const float CapitalFocusDuration = 0.65f;

        private IVisualElementScheduledItem focusAnimation;


        private const float MapWidth = 500f;
        private const float MapHeight = 625f;


        [Serializable]
        private sealed class CapitalMarkerData
        {
            public string chapterId = "";
            public float latitude = 0;
            public float longitude = 0;
            public float normalizedX = 0;
            public float normalizedY = 0;
            public string source = "";
        }

        [Serializable]
        private sealed class CapitalMarkerCollection
        {
            public CapitalMarkerData[] capitals = null;
        }

        private CapitalMarkerCollection capitalData;


        private ScrollView chapterList;

        private VisualElement preview;
        private Label previewPlaceholder;

        private Label title;
        private Label period;
        private Label description;
        private Label status;

        private Button selectButton;

        private CampaignData selectedChapter;

        private int activeEra;

        private readonly List<Button> eraButtons =
            new List<Button>();

        private readonly Dictionary<Button, CampaignData>
            chapterButtons =
                new Dictionary<Button, CampaignData>();

        public bool IsOpen => overlay != null;

        public HistoricalAtlasPanel(
            VisualElement root,
            Func<string, string, string, string> translate,
            Action onClosed)
        {
            this.root = root;
            this.translate = translate;
            this.onClosed = onClosed;
        }

        private string T(string en, string si, string ta)
        {
            return translate(en, si, ta);
        }

        public void Open()
        {
            if (IsOpen || root == null)
                return;

            if (CampaignManager.Instance == null)
                return;

            overlay = new VisualElement();

            overlay.AddToClassList("atlas-overlay");

            artwork = new VisualElement();

            artwork.AddToClassList("atlas-artwork");

            overlay.Add(artwork);

            var markerAsset =
                Resources.Load<TextAsset>(
                    "HistoricalAtlas/CapitalMarkers"
                );

            if (markerAsset != null)
            {
                capitalData =
                    JsonUtility.FromJson<CapitalMarkerCollection>(
                        markerAsset.text
                    );
            }

            BuildInterface();


            overlay.RegisterCallback<GeometryChangedEvent>(
                OnGeometryChanged
            );

            root.Add(overlay);

            FitArtwork(
                overlay.layout.width,
                overlay.layout.height
            );

            RefreshChapters();

            Debug.Log(
                "[CEYLON ATLAS] Historical Atlas opened."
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

        private void BuildInterface()
        {
            AddLabel(
                artwork,
                T(
                    "HISTORICAL CAMPAIGNS",
                    "ඓතිහාසික කතා මාලාව",
                    "வரலாற்றுப் பிரச்சாரங்கள்"
                ),
                "atlas-heading"
            );

            BuildChapterList();
            BuildMap();
            BuildDetails();
            BuildFooter();
        }

        private void BuildChapterList()
        {
            var container = new VisualElement();

            container.AddToClassList(
                "atlas-chapter-container"
            );

            AddLabel(
                container,
                T(
                    "CHAPTERS",
                    "පරිච්ඡේද",
                    "அத்தியாயங்கள்"
                ),
                "atlas-section-title"
            );

            chapterList = new ScrollView();

            chapterList.AddToClassList(
                "atlas-chapter-list"
            );

            chapterList.horizontalScrollerVisibility =
                ScrollerVisibility.Hidden;

            container.Add(chapterList);

            artwork.Add(container);
        }

        private void BuildMap()
        {
            var container = new VisualElement();

            container.AddToClassList(
                "atlas-map-container"
            );

            mapViewport = new VisualElement();

            mapViewport.AddToClassList(
                "atlas-map-viewport"
            );

            mapSurface = new VisualElement();

            mapSurface.AddToClassList("atlas-map");

            mapSurface.pickingMode =
                PickingMode.Ignore;

            mapViewport.Add(mapSurface);

            container.Add(mapViewport);

            mapViewport.RegisterCallback<GeometryChangedEvent>(
                evt => ApplyMapView()
            );

            mapViewport.RegisterCallback<WheelEvent>(
                OnMapWheel
            );

            mapViewport.RegisterCallback<PointerDownEvent>(
                OnMapPointerDown
            );

            mapViewport.RegisterCallback<PointerMoveEvent>(
                OnMapPointerMove
            );

            mapViewport.RegisterCallback<PointerUpEvent>(
                OnMapPointerUp
            );

            mapViewport.RegisterCallback<PointerCaptureOutEvent>(
                evt => activePointer = -1
            );

            var controls = new VisualElement();

            controls.AddToClassList(
                "atlas-map-controls"
            );

            AddMapControl(
                controls,
                "+",
                () => ZoomFromCenter(1.25f)
            );

            AddMapControl(
                controls,
                "−",
                () => ZoomFromCenter(0.8f)
            );

            var reset = AddMapControl(
                controls,
                "1:1",
                ResetMapView
            );

            reset.AddToClassList("atlas-map-reset");

            container.Add(controls);

            mapNotice = AddLabel(
                container,
                "",
                "atlas-map-notice"
            );

            artwork.Add(container);
        }

        private Button AddMapControl(
            VisualElement parent,
            string label,
            Action action)
        {
            var button = new Button(action)
            {
                text = label
            };

            button.AddToClassList(
                "atlas-map-control"
            );

            parent.Add(button);

            return button;
        }

        private void OnMapWheel(WheelEvent evt)
        {
            Vector2 local =
                mapViewport.WorldToLocal(evt.mousePosition);

            float factor = evt.delta.y < 0
                ? 1.12f
                : 1f / 1.12f;

            if (Mathf.Abs(evt.delta.y) > 0.001f)
                ChangeMapZoom(mapZoom * factor, local);

            evt.StopPropagation();
        }

        private void ZoomFromCenter(float factor)
        {
            if (mapViewport == null)
                return;

            Vector2 center = new Vector2(
                mapViewport.layout.width * 0.5f,
                mapViewport.layout.height * 0.5f
            );

            ChangeMapZoom(mapZoom * factor, center);
        }

        private void ChangeMapZoom(
            float targetZoom,
            Vector2 anchor)
        {

            CancelCapitalFocus();

            if (mapViewport == null)
                return;

            float width = mapViewport.layout.width;
            float height = mapViewport.layout.height;

            if (float.IsNaN(width) ||
                float.IsNaN(height) ||
                width <= 0 ||
                height <= 0)
                return;

            float nextZoom = Mathf.Clamp(
                targetZoom,
                MinimumZoom,
                MaximumZoom
            );

            Vector2 center = new Vector2(
                width * 0.5f,
                height * 0.5f
            );

            Vector2 relative =
                anchor - center - mapPan;

            float ratio = nextZoom / mapZoom;

            mapPan =
                anchor - center - relative * ratio;

            mapZoom = nextZoom;

            ApplyMapView();
        }

        private void OnMapPointerDown(
            PointerDownEvent evt)
        {
            if (activePointer != -1)
                return;

            if (evt.button != 0 && evt.button != 2)
                return;

            CancelCapitalFocus();

            activePointer = evt.pointerId;

            previousPointer =
                mapViewport.WorldToLocal(
                    (Vector2)evt.position
                );

            mapViewport.CapturePointer(evt.pointerId);

            evt.StopPropagation();
        }

        private void OnMapPointerMove(
            PointerMoveEvent evt)
        {
            if (activePointer != evt.pointerId)
                return;

            Vector2 current =
                mapViewport.WorldToLocal(
                    (Vector2)evt.position
                );

            mapPan += current - previousPointer;

            previousPointer = current;

            ApplyMapView();

            evt.StopPropagation();
        }

        private void OnMapPointerUp(
            PointerUpEvent evt)
        {
            if (activePointer != evt.pointerId)
                return;

            activePointer = -1;

            if (mapViewport.HasPointerCapture(evt.pointerId))
                mapViewport.ReleasePointer(evt.pointerId);

            evt.StopPropagation();
        }

        private void ResetMapView()
        {

            CancelCapitalFocus();

            mapZoom = 1f;
            mapPan = Vector2.zero;

            ApplyMapView();
        }

        private void CancelCapitalFocus()
        {
            focusAnimation?.Pause();
            focusAnimation = null;
        }

        private void FocusCapital(CapitalMarkerData capital)
        {
            CancelCapitalFocus();

            if (capital == null || mapViewport == null)
                return;

            float initialZoom = mapZoom;

            Vector2 initialPan = mapPan;

            float startTime = -1f;

            var settings = SettingsManager.Instance;

            bool animate =
                settings == null ||
                settings.Settings.uiAnimations;

            focusAnimation = mapViewport.schedule.Execute(() =>
            {
                if (mapViewport == null || !IsOpen)
                {
                    CancelCapitalFocus();
                    return;
                }

                float width = mapViewport.layout.width;

                float height = mapViewport.layout.height;

                if (float.IsNaN(width) ||
                    float.IsNaN(height) ||
                    width <= 0 ||
                    height <= 0)
                {
                    return;
                }

                if (startTime < 0f)
                    startTime = Time.unscaledTime;

                float fit = Mathf.Min(
                    width / MapWidth,
                    height / MapHeight
                );

                float targetWidth =
                    MapWidth * fit * CapitalFocusZoom;

                float targetHeight =
                    MapHeight * fit * CapitalFocusZoom;

                Vector2 targetPan = new Vector2(
                    (0.5f - capital.normalizedX) * targetWidth,
                    (0.5f - capital.normalizedY) * targetHeight
                );

                float progress = animate

                    ? Mathf.Clamp01(
                        (Time.unscaledTime - startTime) /
                        CapitalFocusDuration
                    )

                    : 1f;

                float smooth = Mathf.SmoothStep(
                    0f,
                    1f,
                    progress
                );

                mapZoom = Mathf.Lerp(
                    initialZoom,
                    CapitalFocusZoom,
                    smooth
                );

                mapPan = Vector2.Lerp(
                    initialPan,
                    targetPan,
                    smooth
                );

                ApplyMapView();

                if (progress >= 1f)
                    CancelCapitalFocus();

            }).Every(16);
        }

        private void ApplyMapView()
        {
            if (mapViewport == null || mapSurface == null)
                return;

            float width = mapViewport.layout.width;
            float height = mapViewport.layout.height;

            if (float.IsNaN(width) ||
                float.IsNaN(height) ||
                width <= 0 ||
                height <= 0)
                return;

            float fit = Mathf.Min(
                width / MapWidth,
                height / MapHeight
            );

            float renderedWidth =
                MapWidth * fit * mapZoom;

            float renderedHeight =
                MapHeight * fit * mapZoom;

            float maxX = Mathf.Max(
                0,
                (renderedWidth - width) * 0.5f
            );

            float maxY = Mathf.Max(
                0,
                (renderedHeight - height) * 0.5f
            );

            mapPan.x = Mathf.Clamp(
                mapPan.x,
                -maxX,
                maxX
            );

            mapPan.y = Mathf.Clamp(
                mapPan.y,
                -maxY,
                maxY
            );

            mapSurface.style.width = renderedWidth;

            mapSurface.style.height = renderedHeight;

            mapSurface.style.left =
                (width - renderedWidth) * 0.5f + mapPan.x;

            mapSurface.style.top =
                (height - renderedHeight) * 0.5f + mapPan.y;
        }

        private void BuildDetails()
        {
            preview = new VisualElement();

            preview.AddToClassList("atlas-preview");

            previewPlaceholder = AddLabel(
                preview,
                T(
                    "Artwork not available",
                    "පින්තූරය තවම ලබාගත නොහැක",
                    "படம் இன்னும் கிடைக்கவில்லை"
                ),
                "atlas-preview-placeholder"
            );

            artwork.Add(preview);

            var details = new VisualElement();

            details.AddToClassList("atlas-details");

            title = AddLabel(
                details,
                "",
                "atlas-campaign-title"
            );

            period = AddLabel(
                details,
                "",
                "atlas-period"
            );

            var descriptionScroll = new ScrollView();

            descriptionScroll.AddToClassList(
                "atlas-description-scroll"
            );

            descriptionScroll.horizontalScrollerVisibility =
                ScrollerVisibility.Hidden;

            description = AddLabel(
                descriptionScroll,
                "",
                "atlas-description"
            );

            details.Add(descriptionScroll);

            status = AddLabel(
                details,
                "",
                "atlas-status"
            );

            selectButton = new Button(SelectChapter)
            {
                text = T(
                    "SELECT CHAPTER",
                    "පරිච්ඡේදය තෝරන්න",
                    "அத்தியாயத்தைத் தேர்ந்தெடுக்கவும்"
                )
            };

            selectButton.AddToClassList("atlas-action");

            selectButton.AddToClassList(
                "atlas-select-button"
            );

            details.Add(selectButton);

            artwork.Add(details);
        }

        private void BuildFooter()
        {
            var footer = new VisualElement();

            footer.AddToClassList("atlas-footer");

            var back = new Button(() => Close())
            {
                text = T("BACK", "ආපසු", "பின்செல்")
            };

            back.AddToClassList("atlas-action");

            back.AddToClassList(
                "atlas-footer-button"
            );

            footer.Add(back);

            string[] eras =
            {
                T("All", "සියල්ල", "அனைத்தும்"),
                T("Ancient", "පුරාණ", "பண்டைய"),
                T("Medieval", "මධ්‍යකාලීන", "இடைக்கால"),
                T("Early Modern", "මුල් නූතන", "ஆரம்ப நவீன"),
                T("Colonial", "යටත්විජිත", "காலனித்துவ"),
                T("Modern", "නූතන", "நவீன")
            };

            for (int i = 0; i < eras.Length; i++)
            {
                int era = i;

                var button = new Button(() =>
                {
                    activeEra = era;

                    RefreshChapters();
                })
                {
                    text = eras[i]
                };

                button.AddToClassList("atlas-action");

                button.AddToClassList(
                    "atlas-footer-button"
                );

                eraButtons.Add(button);

                footer.Add(button);
            }

            artwork.Add(footer);
        }

        // Provisional UI grouping.
        // Historical classification will be researched separately.

        private bool MatchesEra(CampaignData chapter)
        {
            if (activeEra == 0)
                return true;

            int order = chapter.campaignOrder;

            switch (activeEra)
            {
                case 1: return order <= 3;
                case 2: return order >= 4 && order <= 8;
                case 3: return order >= 9 && order <= 11;
                case 4: return order >= 12 && order <= 13;
                case 5: return order >= 14;
                default: return true;
            }
        }

        private string ChapterName(CampaignData chapter)
        {
            return T(
                chapter.titleEnglish,
                string.IsNullOrEmpty(chapter.titleSinhala)
                    ? chapter.titleEnglish
                    : chapter.titleSinhala,
                string.IsNullOrEmpty(chapter.titleTamil)
                    ? chapter.titleEnglish
                    : chapter.titleTamil
            );
        }

        private void RefreshChapters()
        {
            chapterList.Clear();

            chapterButtons.Clear();

            for (int i = 0; i < eraButtons.Count; i++)
            {
                eraButtons[i].EnableInClassList(
                    "atlas-era-active",
                    i == activeEra
                );
            }

            CampaignData first = null;

            bool selectedVisible = false;

            foreach (var chapter in
                CampaignManager.Instance.Campaigns)
            {
                if (chapter == null || !MatchesEra(chapter))
                    continue;

                if (first == null)
                    first = chapter;

                if (chapter == selectedChapter)
                    selectedVisible = true;

                string label =
                    $"{chapter.campaignOrder:00}  " +
                    ChapterName(chapter);

                if (!chapter.isUnlocked)
                    label += "  •";

                var button = new Button(() =>
                {
                    PreviewChapter(chapter);
                })
                {
                    text = label
                };

                button.AddToClassList(
                    "atlas-chapter-button"
                );

                button.EnableInClassList(
                    "atlas-chapter-locked",
                    !chapter.isUnlocked
                );

                chapterButtons.Add(button, chapter);

                chapterList.Add(button);
            }

            PreviewChapter(
                selectedVisible ? selectedChapter : first
            );
        }

        private void PreviewChapter(CampaignData chapter)
        {
            selectedChapter = chapter;

            RenderCapitalMarker(chapter);


            foreach (var item in chapterButtons)
            {
                item.Key.EnableInClassList(
                    "atlas-chapter-selected",
                    item.Value == chapter
                );
            }

            if (chapter == null)
            {
                title.text = "";

                period.text = "";

                description.text = "";

                status.text = T(
                    "No chapters available.",
                    "පරිච්ඡේද නොමැත.",
                    "அத்தியாயங்கள் இல்லை."
                );

                selectButton.SetEnabled(false);

                preview.style.backgroundImage = StyleKeyword.None;

                previewPlaceholder.style.display =
                    DisplayStyle.Flex;

                return;
            }

            title.text = ChapterName(chapter);

            period.text = T(
                "Proposed date: ",
                "යෝජිත කාලය: ",
                "முன்மொழியப்பட்ட காலம்: "
            ) + chapter.historicalPeriod;

            description.text = T(
                chapter.descriptionEnglish,
                string.IsNullOrEmpty(chapter.descriptionSinhala)
                    ? chapter.descriptionEnglish
                    : chapter.descriptionSinhala,
                string.IsNullOrEmpty(chapter.descriptionTamil)
                    ? chapter.descriptionEnglish
                    : chapter.descriptionTamil
            );

            if (chapter.campaignArtwork != null)
            {
                preview.style.backgroundImage =
                    new StyleBackground(
                        chapter.campaignArtwork
                    );

                previewPlaceholder.style.display =
                    DisplayStyle.None;
            }
            else
            {
                preview.style.backgroundImage =
                    StyleKeyword.None;

                previewPlaceholder.style.display =
                    DisplayStyle.Flex;
            }

            selectButton.SetEnabled(
                chapter.isUnlocked
            );

            status.text = !chapter.isUnlocked

                ? T(
                    "Locked — preview available",
                    "අගුළු දමා ඇත — පෙරදසුන ලබාගත හැක",
                    "பூட்டப்பட்டுள்ளது — முன்னோட்டம் கிடைக்கும்"
                )

                : T(
                    "Chapter unlocked",
                    "පරිච්ඡේදය විවෘතයි",
                    "அத்தியாயம் திறக்கப்பட்டுள்ளது"
                );
        }

        private void RenderCapitalMarker(CampaignData chapter)
        {
            if (mapSurface == null)
                return;

            mapSurface.Clear();

            if (mapNotice != null)
                mapNotice.text = "";

            if (chapter == null)
                return;

            CapitalMarkerData capital = null;

            if (capitalData != null &&
                capitalData.capitals != null)
            {
                capital = Array.Find(
                    capitalData.capitals,
                    item => item.chapterId == chapter.campaignId
                );
            }

            if (capital == null)
            {
                ResetMapView();

                mapNotice.text = T(
                    "Location data under research",
                    "ස්ථාන දත්ත පර්යේෂණය කරමින් පවතී",
                    "இடத் தகவல் ஆய்வில் உள்ளது"
                );

                return;
            }

            var marker = new VisualElement
            {
                pickingMode = PickingMode.Ignore
            };

            marker.AddToClassList(
                "atlas-capital-marker"
            );

            marker.style.left = Length.Percent(
                capital.normalizedX * 100f
            );

            marker.style.top = Length.Percent(
                capital.normalizedY * 100f
            );

            var label = AddLabel(
                marker,
                ChapterName(chapter),
                "atlas-capital-label"
            );

            if (capital.normalizedX > 0.62f)
                label.style.left = -190;
            else
                label.style.left = 26;

            mapSurface.Add(marker);

            FocusCapital(capital);

            mapNotice.text = T(
                "Historical capital site",
                "ඓතිහාසික අගනුවර පිහිටි ස්ථානය",
                "வரலாற்றுத் தலைநகரின் இடம்"
            );

            Debug.Log(
                "[CEYLON ATLAS] Capital marker: " +
                chapter.campaignId +
                " | " + capital.source
            );
        }

        private void SelectChapter()
        {
            if (selectedChapter == null)
                return;

            bool selected =
                CampaignManager.Instance.SelectCampaign(
                    selectedChapter.campaignId
                );

            if (!selected)
                return;

            status.text = T(
                "Mission selection — coming soon",
                "මෙහෙයුම් තෝරාගැනීම — ළඟදීම",
                "பணித் தேர்வு — விரைவில்"
            );

            Debug.Log(
                "[CEYLON ATLAS] Chapter selected: " +
                selectedChapter.campaignId
            );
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
                width <= 0 ||
                height <= 0)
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

        public void HandleKeyboard(KeyDownEvent evt)
        {
            if (evt.keyCode != KeyCode.Escape)
                return;

            Close();

            evt.StopImmediatePropagation();
        }

        public void Close(bool notify = true)
        {
            if (!IsOpen)
                return;

            CancelCapitalFocus();


            overlay.UnregisterCallback<GeometryChangedEvent>(
                OnGeometryChanged
            );

            if (mapViewport != null &&
                activePointer >= 0 &&
                mapViewport.HasPointerCapture(activePointer))
            {
                mapViewport.ReleasePointer(activePointer);
            }

            activePointer = -1;

            mapViewport = null;
            mapSurface = null;
            mapNotice = null;

            mapZoom = 1f;
            mapPan = Vector2.zero;

            overlay.RemoveFromHierarchy();

            overlay = null;
            artwork = null;

            chapterButtons.Clear();

            eraButtons.Clear();

            if (notify)
                onClosed?.Invoke();

            Debug.Log(
                "[CEYLON ATLAS] Historical Atlas closed."
            );
        }
    }
}
