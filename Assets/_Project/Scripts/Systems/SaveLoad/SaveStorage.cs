using System;
using System.IO;
using UnityEngine;

namespace CC.Systems.SaveLoad
{
    /// <summary>
    /// Crash-safe file storage helper shared by SaveManager and MainMenuController.
    /// Uses atomic temp-file writes with automatic .bak fallback on corrupted primary files.
    /// </summary>
    public static class SaveStorage
    {
        public const int AutoSaveSlot = 0;
        public const int MaxManualSlots = 3;
        public const int CurrentFormatVersion = 1;

        public static string GetSaveDirectory()
        {
            return Path.Combine(Application.persistentDataPath, "Saves");
        }

        public static string GetSlotPath(int slotIndex)
        {
            string dir = GetSaveDirectory();
            return slotIndex == AutoSaveSlot
                ? Path.Combine(dir, "save_auto.json")
                : Path.Combine(dir, $"save_slot_{slotIndex}.json");
        }

        public static string GetBackupPath(string primaryPath) => primaryPath + ".bak";
        public static string GetTempPath(string primaryPath) => primaryPath + ".tmp";

        public static bool HasSave(int slotIndex)
        {
            string primary = GetSlotPath(slotIndex);
            return File.Exists(primary) || File.Exists(GetBackupPath(primary));
        }

        /// <summary>
        /// Writes JSON atomically via .tmp -> rotate previous to .bak -> move .tmp into place.
        /// </summary>
        public static bool WriteAtomic(int slotIndex, SaveData data, out string error)
        {
            error = null;
            if (data == null)
            {
                error = "SaveData is null.";
                return false;
            }

            try
            {
                string dir = GetSaveDirectory();
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string primaryPath = GetSlotPath(slotIndex);
                string tempPath = GetTempPath(primaryPath);
                string backupPath = GetBackupPath(primaryPath);

                data.meta.formatVersion = CurrentFormatVersion;
                string json = JsonUtility.ToJson(data, prettyPrint: true);

                // Write and flush to temp file first
                using (var fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                using (var sw = new StreamWriter(fs))
                {
                    sw.Write(json);
                    sw.Flush();
                    fs.Flush(true);
                }

                // Atomically swap into primary while preserving last known good file in .bak
                if (File.Exists(primaryPath))
                {
                    try
                    {
                        File.Replace(tempPath, primaryPath, backupPath, ignoreMetadataErrors: true);
                    }
                    catch
                    {
                        if (File.Exists(backupPath)) File.Delete(backupPath);
                        File.Move(primaryPath, backupPath);
                        File.Move(tempPath, primaryPath);
                    }
                }
                else
                {
                    File.Move(tempPath, primaryPath);
                }

                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                try
                {
                    string tmp = GetTempPath(GetSlotPath(slotIndex));
                    if (File.Exists(tmp)) File.Delete(tmp);
                }
                catch { }
                return false;
            }
        }

        /// <summary>
        /// Reads and deserializes a save slot defensively, falling back to .bak if primary is corrupted.
        /// </summary>
        public static SaveData ReadSlot(int slotIndex, out bool loadedFromBackup, out string error)
        {
            loadedFromBackup = false;
            error = null;

            string primaryPath = GetSlotPath(slotIndex);
            string backupPath = GetBackupPath(primaryPath);

            if (TryReadFile(primaryPath, out var primaryData, out string primaryErr))
            {
                return primaryData;
            }

            if (File.Exists(backupPath))
            {
                if (TryReadFile(backupPath, out var backupData, out string backupErr))
                {
                    loadedFromBackup = true;
                    Debug.LogWarning($"[SaveStorage] Primary save at slot {slotIndex} was unreadable ({primaryErr}); recovered from backup.");
                    try { File.Copy(backupPath, primaryPath, overwrite: true); } catch { }
                    return backupData;
                }
                error = $"Primary failed ({primaryErr}); backup failed ({backupErr})";
                return null;
            }

            error = primaryErr ?? "Save file not found.";
            return null;
        }

        public static SaveMetaData ReadMeta(int slotIndex)
        {
            var data = ReadSlot(slotIndex, out _, out _);
            return data?.meta;
        }

        public static int FindMostRecentSlot()
        {
            int bestSlot = -1;
            DateTime bestTime = DateTime.MinValue;

            for (int i = AutoSaveSlot; i <= MaxManualSlots; i++)
            {
                string primary = GetSlotPath(i);
                string backup = GetBackupPath(primary);
                string candidate = null;
                if (TryReadFile(primary, out _, out _))
                {
                    candidate = primary;
                }
                else if (TryReadFile(backup, out _, out _))
                {
                    candidate = backup;
                }

                if (candidate != null)
                {
                    var fileTime = File.GetLastWriteTime(candidate);
                    if (fileTime > bestTime)
                    {
                        bestTime = fileTime;
                        bestSlot = i;
                    }
                }
            }

            return bestSlot;
        }

        private static bool TryReadFile(string path, out SaveData data, out string error)
        {
            data = null;
            error = null;
            if (!File.Exists(path))
            {
                error = "File does not exist.";
                return false;
            }

            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json))
                {
                    error = "File is empty.";
                    return false;
                }

                var parsed = JsonUtility.FromJson<SaveData>(json);
                if (parsed == null)
                {
                    error = "Deserialized SaveData is null.";
                    return false;
                }

                // Ensure nested sections exist (handles partial / legacy saves safely)
                parsed.meta ??= new SaveMetaData();
                parsed.profile ??= new PlayerProfileSaveData();
                parsed.timeAndProject ??= new TimeAndProjectSaveData();
                parsed.stats ??= new StatsSaveData();
                parsed.progression ??= new ProgressionSaveData();
                parsed.progression.EnsureValidLists();

                if (parsed.meta.formatVersion > CurrentFormatVersion)
                {
                    error = $"Save format version {parsed.meta.formatVersion} is newer than supported version {CurrentFormatVersion}.";
                    return false;
                }

                if (string.IsNullOrEmpty(parsed.meta.timestamp) || parsed.timeAndProject.currentDay < 1)
                {
                    error = "Save file is missing required metadata (corrupted or empty JSON).";
                    return false;
                }

                data = parsed;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }
}
