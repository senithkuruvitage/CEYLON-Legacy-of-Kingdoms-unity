using Unity.Scripting.LifecycleManagement;
using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using Ceylon.Core;

namespace Ceylon.EditorTools
{
    [AutoStaticsCleanup]
    public static partial class CoreIntegrationTest
    {
        private static int passed;
        private static int failed;

        [MenuItem("CEYLON/Testing/Run Core Integration Tests")]
        public static void Run()
        {
            if (!Application.isPlaying)
            {
                Debug.LogError(
                    "[CEYLON TEST] Enter Play Mode first."
                );
                return;
            }

            passed = 0;
            failed = 0;

            Debug.Log(
                "========== CEYLON CORE INTEGRATION TEST =========="
            );

            Test("Game Manager", () =>
                GameManager.Instance != null);

            Test("Scene Loader", () =>
                GameManager.Instance != null &&
                GameManager.Instance.GetComponent<SceneLoader>() != null);

            Test("Settings Manager", () =>
                SettingsManager.Instance != null);

            Test("Performance Manager", () =>
                PerformanceManager.Instance != null);

            Test("Audio Manager", () =>
                AudioManager.Instance != null);

            Test("Save Manager", () =>
                SaveManager.Instance != null);

            Test("Localization Manager", () =>
                LocalizationManager.Instance != null &&
                LocalizationManager.Instance.IsReady);

            Test("Campaign Manager", () =>
                CampaignManager.Instance != null);

            TestLocalization();
            TestCampaigns();
            TestSettings();
            TestSaveSystem();

            Debug.Log(
                "========== CEYLON TEST RESULTS =========="
            );

            Debug.Log($"[CEYLON TEST] Passed: {passed}");
            Debug.Log($"[CEYLON TEST] Failed: {failed}");
            Debug.Log($"[CEYLON TEST] Total: {passed + failed}");

            if (failed == 0)
            {
                Debug.Log(
                    "[CEYLON TEST] ALL CORE INTEGRATION TESTS PASSED"
                );
            }
            else
            {
                Debug.LogError(
                    "[CEYLON TEST] Integration tests require attention."
                );
            }
        }

        private static void Test(string name, Func<bool> action)
        {
            try
            {
                if (action())
                {
                    passed++;
                    Debug.Log($"[CEYLON TEST] PASS: {name}");
                }
                else
                {
                    failed++;
                    Debug.LogError($"[CEYLON TEST] FAIL: {name}");
                }
            }
            catch (Exception exception)
            {
                failed++;

                Debug.LogError(
                    $"[CEYLON TEST] FAIL: {name} — {exception.Message}"
                );
            }
        }

        private static void TestLocalization()
        {
            var manager = LocalizationManager.Instance;
            var settings = SettingsManager.Instance;

            if (manager == null || settings == null)
                return;

            string original = manager.CurrentLanguage;
            string originalPreference = settings.Settings.language;

            try
            {
                foreach (string code in new[] { "en", "si", "ta" })
                {
                    Test($"Language Switching: {code}", () =>
                        manager.SetLanguage(code, false) &&
                        manager.CurrentLanguage == code);
                }

                Test("Invalid Language Rejected", () =>
                    !manager.SetLanguage("invalid", false));

                Test("Language Preference Persistence", () =>
                {
                    if (!manager.SetLanguage("si", true))
                        return false;

                    settings.LoadSettings();

                    return settings.Settings.language == "si";
                });
            }
            finally
            {
                manager.SetLanguage(original, false);

                settings.Settings.language = originalPreference;
                settings.SaveSettings();
                settings.ApplySettings();
            }
        }

        private static void TestCampaigns()
        {
            var manager = CampaignManager.Instance;

            if (manager == null)
                return;

            Test("16 Historical Campaigns Registered", () =>
                manager.Campaigns.Count == 16);

            Test("Tambapanni Campaign Exists", () =>
                manager.GetCampaign("tambapanni") != null);

            Test("Tambapanni Campaign Selection", () =>
                manager.SelectCampaign("tambapanni"));

            Test("Locked Campaign Rejected", () =>
                !manager.SelectCampaign("anuradhapura"));

            Test("Invalid Campaign Rejected", () =>
                !manager.SelectCampaign("invalid_campaign"));

            Test("Unimplemented Campaign Cannot Start", () =>
                !manager.StartSelectedCampaign());
        }

        private static void TestSettings()
        {
            var manager = SettingsManager.Instance;

            if (manager == null)
                return;

            string originalJson =
                JsonUtility.ToJson(manager.Settings);

            try
            {
                foreach (GraphicsPreset preset in
                    Enum.GetValues(typeof(GraphicsPreset)))
                {
                    Test($"Graphics Preset: {preset}", () =>
                    {
                        manager.SetGraphicsPreset(preset);

                        return manager.Settings.graphicsPreset
                            == preset;
                    });
                }

                Test("Settings Save and Load", () =>
                {
                    manager.SetGraphicsPreset(GraphicsPreset.Low);
                    manager.SaveSettings();
                    manager.LoadSettings();

                    return manager.Settings.graphicsPreset
                        == GraphicsPreset.Low &&
                        manager.Settings.targetFrameRate == 30;
                });
            }
            finally
            {
                JsonUtility.FromJsonOverwrite(
                    originalJson,
                    manager.Settings
                );

                manager.ApplySettings();
                manager.SaveSettings();
            }
        }

        private static void TestSaveSystem()
        {
            var manager = SaveManager.Instance;

            if (manager == null)
                return;

            const int slot = 10;

            string path = Path.Combine(
                Application.persistentDataPath,
                "Saves",
                $"save_{slot:D2}.json"
            );

            if (manager.HasSave(slot) ||
                File.Exists(path + ".tmp"))
            {
                Debug.LogWarning(
                    "[CEYLON TEST] Save tests skipped: Slot 10 occupied."
                );
                return;
            }

            try
            {
                var data = new SaveData
                {
                    saveName = "Core Integration Test",
                    campaignId = "tambapanni",
                    population = 700,
                    food = 500,
                    wood = 300,
                    stone = 200,
                    gold = 100
                };

                Test("Save Game", () =>
                    manager.SaveGame(slot, data));

                Test("Load Game", () =>
                {
                    var loaded = manager.LoadGame(slot);

                    return loaded != null &&
                           loaded.population == 700 &&
                           loaded.food == 500;
                });

                Test("Overwrite Save", () =>
                {
                    data.food = 900;

                    if (!manager.SaveGame(slot, data))
                        return false;

                    return manager.LoadGame(slot)?.food == 900;
                });

                Test("Backup Recovery", () =>
                {
                    if (!File.Exists(path) ||
                        !File.Exists(path + ".bak"))
                        return false;

                    File.WriteAllText(path, "CORRUPTED_TEST_DATA");

                    var recovered = manager.LoadGame(slot);

                    return recovered != null &&
                           recovered.food == 500;
                });

                Test("Invalid Save Slot Rejected", () =>
                    !manager.SaveGame(-1, data));
            }
            finally
            {
                Test("Test Save Cleanup", () =>
                    manager.DeleteSave(slot));
            }
        }
    }
}
