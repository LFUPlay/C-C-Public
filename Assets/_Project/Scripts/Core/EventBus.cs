using System;
using UnityEngine;

namespace CC.Core
{
    /// <summary>
    /// Global decoupled event bus for C&C : Code & Canvas
    /// </summary>
    public static class EventBus
    {
        // Time & Day Cycle Events
        public static event Action<DayPhase, int> OnPhaseChanged;
        public static event Action<int, int> OnDayChanged; // currentDay, daysRemaining
        public static event Action<int, DayPhase> OnHourChanged; // currentHour (8..24), currentPhase
        public static event Action OnDeadlineReached;

        // Action Events
        public static event Action<HourlyActionType, string> OnHourlyActionExecuted;

        // Stat Events
        public static event Action<StatType, float, float> OnStatChanged; // type, oldValue, newValue
        public static event Action<StatType> OnStatBurnout; // e.g., Fatigue crossed BurnoutThreshold

        // Project Events
        public static event Action<float, float> OnProjectProgressChanged; // current, target (100)
        public static event Action OnProjectCompleted;

        // Caretaking & Clumsy Incident Events
        public static event Action<string, ClumsySeverity> OnClumsyIncidentTriggered; // description, severity
        public static event Action<string> OnCaretakingActionResolved;

        // Room & Navigation Events
        public static event Action<string> OnRoomChanged; // roomId

        // Profile, UI & Notification Events (decouples Systems from UI)
        public static event Action OnProfileUpdated;
        public static event Action OnFeatureUnlocksChanged;
        public static event Action<string, float, Color?> OnToastRequested;

        #region Event Trigger Dispatchers
        public static void TriggerPhaseChanged(DayPhase newPhase, int currentDay)
            => OnPhaseChanged?.Invoke(newPhase, currentDay);

        public static void TriggerDayChanged(int newDay, int daysRemaining)
            => OnDayChanged?.Invoke(newDay, daysRemaining);

        public static void TriggerHourChanged(int currentHour, DayPhase currentPhase)
            => OnHourChanged?.Invoke(currentHour, currentPhase);

        public static void TriggerHourlyActionExecuted(HourlyActionType actionType, string feedback)
            => OnHourlyActionExecuted?.Invoke(actionType, feedback);

        public static void TriggerDeadlineReached()
            => OnDeadlineReached?.Invoke();

        public static void TriggerStatChanged(StatType type, float oldValue, float newValue)
            => OnStatChanged?.Invoke(type, oldValue, newValue);

        public static void TriggerStatBurnout(StatType type)
            => OnStatBurnout?.Invoke(type);

        public static void TriggerProjectProgressChanged(float current, float target)
            => OnProjectProgressChanged?.Invoke(current, target);

        public static void TriggerProjectCompleted()
            => OnProjectCompleted?.Invoke();

        public static void TriggerClumsyIncident(string description, ClumsySeverity severity)
            => OnClumsyIncidentTriggered?.Invoke(description, severity);

        public static void TriggerCaretakingActionResolved(string actionName)
            => OnCaretakingActionResolved?.Invoke(actionName);

        public static void TriggerRoomChanged(string roomId)
            => OnRoomChanged?.Invoke(roomId);

        public static void TriggerProfileUpdated()
            => OnProfileUpdated?.Invoke();

        public static void TriggerFeatureUnlocksChanged()
            => OnFeatureUnlocksChanged?.Invoke();

        public static void TriggerToast(string message, float duration = 2.5f, Color? bgColor = null)
            => OnToastRequested?.Invoke(message, duration, bgColor);
        #endregion

        public static void ClearAllListeners()
        {
            OnPhaseChanged = null;
            OnDayChanged = null;
            OnHourChanged = null;
            OnDeadlineReached = null;
            OnHourlyActionExecuted = null;
            OnStatChanged = null;
            OnStatBurnout = null;
            OnProjectProgressChanged = null;
            OnProjectCompleted = null;
            OnClumsyIncidentTriggered = null;
            OnCaretakingActionResolved = null;
            OnRoomChanged = null;
            OnProfileUpdated = null;
            OnFeatureUnlocksChanged = null;
            OnToastRequested = null;
        }
    }
}
