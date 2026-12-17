using UnityEngine;
using UnityEngine.UIElements;

namespace Ceylon.UI
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class CinematicBackgroundController : MonoBehaviour
    {
        [Header("Cinematic Motion")]

        [SerializeField]
        private bool enableMotion = true;

        [SerializeField, Range(0.01f, 0.08f)]
        private float zoomAmount = 0.025f;

        [SerializeField, Range(10f, 120f)]
        private float zoomDuration = 45f;

        [SerializeField, Range(0f, 20f)]
        private float parallaxStrength = 8f;

        [SerializeField]
        private float smoothing = 2f;

        [Header("Cinematic Lighting")]

        [SerializeField]
        private bool enableLighting = true;

        private VisualElement root;
        private VisualElement background;

        private Vector2 pointerPosition;
        private Vector2 currentOffset;

        private float elapsed;

        private void OnEnable()
        {
            root = GetComponent<UIDocument>()
                .rootVisualElement;

            background = root.Q<VisualElement>("background");

            if (background == null)
            {
                Debug.LogWarning(
                    "[CEYLON CINEMATIC] Background not found."
                );

                return;
            }

            root.RegisterCallback<PointerMoveEvent>(
                OnPointerMove,
                TrickleDown.TrickleDown
            );

            root.RegisterCallback<PointerLeaveEvent>(
                OnPointerLeave
            );

            Debug.Log(
                "[CEYLON CINEMATIC] Background initialized."
            );
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (SettingsSuspensionActive)
                return;

            if (root == null)
                return;

            float width = root.resolvedStyle.width;
            float height = root.resolvedStyle.height;

            if (width <= 0 || height <= 0)
                return;

            Vector2 position = root.WorldToLocal(
                new Vector2(evt.position.x, evt.position.y)
            );

            pointerPosition = new Vector2(
                Mathf.Clamp(position.x / width * 2f - 1f, -1f, 1f),
                Mathf.Clamp(position.y / height * 2f - 1f, -1f, 1f)
            );
        }

        private void OnPointerLeave(PointerLeaveEvent evt)
        {
            if (evt.target == root)
                pointerPosition = Vector2.zero;
        }

        private bool settingsSuspended;

        private bool SettingsSuspensionActive =>
            background != null &&
            background.parent != null &&
            background.parent.ClassListContains(
                "ceylon-settings-suspended"
            );

        private void Update()
        {
            if (background == null)
                return;

            bool suspended = SettingsSuspensionActive;

            if (settingsSuspended != suspended)
            {
                settingsSuspended = suspended;

                Debug.Log(
                    suspended
                        ? "[CEYLON PERFORMANCE] Background motion paused."
                        : "[CEYLON PERFORMANCE] Background motion resumed."
                );
            }

            if (settingsSuspended)
                return;

            elapsed += Time.unscaledDeltaTime;

            if (enableMotion)
            {
                float wave = Mathf.Sin(
                    elapsed * Mathf.PI * 2f / zoomDuration
                );

                float zoom =
                    1.04f + (wave + 1f) * 0.5f * zoomAmount;

                background.style.scale =
                    new Scale(new Vector3(zoom, zoom, 1f));

                Vector2 targetOffset =
                    -pointerPosition * parallaxStrength;

                currentOffset = Vector2.Lerp(
                    currentOffset,
                    targetOffset,
                    1f - Mathf.Exp(
                        -smoothing * Time.unscaledDeltaTime
                    )
                );

                background.style.translate = new Translate(
                    new Length(currentOffset.x),
                    new Length(currentOffset.y),
                    0f
                );
            }
            else
            {
                background.style.scale =
                    new Scale(Vector3.one);

                background.style.translate =
                    new Translate(
                        new Length(0),
                        new Length(0),
                        0f
                    );
            }

            if (enableLighting)
            {
                float light = 0.98f +
                    Mathf.Sin(elapsed * 0.15f) * 0.02f;

                background.style.unityBackgroundImageTintColor =
                    new StyleColor(
                        new Color(light, light, light, 1f)
                    );
            }
            else
            {
                background.style.unityBackgroundImageTintColor =
                    new StyleColor(Color.white);
            }
        }

        private void OnDisable()
        {
            if (root != null)
            {
                root.UnregisterCallback<PointerMoveEvent>(
                    OnPointerMove,
                    TrickleDown.TrickleDown
                );

                root.UnregisterCallback<PointerLeaveEvent>(
                    OnPointerLeave
                );
            }

            if (background != null)
            {
                background.style.scale =
                    new Scale(Vector3.one);

                background.style.translate =
                    new Translate(
                        new Length(0),
                        new Length(0),
                        0f
                    );

                background.style.unityBackgroundImageTintColor =
                    new StyleColor(Color.white);
            }

            root = null;
            background = null;
            pointerPosition = Vector2.zero;
            currentOffset = Vector2.zero;
            elapsed = 0f;
        }
    }
}
