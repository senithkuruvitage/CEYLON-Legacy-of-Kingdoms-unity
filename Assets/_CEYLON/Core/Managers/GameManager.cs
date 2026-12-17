using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Ceylon.Core
{
    [AutoStaticsCleanup]
    public sealed partial class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState CurrentState { get; private set; }
            = GameState.Booting;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void SetState(GameState state)
        {
            if (CurrentState == state)
                return;

            CurrentState = state;
            Time.timeScale = state == GameState.Paused ? 0f : 1f;

            GameEvents.RaiseStateChanged(state);
            Debug.Log($"[CEYLON] Game State: {state}");
        }

        public void PauseGame()
        {
            if (CurrentState == GameState.Playing)
                SetState(GameState.Paused);
        }

        public void ResumeGame()
        {
            if (CurrentState == GameState.Paused)
                SetState(GameState.Playing);
        }

        public void QuitGame()
        {
            Application.Quit();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
