using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using Yarn.Unity;
using CC.Core;
using CC.Systems.SaveLoad;
using CC.Systems.Stats;
using CC.Systems.Time;
using CC.Systems.Project;

namespace CC.Systems.Events
{
    /// <summary>
    /// Shared bridge between Yarn Spinner 3 and C&C: Code & Canvas systems.
    /// Populates protagonist/studio/pronoun variables and registers global Yarn commands
    /// so both Prologue and Main Game .yarn scripts can drive stats, flags, and UI.
    /// </summary>
    public static class CCYarnBridge
    {
        private static readonly ConditionalWeakTable<DialogueRunner, HashSet<string>> RunnerCommands
            = new ConditionalWeakTable<DialogueRunner, HashSet<string>>();

        private static bool nodeAppliedStats = false;
        private static readonly HashSet<string> nodeAppliedFlags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private static void RegisterDelegate(DialogueRunner runner, string commandName, Delegate handler)
        {
            if (runner == null || string.IsNullOrEmpty(commandName) || handler == null) return;

            var cmds = RunnerCommands.GetOrCreateValue(runner);
            if (cmds.Remove(commandName))
            {
                runner.RemoveCommandHandler(commandName);
            }

            runner.AddCommandHandler(commandName, handler);
            cmds.Add(commandName);
        }

        public static void BeginNodeTracking()
        {
            nodeAppliedStats = false;
            nodeAppliedFlags.Clear();
        }

        public static void EnsureNodeOutcomesOnSkip(string nodeName)
        {
            if (string.IsNullOrEmpty(nodeName)) return;

            var statMgr = StatManager.Instance;
            var saveMgr = SaveManager.Instance;

            void ApplyStatIfNotApplied(StatType type, float amount)
            {
                if (!nodeAppliedStats && statMgr != null)
                {
                    statMgr.ModifyStat(type, amount);
                }
            }

            void ApplyFlagIfNotApplied(string flagKey, int val)
            {
                if (saveMgr != null && saveMgr.Progression != null && !nodeAppliedFlags.Contains(flagKey))
                {
                    saveMgr.Progression.SetFlag(flagKey, val);
                    EventBus.TriggerFeatureUnlocksChanged();
                }
            }

            switch (nodeName)
            {
                case "Event_Day1_Briefing":
                    ApplyStatIfNotApplied(StatType.Trust, 2f);
                    ApplyFlagIfNotApplied("demo_day1_briefing", 1);
                    break;
                case "Event_Day1_BalconyTalk":
                    ApplyStatIfNotApplied(StatType.Affection, 4f);
                    ApplyStatIfNotApplied(StatType.Trust, 4f);
                    ApplyFlagIfNotApplied("demo_day1_balcony", 1);
                    break;
                case "Event_Day2_Caretaking":
                    ApplyStatIfNotApplied(StatType.HeroineFatigue, -15f);
                    ApplyStatIfNotApplied(StatType.Affection, 5f);
                    ApplyStatIfNotApplied(StatType.Trust, 4f);
                    ApplyFlagIfNotApplied("unlocked_caretaking", 1);
                    break;
                case "Event_Day3_ComedyService":
                    ApplyStatIfNotApplied(StatType.HeroineFatigue, -15f);
                    ApplyStatIfNotApplied(StatType.PlayerFatigue, -15f);
                    ApplyStatIfNotApplied(StatType.Affection, 6f);
                    ApplyStatIfNotApplied(StatType.Trust, 3f);
                    ApplyFlagIfNotApplied("demo_day3_comedy_service", 1);
                    break;
                case "Event_Day4_Outing":
                    ApplyStatIfNotApplied(StatType.Affection, 3f);
                    ApplyStatIfNotApplied(StatType.Trust, 2f);
                    ApplyFlagIfNotApplied("unlocked_outing", 1);
                    break;
                case "Event_Day6_NavySecret":
                    ApplyStatIfNotApplied(StatType.Affection, 8f);
                    ApplyStatIfNotApplied(StatType.Trust, 10f);
                    ApplyFlagIfNotApplied("demo_day6_secret", 1);
                    break;
                case "Event_Day7_Playtest":
                    ApplyStatIfNotApplied(StatType.Affection, 10f);
                    ApplyStatIfNotApplied(StatType.Trust, 8f);
                    ApplyFlagIfNotApplied("demo_day7_playtest", 1);
                    break;
                case "Daily_Dinner":
                    int day = TimeManager.Instance != null ? TimeManager.Instance.CurrentDay : 1;
                    if (day == 1)
                    {
                        ApplyStatIfNotApplied(StatType.Affection, 3f);
                        ApplyStatIfNotApplied(StatType.Trust, 2f);
                    }
                    else if (day == 7)
                    {
                        ApplyStatIfNotApplied(StatType.Affection, 5f);
                        ApplyStatIfNotApplied(StatType.Trust, 5f);
                    }
                    break;
            }
        }

        public static void SafeRegisterCommand(DialogueRunner runner, string commandName, Action handler)
            => RegisterDelegate(runner, commandName, handler);

        public static void SafeRegisterCommand(DialogueRunner runner, string commandName, Func<YarnTask> handler)
            => RegisterDelegate(runner, commandName, handler);

        public static void SafeRegisterCommand(DialogueRunner runner, string commandName, Func<Coroutine> handler)
            => RegisterDelegate(runner, commandName, handler);

        public static void SafeRegisterCommand<T>(DialogueRunner runner, string commandName, Action<T> handler)
            => RegisterDelegate(runner, commandName, handler);

        public static void SafeRegisterCommand<T>(DialogueRunner runner, string commandName, Func<T, Coroutine> handler)
            => RegisterDelegate(runner, commandName, handler);

