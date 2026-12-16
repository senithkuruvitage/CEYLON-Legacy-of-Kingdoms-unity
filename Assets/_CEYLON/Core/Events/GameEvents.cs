using System;

namespace Ceylon.Core
{
    public static class GameEvents
    {
        public static event Action<GameState> StateChanged;
        public static event Action<float> LoadingProgress;

        public static void RaiseStateChanged(GameState state)
        {
            StateChanged?.Invoke(state);
        }

        public static void RaiseLoadingProgress(float progress)
        {
            LoadingProgress?.Invoke(progress);
        }
    }
}
