#if UNITY_EDITOR

using UnityEngine;

namespace Ceylon.Core
{
    public static class SaveSystemSmokeTest
    {
        [UnityEditor.MenuItem("CEYLON/Testing/Test Save System")]
        private static void RunTest()
        {
            var manager = SaveManager.Instance;

            if (!Application.isPlaying || manager == null)
            {
                Debug.LogError("[CEYLON TEST] Enter Play Mode first.");
                return;
            }

            const int slot = 10;

            if (manager.HasSave(slot))
            {
                Debug.LogError("[CEYLON TEST] Slot 10 is occupied. Test cancelled.");
                return;
            }

            try
            {
                var data = new SaveData
                {
                    saveName = "Development Test",
                    campaignId = "tambapanni",
                    population = 700,
                    food = 500,
                    wood = 300,
                    stone = 200,
                    gold = 100
                };

                if (!manager.SaveGame(slot, data))
                    throw new System.Exception("Save failed.");

                Debug.Log("[CEYLON TEST] Save: PASSED");

                var loaded = manager.LoadGame(slot);

                if (loaded == null ||
                    loaded.population != 700 ||
                    loaded.food != 500)
                    throw new System.Exception("Load validation failed.");

                Debug.Log("[CEYLON TEST] Load: PASSED");

                data.food = 900;

                if (!manager.SaveGame(slot, data))
                    throw new System.Exception("Overwrite failed.");

                loaded = manager.LoadGame(slot);

                if (loaded == null || loaded.food != 900)
                    throw new System.Exception("Overwrite validation failed.");

                Debug.Log("[CEYLON TEST] Overwrite: PASSED");
                Debug.Log("[CEYLON TEST] All save smoke tests passed.");
            }
            catch (System.Exception exception)
            {
                Debug.LogError($"[CEYLON TEST] FAILED: {exception.Message}");
            }
            finally
            {
                if (manager.DeleteSave(slot))
                    Debug.Log("[CEYLON TEST] Test data cleaned.");
            }
        }
    }
}

#endif