        public static void SafeRegisterCommand<T1, T2>(DialogueRunner runner, string commandName, Action<T1, T2> handler)
            => RegisterDelegate(runner, commandName, handler);

        public static void SafeRegisterCommand<T1, T2>(DialogueRunner runner, string commandName, Func<T1, T2, Coroutine> handler)
            => RegisterDelegate(runner, commandName, handler);
        public static void PopulateStoryVariables(VariableStorageBehaviour storage)
        {
            if (storage == null) return;

            string playerName = GameSessionContext.PendingPlayerName;
            string studioName = GameSessionContext.PendingStudioName;
            PlayerGender gender = GameSessionContext.PendingPlayerGender;

            var saveMgr = SaveManager.Instance;
            if (saveMgr != null && saveMgr.Profile != null && !string.IsNullOrEmpty(saveMgr.Profile.playerName))
            {
                playerName = saveMgr.Profile.playerName;
                studioName = string.IsNullOrEmpty(saveMgr.Profile.studioName)
                    ? "C&C Studio"
                    : saveMgr.Profile.studioName;
                gender = saveMgr.Profile.playerGender;
            }

            if (string.IsNullOrWhiteSpace(playerName)) playerName = "Dev";
            if (string.IsNullOrWhiteSpace(studioName)) studioName = "C&C Studio";

            storage.SetValue("$playerName", playerName);
            storage.SetValue("$studioName", studioName);

            string localeCode = PlayerPrefs.GetString("SelectedLocale", "th");
            EnsureLocalizationLocaleSynced(localeCode);
            bool isThai = string.IsNullOrEmpty(localeCode) || localeCode.StartsWith("th", StringComparison.OrdinalIgnoreCase);
            bool isFemale = gender == PlayerGender.Female;
            storage.SetValue("$lang", localeCode);
            storage.SetValue("$me", isThai ? (isFemale ? "ฉัน" : "ผม") : "I");
            storage.SetValue("$me_grandma", isThai ? (isFemale ? "หนู" : "ผม") : "I");
            storage.SetValue("$polite", isThai ? (isFemale ? "ค่ะ" : "ครับ") : string.Empty);
            storage.SetValue("$polite_q", isThai ? (isFemale ? "คะ" : "ครับ") : string.Empty);
            storage.SetValue("$kid_call", isThai ? (isFemale ? "แม่หนู" : "พ่อหนุ่ม") : (isFemale ? "young lady" : "young man"));
            storage.SetValue("$you", isThai ? (isFemale ? "เธอ" : "นาย") : "you");
            storage.SetValue("$him_her", isThai ? (isFemale ? "เธอ" : "เขา") : (isFemale ? "her" : "him"));

            var projMgr = ProjectManager.Instance;
            string projectName = (projMgr != null && !string.IsNullOrEmpty(projMgr.ProjectName)) ? projMgr.ProjectName : "Indie Dream";
            storage.SetValue("$projectName", projectName);
            storage.SetValue("$progress", projMgr != null ? projMgr.CurrentProgress : 0f);

            var statMgr = StatManager.Instance;
            if (statMgr != null)
            {
                storage.SetValue("$affection", statMgr.Affection);
                storage.SetValue("$trust", statMgr.Trust);
                storage.SetValue("$money", (float)statMgr.Money);
            }

            var timeMgr = TimeManager.Instance;
            if (timeMgr != null)
            {
                storage.SetValue("$day", (float)timeMgr.CurrentDay);
            }
        }

        public static void RegisterCommonCommands(DialogueRunner runner)
        {
            if (runner == null) return;

            SafeRegisterCommand<string, float>(runner, "add_stat", (statName, amount) =>
            {
                var statMgr = StatManager.Instance;
                if (statMgr == null) return;

                if (Enum.TryParse(statName, true, out StatType statType))
                {
                    nodeAppliedStats = true;
                    statMgr.ModifyStat(statType, amount);
                    if (runner.VariableStorage != null)
                    {
                        if (statType == StatType.Affection) runner.VariableStorage.SetValue("$affection", statMgr.Affection);
                        else if (statType == StatType.Trust) runner.VariableStorage.SetValue("$trust", statMgr.Trust);
                        else if (statType == StatType.Money) runner.VariableStorage.SetValue("$money", (float)statMgr.Money);
                    }
                }
                else
                {
                    Debug.LogWarning($"[CCYarnBridge] Unknown StatType '{statName}' in <<add_stat>> command.");
                }
            });

            SafeRegisterCommand<string, int>(runner, "set_flag", (flagName, value) =>
            {
                var saveMgr = SaveManager.Instance;
                if (saveMgr != null && saveMgr.Progression != null)
                {
                    nodeAppliedFlags.Add(flagName);
                    saveMgr.Progression.SetFlag(flagName, value);
                    EventBus.TriggerFeatureUnlocksChanged();
                }
            });
        }

        public static void EnsureLocalizationLocaleSynced(string preferredCode = null)
        {
            try
            {
                var initOp = UnityEngine.Localization.Settings.LocalizationSettings.InitializationOperation;
                if (!initOp.IsDone)
                {
                    initOp.WaitForCompletion();
                }

                string code = string.IsNullOrEmpty(preferredCode)
                    ? PlayerPrefs.GetString("SelectedLocale", "th")
                    : preferredCode;

                var available = UnityEngine.Localization.Settings.LocalizationSettings.AvailableLocales;
                if (available != null)
                {
                    var targetLocale = available.GetLocale(code);
                    if (targetLocale == null) targetLocale = available.GetLocale("th");
                    if (targetLocale != null && UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale != targetLocale)
                    {
                        UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale = targetLocale;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CCYarnBridge] Could not sync LocalizationSettings locale: {ex.Message}");
            }
        }
    }
}
