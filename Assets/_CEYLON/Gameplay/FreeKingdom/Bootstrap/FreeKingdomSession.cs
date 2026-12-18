using System;
using System.Collections;
using System.IO;
using Ceylon.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ceylon.Gameplay.FreeKingdom
{
    [DisallowMultipleComponent]
    public sealed class FreeKingdomSession : MonoBehaviour
    {
        public const string WorldScene = "FreeKingdomWorld";
        public const string DraftFile = "FreeKingdomSetupDraft.json";

        // Lives on the existing persistent CEYLON Core object, not in PlayerPrefs.
        public FreeKingdomSetup CurrentSetup { get; private set; }
        public bool HasActiveWorld { get; private set; }

        private FreeKingdomLoadingScreen loadingScreen;
        private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            CloseLoadingScreen();
        }
        private void CloseLoadingScreen()
        {
            loadingScreen?.Dispose();
            loadingScreen = null;
        }

        public bool TryLaunch(FreeKingdomSetup setup, out string error)
        {
            error = null;
            if (setup == null) { error = "Setup is missing."; return false; }
            if (!setup.TryValidate(out error)) return false;

            SceneLoader loader = GetComponent<SceneLoader>();
            if (loader == null || GameManager.Instance == null || GameModeManager.Instance == null)
            { error = "Core systems are unavailable."; return false; }
            if (loader.IsLoading || CurrentSetup != null)
            { error = "A game is already starting or active."; return false; }
            if (!Application.CanStreamedLevelBeLoaded(WorldScene))
            { error = "FreeKingdomWorld is not enabled in the build scene list."; return false; }

            try
            {
                string json = JsonUtility.ToJson(setup, true);
                // Preserve the existing diagnostic draft format. It is not a saved game.
                Directory.CreateDirectory(Application.persistentDataPath);
                File.WriteAllText(Path.Combine(Application.persistentDataPath, DraftFile), json);
                CurrentSetup = JsonUtility.FromJson<FreeKingdomSetup>(json);
                HasActiveWorld = false;
                GameModeManager.Instance.SelectMode(GameMode.FreeKingdom);
                loadingScreen = new FreeKingdomLoadingScreen(transform, CurrentSetup);
                StartCoroutine(PresentAndLoad(loader));
                Debug.Log("[CEYLON] Free Kingdom setup accepted; loading world.");
                return true;
            }
            catch (Exception exception)
            {
                CloseLoadingScreen();
                CurrentSetup = null;
                HasActiveWorld = false;
                error = "Unable to prepare the world.";
                Debug.LogError("[CEYLON] " + exception);
                return false;
            }
        }

        private IEnumerator PresentAndLoad(SceneLoader loader)
        {
            GameManager.Instance.SetState(GameState.Loading);
            if (loadingScreen != null) yield return loadingScreen.FadeIn();
            loader.LoadScene(WorldScene, GameState.Loading);
            // SceneLoader validates availability again; avoid staying on a failed launch.
            if (!loader.IsLoading && SceneManager.GetActiveScene().name != WorldScene)
            {
                Debug.LogError("[CEYLON] Scene loading did not start.");
                loadingScreen?.ShowFailure(ReturnToMenu);
            }
        }

        private void ReturnToMenu()
        {
            var loader = GetComponent<SceneLoader>();
            if (loader != null && !loader.IsLoading)
                loader.LoadScene("MainMenu", GameState.MainMenu);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "MainMenu")
            {
                CloseLoadingScreen();
                CurrentSetup = null;
                HasActiveWorld = false;
                return;
            }
            if (scene.name != WorldScene) return;

            if (CurrentSetup == null)
            {
                Debug.LogWarning("[CEYLON] Open Free Kingdom through Create Kingdom; no active setup.");
                return;
            }

            StartCoroutine(InitializeWorld(scene));
        }

        private IEnumerator InitializeWorld(Scene scene)
        {
            var loader = GetComponent<SceneLoader>();
            while (loader != null && loader.IsLoading) yield return null;
            loadingScreen?.BeginWorld();
            // Allow a frame to display the real world-generation stage before synchronous terrain creation.
            yield return null;
            yield return null;
            bool success = false;
            try
            {
                FreeKingdomWorldFoundation.Create(scene, CurrentSetup);
                success = true;
            }
            catch (Exception exception)
            {
                Debug.LogError("[CEYLON] Prototype world initialization failed: " + exception);
            }
            if (!success)
            {
                HasActiveWorld = false;
                if (loadingScreen != null) loadingScreen.ShowFailure(ReturnToMenu);
                else ReturnToMenu();
                yield break;
            }
            HasActiveWorld = true;
            var s = CurrentSetup;
            Debug.Log($"[CEYLON] Free Kingdom world loaded: {s.kingdomName} | Ruler: {s.rulerName} | Civilization: {s.civilization}");
            Debug.Log($"[CEYLON] Setup received: {s.kingdoms.Count} kingdoms | Local: {s.localFriends} friends / {s.localEnemies} enemies | World: {s.worldFriends} friends / {s.worldEnemies} enemies | Population: {s.populationLimit}");
            if (loadingScreen != null) yield return loadingScreen.Complete();
            CloseLoadingScreen();
            GameManager.Instance.SetState(GameState.Playing);
        }
    }
}
