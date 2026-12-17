using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ceylon.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class CinematicScreenTransition : MonoBehaviour
    {
        [Header("Transition Settings")]

        [SerializeField]
        private bool fadeInOnStart = true;

        [SerializeField, Min(0.1f)]
        private float fadeInDuration = 0.7f;

        [SerializeField, Min(0.1f)]
        private float fadeOutDuration = 0.6f;

        private UIDocument document;
        private CursorManager cursorManager;
        private VisualElement cover;

        private bool isFading;

        public bool IsBlockingInput => cover != null;

        private void Awake()
        {
            document = GetComponent<UIDocument>();
            cursorManager = GetComponent<CursorManager>();
        }

        private void Start()
        {
            var settings = Ceylon.Core.SettingsManager.Instance;

            if (fadeInOnStart &&
                (settings == null || settings.Settings.uiAnimations))
            {
                TryFadeFromBlack();
            }
        }

        private bool CreateCover()
        {
            if (cover != null)
                return true;

            if (document == null)
                return false;

            var root = document.rootVisualElement;

            if (root == null)
                return false;

            cover = new VisualElement
            {
                name = "cinematic-transition-cover",
                pickingMode = PickingMode.Position
            };

            cover.style.position = Position.Absolute;

            cover.style.top = 0;
            cover.style.bottom = 0;
            cover.style.left = 0;
            cover.style.right = 0;

            cover.style.backgroundColor = Color.black;
            cover.style.opacity = 0;

            root.Add(cover);

            return true;
        }

        public bool TryFadeFromBlack()
        {
            if (!isActiveAndEnabled || isFading)
                return false;

            if (!CreateCover())
                return false;

            isFading = true;

            cover.style.opacity = 1;

            StartCoroutine(Fade(
                1f,
                0f,
                fadeInDuration,
                true,
                null
            ));

            return true;
        }

        public bool TryFadeToBlack(Action onComplete)
        {
            if (!isActiveAndEnabled || IsBlockingInput)
                return false;

            if (!CreateCover())
                return false;

            isFading = true;

            if (cursorManager != null)
                cursorManager.SetLoading(true);

            StartCoroutine(Fade(
                0f,
                1f,
                fadeOutDuration,
                false,
                onComplete
            ));

            return true;
        }

        private IEnumerator Fade(
            float from,
            float to,
            float duration,
            bool removeAfter,
            Action onComplete)
        {
            float elapsed = 0f;

            duration = Mathf.Max(0.1f, duration);

            while (elapsed < duration)
            {
                if (cover == null)
                {
                    isFading = false;
                    yield break;
                }

                elapsed += Time.unscaledDeltaTime;

                float progress = Mathf.Clamp01(
                    elapsed / duration
                );

                float smooth = Mathf.SmoothStep(
                    0f, 1f, progress
                );

                cover.style.opacity = Mathf.Lerp(
                    from, to, smooth
                );

                yield return null;
            }

            if (cover != null)
                cover.style.opacity = to;

            isFading = false;

            if (removeAfter)
                ClearCover();

            onComplete?.Invoke();
        }

        private void ClearCover()
        {
            cover?.RemoveFromHierarchy();
            cover = null;

            if (cursorManager != null)
                cursorManager.SetLoading(false);
        }

        private void OnDisable()
        {
            StopAllCoroutines();

            isFading = false;

            ClearCover();
        }
    }
}
