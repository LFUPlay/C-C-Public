using System.Collections.Generic;
using UnityEngine;
using CC.Core;
using CC.Systems.Time;
using CC.Systems.Stats;
using CC.Systems.Project;
using CC.Systems.SaveLoad;
using CC.Systems.Actions;
using CC.Systems.Character;

namespace CC.Systems.Events
{
    public class EventManager : MonoBehaviour
    {
        public static EventManager Instance { get; private set; }

        [Header("Event Database")]
        [SerializeField] private List<EventDefinitionSO> allEvents = new List<EventDefinitionSO>();

        [Header("Runtime State")]
        [SerializeField] private EventDefinitionSO activeEvent;

        // Tracks last triggered day for repeatable events (eventId -> day)
        private readonly Dictionary<string, int> eventLastTriggeredDay = new Dictionary<string, int>();

        public EventDefinitionSO ActiveEvent => activeEvent;
        public bool IsEventRunning => activeEvent != null;
        public IReadOnlyList<EventDefinitionSO> AllEvents => allEvents;
        public IReadOnlyDictionary<string, int> EventLastTriggeredDay => eventLastTriggeredDay;

        public void ResetForNewGame()
        {
            activeEvent = null;
            eventLastTriggeredDay.Clear();
        }

        public void RestoreLastTriggeredDays(IEnumerable<StoryFlagEntry> entries)
        {
            activeEvent = null;
            eventLastTriggeredDay.Clear();
            if (entries != null)
            {
                foreach (var entry in entries)
                {
                    if (!string.IsNullOrEmpty(entry.key))
                    {
                        eventLastTriggeredDay[entry.key] = entry.value;
                    }
                }
            }
        }

