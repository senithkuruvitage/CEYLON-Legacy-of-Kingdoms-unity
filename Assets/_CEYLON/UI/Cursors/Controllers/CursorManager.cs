using UnityEngine;
using UnityEngine.UIElements;

namespace Ceylon.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class CursorManager : MonoBehaviour
    {
        private const string LoadingClass =
            "ceylon-cursor-loading";

        private UIDocument document;

        public bool IsLoading { get; private set; }

        private void Awake()
        {
            document = GetComponent<UIDocument>();
        }

        private void Start()
        {
            ApplyCursorState();
        }

        public void SetLoading(bool loading)
        {
            IsLoading = loading;

            ApplyCursorState();
        }

        public void ResetCursor()
        {
            SetLoading(false);
        }

        private void ApplyCursorState()
        {
            if (document == null)
                return;

            VisualElement root =
                document.rootVisualElement;

            if (root == null)
                return;

            root.EnableInClassList(
                LoadingClass,
                IsLoading
            );
        }

        private void OnDisable()
        {
            ResetCursor();
        }

        [ContextMenu("Preview Loading Cursor")]
        private void PreviewLoading()
        {
            if (Application.isPlaying)
                SetLoading(true);
        }

        [ContextMenu("Restore Default Cursor")]
        private void PreviewDefault()
        {
            if (Application.isPlaying)
                ResetCursor();
        }
    }
}
