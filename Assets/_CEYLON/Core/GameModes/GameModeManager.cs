using System;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace Ceylon.Core
{
    [AutoStaticsCleanup]
    [DisallowMultipleComponent]
    public sealed partial class GameModeManager : MonoBehaviour
    {
        public static GameModeManager Instance
        {
            get;
            private set;
        }

        public GameMode SelectedMode
        {
            get;
            private set;
        } = GameMode.None;

        public bool HasSelectedMode =>
            SelectedMode != GameMode.None;

        public bool IsHistoricalCampaign =>
            SelectedMode == GameMode.HistoricalCampaign;

        public bool IsFreeKingdom =>
            SelectedMode == GameMode.FreeKingdom;

        public event Action<GameMode> ModeChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;

            Debug.Log(
                "[CEYLON] Game Mode Manager initialized."
            );
        }

        public bool SelectMode(GameMode mode)
        {
            if (mode != GameMode.HistoricalCampaign &&
                mode != GameMode.FreeKingdom)
            {
                return false;
            }

            if (SelectedMode == mode)
                return true;

            SelectedMode = mode;

            Debug.Log(
                $"[CEYLON] Game Mode selected: {mode}"
            );

            ModeChanged?.Invoke(SelectedMode);

            return true;
        }

        public void ClearSelection()
        {
            if (SelectedMode == GameMode.None)
                return;

            SelectedMode = GameMode.None;

            ModeChanged?.Invoke(SelectedMode);

            Debug.Log(
                "[CEYLON] Game Mode selection cleared."
            );
        }

        private void OnDestroy()
        {
            if (Instance != this)
                return;

            Instance = null;
            ModeChanged = null;
        }
    }
}