        public List<StoryFlagEntry> GetLastTriggeredDaysList()
        {
            var list = new List<StoryFlagEntry>();
            foreach (var kvp in eventLastTriggeredDay)
            {
                list.Add(new StoryFlagEntry(kvp.Key, kvp.Value));
            }
            return list;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            ReloadAllEvents();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Loads all EventDefinitionSO assets consistently from Resources/Events (identical in Editor and Build).
        /// </summary>
        public void ReloadAllEvents()
        {
            allEvents = ResourceDatabase.LoadAll<EventDefinitionSO>("Events");
            Debug.Log($"[EventManager] Loaded {allEvents.Count} game events from Resources/Events.");
        }

        /// <summary>
        /// Instantly forces an event to play (for Editor Test Play button and debugging).
        /// </summary>
        public void ForceTriggerEvent(EventDefinitionSO evt)
        {
            if (evt == null) return;
            if (activeEvent != null) CompleteActiveEvent();
            ExecuteEvent(evt);
        }

        private void OnEnable()
        {
            if (Instance != this) return;
            // Only listen to PhaseChanged passively; hourly/action/outing/meal checkpoints call CheckAndTriggerEligibleEvent explicitly once.
            // This prevents 6-7x duplicate probability rolls per action and mid-action dialogue collisions.
            EventBus.OnPhaseChanged += HandlePhaseChanged;
        }

        private void OnDisable()
        {
            EventBus.OnPhaseChanged -= HandlePhaseChanged;
        }

        private void HandlePhaseChanged(DayPhase newPhase, int currentDay)
        {
            CheckAndTriggerEligibleEvent();
        }

        /// <summary>
        /// Scans all registered events and triggers the highest priority one whose conditions are satisfied.
        /// Safely skipped while loading saves, mid-action, or while dialogue is already open.
        /// </summary>
        public bool CheckAndTriggerEligibleEvent()
        {
            if (activeEvent != null) return false;
            if (SaveManager.Instance != null && SaveManager.Instance.IsLoading) return false;
            if (HourlyActionManager.Instance != null && HourlyActionManager.Instance.HasPendingHourAdvance) return false;
            if (CC.UI.CCYarnDialogueUI.Instance != null && CC.UI.CCYarnDialogueUI.Instance.IsOpen) return false;

            var timeMgr = TimeManager.Instance;
            DayPhase phase = timeMgr != null ? timeMgr.CurrentPhase : DayPhase.Morning;
            return TryTriggerHighestPriorityEvent(phase);
        }

        public bool TryTriggerHighestPriorityEvent(DayPhase phase)
        {
            var eligibleEvents = new List<EventDefinitionSO>();

            foreach (var evt in allEvents)
            {
                if (evt == null) continue;
                if (EvaluateConditions(evt, phase))
                {
                    eligibleEvents.Add(evt);
                }
            }

            if (eligibleEvents.Count == 0) return false;

            eligibleEvents.Sort((a, b) => b.priority.CompareTo(a.priority));

            foreach (var candidate in eligibleEvents)
            {
                if (candidate.triggerChance >= 1.0f || UnityEngine.Random.value <= candidate.triggerChance)
                {
                    ExecuteEvent(candidate);
                    return true;
                }
            }
            return false;
        }

        public bool EvaluateConditions(EventDefinitionSO evt, DayPhase phase)
        {
            var timeMgr = TimeManager.Instance;
            var statMgr = StatManager.Instance;
            var projMgr = ProjectManager.Instance;
            var saveMgr = SaveManager.Instance;

            int currentDay = timeMgr != null ? timeMgr.CurrentDay : 1;
            int currentHour = timeMgr != null ? timeMgr.CurrentHour : 8;

            // 1. One-time vs Repeatable check
            var seenList = saveMgr != null ? saveMgr.Progression.seenEventIds : null;
            bool hasBeenSeen = seenList != null && seenList.Contains(evt.eventId);

            if (!evt.isRepeatable && hasBeenSeen)
            {
                return false;
            }

            if (evt.isRepeatable && hasBeenSeen)
            {
                if (eventLastTriggeredDay.TryGetValue(evt.eventId, out int lastDay))
                {
                    int minCooldown = Mathf.Max(1, evt.repeatCooldownDays);
                    if (currentDay - lastDay < minCooldown)
                        return false;
                }
            }

            // 2. Time, Hour & Phase Checks
            if (!evt.anyPhase && evt.triggerPhase != phase) return false;
            if (currentDay < evt.minDay || currentDay > evt.maxDay) return false;
            if (evt.minHour > 0 && currentHour < evt.minHour) return false;
            if (evt.maxHour < 24 && currentHour > evt.maxHour) return false;

            // Meal break hours (12:00 Lunch, 18:00 Dinner) are reserved for meal breaks
            if (currentHour == 12 || currentHour == 18) return false;

            // Check Morning Work Hours
            if (evt.minMorningWorkHours > 0)
            {
                int morningWork = HourlyActionManager.Instance != null
                    ? HourlyActionManager.Instance.MorningWorkHours
                    : (saveMgr != null ? saveMgr.Progression.GetFlag("morning_work_hours", 0) : 0);
                if (morningWork < evt.minMorningWorkHours) return false;
            }

            // 3. Project Progress Check
            float progress = projMgr != null ? projMgr.CurrentProgress : 0f;
            if (progress < evt.minProjectProgress || progress > evt.maxProjectProgress) return false;

            // 4. Stats Checks
            if (statMgr != null)
            {
                if (statMgr.Affection < evt.minAffection) return false;
                if (statMgr.Trust < evt.minTrust) return false;
                if (statMgr.HouseworkSkill < evt.minHouseworkSkill) return false;
                if (statMgr.HeroineFatigue < evt.minHeroineFatigue || statMgr.HeroineFatigue > evt.maxHeroineFatigue) return false;
                if (statMgr.PlayerFatigue < evt.minPlayerFatigue || statMgr.PlayerFatigue > evt.maxPlayerFatigue) return false;
                if (statMgr.Money < evt.minMoney || statMgr.Money > evt.maxMoney) return false;
            }

            // 5. Prerequisites check (string IDs & SO references)
            if (evt.prerequisiteEventIds != null && evt.prerequisiteEventIds.Length > 0)
            {
                foreach (var prereq in evt.prerequisiteEventIds)
                {
                    if (!string.IsNullOrEmpty(prereq) && (seenList == null || !seenList.Contains(prereq)))
                        return false;
                }
            }
            if (evt.prerequisiteEvents != null && evt.prerequisiteEvents.Count > 0)
            {
                foreach (var prereq in evt.prerequisiteEvents)
                {
                    if (prereq != null && (seenList == null || !seenList.Contains(prereq.eventId)))
                        return false;
                }
            }

            // 6. Deadline remaining check
            if (timeMgr != null)
            {
                int daysRemaining = timeMgr.DaysRemaining;
                if (daysRemaining < evt.minDaysRemaining || daysRemaining > evt.maxDaysRemaining)
                    return false;
            }

            // 7. Player Profile & Gender check
            if (evt.checkPlayerGender && saveMgr != null)
            {
                if (saveMgr.Profile.playerGender != evt.requiredPlayerGender)
                    return false;
            }

            // 8. Required Outfit check (reads live HeroineController first, falls back to SaveData)
            if (evt.requiredOutfit != null)
            {
                string activeOutfitId = HeroineController.Instance != null && HeroineController.Instance.CurrentOutfit != null
                    ? HeroineController.Instance.CurrentOutfit.outfitId
                    : (saveMgr != null ? saveMgr.Progression.currentOutfitId : string.Empty);
                if (!string.Equals(activeOutfitId, evt.requiredOutfit.outfitId, System.StringComparison.OrdinalIgnoreCase))
                    return false;
            }

            // 9. Required Room check
            if (evt.requiredRoom != null && saveMgr != null)
            {
                if (!string.Equals(saveMgr.Progression.currentRoomId, evt.requiredRoom.roomId, System.StringComparison.OrdinalIgnoreCase))
                    return false;
            }

            // 10. Required Owned Items check (reads live ShopManager first, falls back to SaveData)
            if (evt.requiredOwnedItems != null && evt.requiredOwnedItems.Count > 0)
            {
                var shopMgr = ShopManager.Instance;
                foreach (var item in evt.requiredOwnedItems)
                {
                    if (item == null) continue;
                    bool owned = shopMgr != null
                        ? shopMgr.IsUpgradeOwned(item.itemId)
                        : (saveMgr != null && saveMgr.Progression.ownedUpgradeIds.Contains(item.itemId));
                    if (!owned) return false;
                }
            }

            // 11. Story Flags check
            if (evt.flagConditions != null && evt.flagConditions.Length > 0 && saveMgr != null)
            {
                foreach (var cond in evt.flagConditions)
                {
                    if (string.IsNullOrEmpty(cond.flagKey)) continue;

                    int actualVal = saveMgr.Progression.GetFlag(cond.flagKey, 0);
                    bool matched = cond.comparison switch
                    {
                        FlagCompareType.Equal => actualVal == cond.expectedValue,
                        FlagCompareType.GreaterThanOrEqual => actualVal >= cond.expectedValue,
                        FlagCompareType.LessThanOrEqual => actualVal <= cond.expectedValue,
                        _ => false
                    };

                    if (!matched) return false;
                }
            }

            return true;
        }

        public void ExecuteEvent(EventDefinitionSO evt)
        {
            if (evt == null) return;
            activeEvent = evt;

            var timeMgr = TimeManager.Instance;
            var saveMgr = SaveManager.Instance;

            int currentDay = timeMgr != null ? timeMgr.CurrentDay : 1;
            eventLastTriggeredDay[evt.eventId] = currentDay;

            // Mark seen immediately so the same event cannot re-trigger while playing
            if (saveMgr != null && !saveMgr.Progression.seenEventIds.Contains(evt.eventId))
            {
                saveMgr.Progression.seenEventIds.Add(evt.eventId);
            }

            // Trigger narrative sequence via Yarn Spinner; rewards & flags apply cleanly on completion
            var dialogueUI = CC.UI.CCYarnDialogueUI.Instance;
            if (dialogueUI != null && !string.IsNullOrEmpty(evt.yarnNodeName))
            {
                if (!dialogueUI.HasNode(evt.yarnNodeName))
                {
                    Debug.LogWarning($"[EventManager] Yarn node '{evt.yarnNodeName}' not found for event '{evt.eventId}'. Completing event immediately.");
                    CompleteActiveEvent();
                    return;
                }

                // Day 5 Shoulder Massage is split into 2 dialogue phases with the mandatory minigame in between,
                // so pressing Skip during phase 1 still launches the massage minigame instead of bypassing it.
                if (string.Equals(evt.yarnNodeName, "Event_Day5_ShoulderMassage", System.StringComparison.Ordinal))
                {
                    dialogueUI.PlayNode(evt.yarnNodeName, RunDay5MassageMinigameThenAfter, evt.eventIllustration);
                }
                else
                {
                    dialogueUI.PlayNode(evt.yarnNodeName, CompleteActiveEvent, evt.eventIllustration);
                }
            }
            else
            {
                CompleteActiveEvent();
            }

            Debug.Log($"[EventManager] Triggered Event: {evt.title} (ID: {evt.eventId}, Priority: {evt.priority})");
        }

        private void RunDay5MassageMinigameThenAfter()
        {
            void PlayAfterPhase()
            {
                var yarnUI = CC.UI.CCYarnDialogueUI.Instance;
                if (yarnUI != null && yarnUI.HasNode("Event_Day5_ShoulderMassage_After"))
                {
                    yarnUI.PlayNode("Event_Day5_ShoulderMassage_After", FinalizeDay5MassageRewardsAndComplete);
                }
                else
                {
                    FinalizeDay5MassageRewardsAndComplete();
                }
            }

            if (CC.UI.MassageMinigameUI.Instance != null)
            {
                CC.UI.MassageMinigameUI.Instance.StartMinigame(_ => PlayAfterPhase());
            }
            else
            {
                PlayAfterPhase();
            }
        }

        private void FinalizeDay5MassageRewardsAndComplete()
        {
            var statMgr = StatManager.Instance;
            if (statMgr != null)
            {
                statMgr.ModifyStat(StatType.HeroineFatigue, -20f);
                statMgr.ModifyStat(StatType.Affection, 12f);
                statMgr.ModifyStat(StatType.Trust, 6f);
            }

            var saveMgr = SaveManager.Instance;
            if (saveMgr != null && saveMgr.Progression != null)
            {
                saveMgr.Progression.SetFlag("demo_day5_service", 1);
            }

            CompleteActiveEvent();
        }

        public void CompleteActiveEvent()
        {
            var completed = activeEvent;
            activeEvent = null;

            if (completed != null)
            {
                ApplyEventCompletionOutcomes(completed);
                Debug.Log($"[EventManager] Completed Event: {completed.title} (ID: {completed.eventId})");
            }

            SaveManager.Instance?.SaveGame(SaveManager.AutoSaveSlot, "Auto-Save");
            EventBus.TriggerFeatureUnlocksChanged();
        }

        private void ApplyEventCompletionOutcomes(EventDefinitionSO evt)
        {
            var saveMgr = SaveManager.Instance;
            var statMgr = StatManager.Instance;

            // Set completion story flags
            if (saveMgr != null && evt.flagsToSetOnComplete != null)
            {
                foreach (var f in evt.flagsToSetOnComplete)
                {
                    if (!string.IsNullOrEmpty(f.flagKey))
                        saveMgr.Progression.SetFlag(f.flagKey, f.valueToSet);
                }
            }

            // Apply extensible rewards; fall back to legacy rewardStat/rewardAmount ONLY if eventRewards is empty (avoids double grants)
            if (evt.eventRewards != null && evt.eventRewards.Count > 0)
            {
                foreach (var r in evt.eventRewards)
                {
                    switch (r.rewardType)
                    {
                        case EventRewardType.Stat:
                            if (statMgr != null && !Mathf.Approximately(r.statAmount, 0f))
                                statMgr.ModifyStat(r.targetStat, r.statAmount);
                            break;

                        case EventRewardType.ProjectProgress:
                            if (!Mathf.Approximately(r.statAmount, 0f))
                                ProjectManager.Instance?.AddProgress(r.statAmount);
                            break;

                        case EventRewardType.GrantItem:
                            if (r.targetItem != null)
                                ShopManager.Instance?.GrantItem(r.targetItem);
                            break;

                        case EventRewardType.StoryFlag:
                            if (!string.IsNullOrEmpty(r.flagKey) && saveMgr != null)
                                saveMgr.Progression.SetFlag(r.flagKey, r.flagValue);
                            break;
                    }
                }
            }
            else if (!Mathf.Approximately(evt.rewardAmount, 0f) && statMgr != null)
            {
                statMgr.ModifyStat(evt.rewardStat, evt.rewardAmount);
            }
        }
    }
}
