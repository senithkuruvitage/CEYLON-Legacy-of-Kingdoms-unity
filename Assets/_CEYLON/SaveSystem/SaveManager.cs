using Unity.Scripting.LifecycleManagement;
using System;
using System.IO;
using UnityEngine;

namespace Ceylon.Core
{
    [AutoStaticsCleanup]
    public sealed partial class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

        public const int CurrentSaveVersion = 1;
        public const int MaximumSlots = 10;

        private string SaveDirectory =>
            Path.Combine(Application.persistentDataPath, "Saves");

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;

            try
            {
                Directory.CreateDirectory(SaveDirectory);

                Debug.Log("[CEYLON] Save Manager initialized.");
                Debug.Log($"[CEYLON] Save Directory: {SaveDirectory}");
            }
            catch (Exception exception)
            {
                Debug.LogError(exception.Message);
            }
        }

        private bool IsValidSlot(int slot)
        {
            return slot >= 0 && slot <= MaximumSlots;
        }

        private string GetSavePath(int slot)
        {
            return Path.Combine(
                SaveDirectory,
                $"save_{slot:D2}.json"
            );
        }

        public bool SaveGame(int slot, SaveData data)
        {
            if (!IsValidSlot(slot) || data == null)
                return false;

            string path = GetSavePath(slot);
            string temporaryPath = path + ".tmp";

            try
            {
                Directory.CreateDirectory(SaveDirectory);

                data.saveVersion = CurrentSaveVersion;
                data.savedAtUtc = DateTime.UtcNow.ToString("O");

                File.WriteAllText(
                    temporaryPath,
                    JsonUtility.ToJson(data, true)
                );

                if (File.Exists(path))
                    File.Copy(path, path + ".bak", true);

                if (File.Exists(path))
                {
                    File.Replace(temporaryPath, path, null);
                }
                else
                {
                    File.Move(temporaryPath, path);
                }

                Debug.Log($"[CEYLON] Game saved: Slot {slot}");

                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    $"[CEYLON] Save failed: {exception.Message}"
                );

                return false;
            }
        }

        public SaveData LoadGame(int slot)
        {
            if (!IsValidSlot(slot))
                return null;

            string path = GetSavePath(slot);

            SaveData data = ReadSave(path);

            if (data == null)
                data = ReadSave(path + ".bak");

            if (data != null)
                Debug.Log($"[CEYLON] Game loaded: Slot {slot}");

            return data;
        }

        private SaveData ReadSave(string path)
        {
            if (!File.Exists(path))
                return null;

            try
            {
                var data = JsonUtility.FromJson<SaveData>(
                    File.ReadAllText(path)
                );

                if (data == null ||
                    data.saveVersion != CurrentSaveVersion ||
                    string.IsNullOrWhiteSpace(data.savedAtUtc))
                    return null;

                return data;
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"[CEYLON] Invalid save: {exception.Message}"
                );

                return null;
            }
        }

        public bool HasSave(int slot)
        {
            if (!IsValidSlot(slot))
                return false;

            string path = GetSavePath(slot);

            return File.Exists(path) ||
                   File.Exists(path + ".bak");
        }

        public bool AutoSave(SaveData data)
        {
            return SaveGame(0, data);
        }

        public bool DeleteSave(int slot)
        {
            if (!IsValidSlot(slot))
                return false;

            try
            {
                string path = GetSavePath(slot);

                File.Delete(path);
                File.Delete(path + ".bak");
                File.Delete(path + ".tmp");

                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError(exception.Message);
                return false;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
