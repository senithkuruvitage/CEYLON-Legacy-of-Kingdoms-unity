using UnityEngine;
using Ceylon.Gameplay.FreeKingdom;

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

            GameObject core = new GameObject("[CEYLON Core]");

            GameManager manager =
                core.AddComponent<GameManager>();

            core.AddComponent<SceneLoader>();
            core.AddComponent<PerformanceManager>();
            core.AddComponent<SettingsManager>();
            core.AddComponent<AudioManager>();
            core.AddComponent<SaveManager>();
            core.AddComponent<LocalizationManager>();
            core.AddComponent<CampaignManager>();
            core.AddComponent<GameModeManager>();
            core.AddComponent<FreeKingdomSession>();

            manager.SetState(GameState.MainMenu);

            Debug.Log("[CEYLON] Core systems initialized.");
        }
    }
}