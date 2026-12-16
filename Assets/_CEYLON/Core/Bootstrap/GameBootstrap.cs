using UnityEngine;

namespace Ceylon.Core
{
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            if (GameManager.Instance != null)
                return;

            Application.targetFrameRate = 30;
            QualitySettings.vSyncCount = 0;

            GameObject core = new GameObject("[CEYLON Core]");

            GameManager manager = core.AddComponent<GameManager>();
            core.AddComponent<SceneLoader>();

            manager.SetState(GameState.MainMenu);

            Debug.Log("[CEYLON] Core systems initialized.");
            Debug.Log("[CEYLON] Target FPS: 30");
        }
    }
}
