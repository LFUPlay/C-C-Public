using System;
using System.Collections.Generic;
using UnityEngine;
using CC.Core;

namespace CC.Systems.SaveLoad
{
    [Serializable]
    public struct StoryFlagEntry
    {
        public string key;
        public int value;

        public StoryFlagEntry(string key, int value)
        {
            this.key = key;
            this.value = value;
        }
    }

    [Serializable]
    public class SaveMetaData
    {
        public int formatVersion = 1;
        public string saveVersion = "0.1.0";
        public string timestamp;
        public float playTimeSeconds;
        public int currentDay;
        public DayPhase currentPhase;
        public float projectProgress;
        public string saveName = "Manual Save";
        public string playerName = "Dev";
        public PlayerGender playerGender = PlayerGender.Male;
    }

    [Serializable]
    public class TimeAndProjectSaveData
    {
        public int currentDay = 1;
        public int currentHour = 8;
        public DayPhase currentPhase = DayPhase.Morning;
        public int totalDeadlineDays = 30;
        public float projectProgress = 0f;
        public string projectName = "Indie Dream";
    }

    [Serializable]
    public class StatsSaveData
    {
        public int money = 500;
        public float playerFatigue = 0f;
        public float heroineFatigue = 0f;
        public float affection = 10f;
        public float trust = 10f;
        public float houseworkSkill = 0f;
    }

    [Serializable]
    public class ProgressionSaveData
    {
        public List<string> ownedUpgradeIds = new List<string>();
        public List<string> seenEventIds = new List<string>();
        public List<StoryFlagEntry> storyFlagsList = new List<StoryFlagEntry>();
        public List<StoryFlagEntry> eventLastTriggeredDays = new List<StoryFlagEntry>();
        public string currentOutfitId = "outfit_casual";
        public string currentRoomId = "room_studio";

        // Daily / action runtime state preserved across saves
        public int consecutiveWorkHours = 0;
        public bool isDay1LunchShopPending = false;
        public int dayStartRecordedDay = 0;
        public int dayStartMoney = 500;
        public float dayStartProgress = 0f;
        public float dayStartAffection = 10f;

        // Runtime dictionary cache for O(1) lookups
        [NonSerialized]
        private Dictionary<string, int> flagsCache;

        public void EnsureValidLists()
        {
            ownedUpgradeIds ??= new List<string>();
            seenEventIds ??= new List<string>();
            storyFlagsList ??= new List<StoryFlagEntry>();
            eventLastTriggeredDays ??= new List<StoryFlagEntry>();
            flagsCache = null;
        }

        private void EnsureCache()
        {
            if (flagsCache != null) return;
            storyFlagsList ??= new List<StoryFlagEntry>();
            flagsCache = new Dictionary<string, int>();
            foreach (var entry in storyFlagsList)
            {
                if (!string.IsNullOrEmpty(entry.key))
                    flagsCache[entry.key] = entry.value;
            }
        }

        public int GetFlag(string key, int defaultValue = 0)
        {
            if (string.IsNullOrEmpty(key)) return defaultValue;
            EnsureCache();
            return flagsCache.TryGetValue(key, out int val) ? val : defaultValue;
        }

        public void SetFlag(string key, int value)
        {
            if (string.IsNullOrEmpty(key)) return;
            EnsureCache();
            flagsCache[key] = value;

            int index = storyFlagsList.FindIndex(e => e.key == key);
            if (index >= 0)
            {
                storyFlagsList[index] = new StoryFlagEntry(key, value);
            }
            else
            {
                storyFlagsList.Add(new StoryFlagEntry(key, value));
            }
        }

        public void AddFlag(string key, int delta = 1)
        {
            int current = GetFlag(key, 0);
            SetFlag(key, current + delta);
        }

        public bool HasFlag(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            EnsureCache();
            return flagsCache.ContainsKey(key);
        }
    }

    [Serializable]
    public class PlayerProfileSaveData
    {
        public string playerName = "Dev";
        public PlayerGender playerGender = PlayerGender.Male;
        public string studioName = "C&C Studio";
    }

    [Serializable]
    public class SaveData
    {
        public SaveMetaData meta = new SaveMetaData();
        public PlayerProfileSaveData profile = new PlayerProfileSaveData();
        public TimeAndProjectSaveData timeAndProject = new TimeAndProjectSaveData();
        public StatsSaveData stats = new StatsSaveData();
        public ProgressionSaveData progression = new ProgressionSaveData();
    }
}
