using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ceylon.Core
{
    public sealed class SceneLoader : MonoBehaviour
    {
        public bool IsLoading { get; private set; }

        public void LoadScene(
            string sceneName,
            GameState targetState = GameState.Playing)
        {
            if (IsLoading)
                return;

            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[CEYLON] Scene unavailable: {sceneName}");
                return;
            }

            StartCoroutine(LoadSceneRoutine(sceneName, targetState));
        }

        private IEnumerator LoadSceneRoutine(
            string sceneName,
            GameState targetState)
        {
            IsLoading = true;

            GameManager.Instance.SetState(GameState.Loading);

            AsyncOperation operation =
                SceneManager.LoadSceneAsync(sceneName);

            while (!operation.isDone)
            {
                float progress =
                    Mathf.Clamp01(operation.progress / 0.9f);

                GameEvents.RaiseLoadingProgress(progress);
                yield return null;
            }

            IsLoading = false;

            GameEvents.RaiseLoadingProgress(1f);
            GameManager.Instance.SetState(targetState);
        }
    }
}
