using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ceylon.UI
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class CinematicOceanRenderer : MonoBehaviour
    {
        [Header("Ocean Rendering")]

        [SerializeField]
        private Material oceanMaterial;

        [SerializeField]
        private bool enableOceanAnimation = true;

        [Header("Performance")]

        [SerializeField, Range(640, 3840)]
        private int renderWidth = 1280;

        [SerializeField, Range(10, 60)]
        private int animationFrameRate = 30;

        private Material runtimeMaterial;
        private RenderTexture renderTexture;

        private VisualElement background;
        private StyleBackground originalBackground;

        private Texture sourceTexture;

        private float nextRenderTime;

        private bool initialized;

        private IEnumerator Start()
        {
            yield return null;

            InitializeRenderer();
        }

        private void InitializeRenderer()
        {
            if (initialized)
                return;

            if (oceanMaterial == null)
            {
                Debug.LogWarning(
                    "[CEYLON OCEAN] Material not assigned."
                );

                return;
            }

            if (!oceanMaterial.shader.isSupported)
            {
                Debug.LogWarning(
                    "[CEYLON OCEAN] Shader not supported."
                );

                return;
            }

            var document = GetComponent<UIDocument>();

            background = document.rootVisualElement
                .Q<VisualElement>("background");

            if (background == null)
            {
                Debug.LogWarning(
                    "[CEYLON OCEAN] Background element not found."
                );

                return;
            }

            sourceTexture = oceanMaterial.GetTexture("_MainTex");

            if (sourceTexture == null)
            {
                Debug.LogWarning(
                    "[CEYLON OCEAN] Source texture missing."
                );

                return;
            }

            runtimeMaterial = new Material(oceanMaterial);

            int renderHeight = Mathf.Max(
                1,
                Mathf.RoundToInt(
                    renderWidth *
                    (float)sourceTexture.height /
                    sourceTexture.width
                )
            );

            renderTexture = new RenderTexture(
                renderWidth,
                renderHeight,
                0,
                RenderTextureFormat.ARGB32
            );

            renderTexture.name = "CEYLON Cinematic Ocean";
            renderTexture.filterMode = FilterMode.Bilinear;
            renderTexture.wrapMode = TextureWrapMode.Clamp;
            renderTexture.useMipMap = false;
            renderTexture.autoGenerateMips = false;

            if (!renderTexture.Create())
            {
                Debug.LogWarning(
                    "[CEYLON OCEAN] Render Texture creation failed."
                );

                ReleaseResources();
                return;
            }

            originalBackground =
                background.style.backgroundImage;

            initialized = true;

            RenderOcean();

            background.style.backgroundImage =
                new StyleBackground(
                    Background.FromRenderTexture(renderTexture)
                );

            Debug.Log(
                $"[CEYLON OCEAN] Renderer initialized: " +
                $"{renderWidth}x{renderHeight}"
            );
        }

        private bool settingsSuspended;

        private void Update()
        {
            if (!initialized || background == null)
                return;

            bool suspended =
                background.parent != null &&
                background.parent.ClassListContains(
                    "ceylon-settings-suspended"
                );

            if (settingsSuspended != suspended)
            {
                settingsSuspended = suspended;

                Debug.Log(
                    suspended
                        ? "[CEYLON PERFORMANCE] Ocean rendering paused."
                        : "[CEYLON PERFORMANCE] Ocean rendering resumed."
                );
            }

            if (settingsSuspended)
                return;

            if (Time.unscaledTime < nextRenderTime)
                return;

            nextRenderTime =
                Time.unscaledTime +
                1f / Mathf.Max(1, animationFrameRate);

            RenderOcean();
        }

        private void RenderOcean()
        {
            if (runtimeMaterial == null ||
                renderTexture == null)
                return;

            runtimeMaterial.SetFloat(
                "_AnimationEnabled",
                enableOceanAnimation ? 1f : 0f
            );

            RenderTexture previous = RenderTexture.active;

            Graphics.Blit(
                sourceTexture,
                renderTexture,
                runtimeMaterial,
                0
            );

            RenderTexture.active = previous;
        }

        private void OnEnable()
        {
            if (sourceTexture != null)
                InitializeRenderer();
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            ReleaseResources();
        }

        private void OnDestroy()
        {
            ReleaseResources();
        }

        private void ReleaseResources()
        {
            if (initialized && background != null)
            {
                background.style.backgroundImage =
                    originalBackground;
            }

            if (renderTexture != null)
            {
                renderTexture.Release();
                Destroy(renderTexture);
                renderTexture = null;
            }

            if (runtimeMaterial != null)
            {
                Destroy(runtimeMaterial);
                runtimeMaterial = null;
            }

            background = null;
            initialized = false;
        }
    }
}
