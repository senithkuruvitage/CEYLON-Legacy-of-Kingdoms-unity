using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Ceylon.EditorTools
{
    public static class MainMenuSceneGenerator
    {
        private const string ScenePath =
            "Assets/_CEYLON/Scenes/Menus/MainMenu.unity";

        private const string PanelPath =
            "Assets/_CEYLON/Settings/UI/MainMenuPanelSettings.asset";

        private const string UxmlPath =
            "Assets/_CEYLON/UI/MainMenu/Views/MainMenu.uxml";

        [MenuItem("CEYLON/UI/Generate Main Menu Scene")]
        public static void Generate()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError(
                    "[CEYLON UI] Stop Play Mode first."
                );
                return;
            }

            var visualTree =
                AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                    UxmlPath
                );

            if (visualTree == null)
            {
                Debug.LogError(
                    "[CEYLON UI] MainMenu UXML not found."
                );
                return;
            }

            if (System.IO.File.Exists(ScenePath))
            {
                Debug.LogWarning(
                    "[CEYLON UI] Main Menu scene already exists."
                );
                return;
            }

            if (!EditorSceneManager
                .SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var panel =
                AssetDatabase.LoadAssetAtPath<PanelSettings>(
                    PanelPath
                );

            if (panel == null)
            {
                panel =
                    ScriptableObject.CreateInstance<PanelSettings>();

                panel.scaleMode =
                    PanelScaleMode.ScaleWithScreenSize;

                panel.referenceResolution =
                    new Vector2Int(1920, 1080);

                panel.screenMatchMode =
                    PanelScreenMatchMode.MatchWidthOrHeight;

                panel.match = 0.5f;

                AssetDatabase.CreateAsset(panel, PanelPath);
            }

            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                NewSceneMode.Single
            );

            var cameraObject = new GameObject("Main Camera");

            cameraObject.tag = "MainCamera";

            var camera = cameraObject.AddComponent<Camera>();

            camera.clearFlags = CameraClearFlags.SolidColor;

            camera.backgroundColor =
                new Color32(16, 20, 17, 255);

            cameraObject.AddComponent<AudioListener>();

            var uiObject = new GameObject("Main Menu UI");

            var document = uiObject.AddComponent<UIDocument>();

            document.panelSettings = panel;
            document.visualTreeAsset = visualTree;
            document.sortingOrder = 0;

            EditorUtility.SetDirty(panel);

            EditorSceneManager.SaveScene(scene, ScenePath);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeGameObject = uiObject;

            Debug.Log(
                "[CEYLON UI] Main Menu scene created successfully."
            );
        }
    }
}
