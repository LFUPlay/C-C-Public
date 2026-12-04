using UnityEngine;
using CC.Core;

namespace CC.Systems.Time
{
    public class TimeManager : MonoBehaviour
    {
        public static TimeManager Instance { get; private set; }

        [Header("Time Settings")]
        [SerializeField] private int startingDay = 1;
        [SerializeField] private int totalDeadlineDays = 30;
        [SerializeField] private int startingHour = 8; // 08:00 AM

        [Header("Runtime State")]
        [SerializeField] private int currentDay;
        [SerializeField] private int currentHour = 8;
        [SerializeField] private DayPhase currentPhase = DayPhase.Morning;
        private int initialDeadlineDays = 30;

        public int CurrentDay => currentDay;
        public int CurrentHour => currentHour;
        public int TotalDeadlineDays => totalDeadlineDays;
        public int DaysRemaining => Mathf.Max(0, totalDeadlineDays - currentDay + 1);
        public DayPhase CurrentPhase => currentPhase;
        public bool IsDeadlinePassed => currentDay > totalDeadlineDays;

        public string FormattedTime => currentHour >= 24 ? "00:00" : $"{currentHour:D2}:00";

        public string FormattedTimeWithAmPm
        {
            get
            {
                int normalizedHour = currentHour % 24;
                if (normalizedHour == 0) return "12:00 AM";
                if (normalizedHour < 12) return $"{normalizedHour:D2}:00 AM";
                if (normalizedHour == 12) return "12:00 PM";
                return $"{(normalizedHour - 12):D2}:00 PM";
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            initialDeadlineDays = totalDeadlineDays;
            InitializeTime();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void InitializeTime()
        {
            totalDeadlineDays = initialDeadlineDays;
            currentDay = startingDay;
            currentHour = startingHour;
            currentPhase = DeterminePhaseFromHour(currentHour);
        }

        /// <summary>
        /// Explicitly broadcasts current day, hour, and phase once GameManager finishes boot initialization.
        /// Keeps boot order deterministic so Auto-Save and Day 1 events never race ahead of profile/load setup.
        /// </summary>
        public void BroadcastCurrentTime()
        {
            EventBus.TriggerDayChanged(currentDay, DaysRemaining);
            EventBus.TriggerHourChanged(currentHour, currentPhase);
            EventBus.TriggerPhaseChanged(currentPhase, currentDay);
        }

        /// <summary>
        /// Determines DayPhase based on the clock hour (Raising Sim time framework):
        /// 08:00 - 11:59 => Morning
        /// 12:00 - 17:59 => Work (Afternoon)
        /// 18:00 - 20:59 => Evening
        /// 21:00 - 24:00+ => Night
        /// </summary>
        public static DayPhase DeterminePhaseFromHour(int hour)
        {
            if (hour < 12) return DayPhase.Morning;
            if (hour < 18) return DayPhase.Work;
            if (hour < 21) return DayPhase.Evening;
            return DayPhase.Night;
        }

        /// <summary>
        /// Advances time by specified hours (default 1 hour per action).
        /// Automatically synchronizes DayPhase and notifies the system.
        /// </summary>
        public void AdvanceHour(int hours = 1)
        {
            currentHour = Mathf.Min(24, currentHour + Mathf.Max(1, hours));
            DayPhase newPhase = DeterminePhaseFromHour(currentHour);

            if (newPhase != currentPhase)
            {
                currentPhase = newPhase;
                EventBus.TriggerPhaseChanged(currentPhase, currentDay);
            }

            EventBus.TriggerHourChanged(currentHour, currentPhase);

            // If midnight reached (24:00), automatically trigger midnight sleep flow
            if (currentHour >= 24)
            {
                if (CC.Systems.Actions.HourlyActionManager.Instance != null)
                {
                    CC.Systems.Actions.HourlyActionManager.Instance.HandleMidnightReached();
                }
                else
                {
                    AdvanceToNextDay();
                }
            }
        }

        /// <summary>
        /// Fast forwards time directly to a target hour on the current day (e.g. 19:00 for All-Day Date).
        /// Synchronizes DayPhase smoothly without multi-hour event thrashing.
        /// </summary>
        public void FastForwardToHour(int targetHour)
        {
            int clampedTarget = Mathf.Clamp(targetHour, currentHour, 24);
            if (clampedTarget <= currentHour) return;

            currentHour = clampedTarget;
            DayPhase newPhase = DeterminePhaseFromHour(currentHour);

            if (newPhase != currentPhase)
            {
                currentPhase = newPhase;
                EventBus.TriggerPhaseChanged(currentPhase, currentDay);
            }

            EventBus.TriggerHourChanged(currentHour, currentPhase);

            if (currentHour >= 24)
            {
                if (CC.Systems.Actions.HourlyActionManager.Instance != null)
                {
                    CC.Systems.Actions.HourlyActionManager.Instance.HandleMidnightReached();
                }
                else
                {
                    AdvanceToNextDay();
                }
            }
        }

        /// <summary>
        /// Moves to the next phase in the day cycle (manual skip):
        /// Morning -> Work -> Evening -> Night -> Next Day Morning
        /// </summary>
        public void AdvancePhase()
        {
            if (CC.UI.CCYarnDialogueUI.Instance != null && CC.UI.CCYarnDialogueUI.Instance.IsOpen) return;
            if (CC.Systems.Events.EventManager.Instance != null && CC.Systems.Events.EventManager.Instance.IsEventRunning) return;
            if (CC.UI.DailySummaryUI.Instance != null && CC.UI.DailySummaryUI.Instance.IsShowing) return;

            switch (currentPhase)
            {
                case DayPhase.Morning:
                    currentHour = 12;
                    break;
                case DayPhase.Work:
                    currentHour = 18;
                    break;
                case DayPhase.Evening:
                    currentHour = 21;
                    break;
                case DayPhase.Night:
                    if (CC.Systems.Actions.HourlyActionManager.Instance != null)
                    {
                        CC.Systems.Actions.HourlyActionManager.Instance.ExecuteSleepTransition();
                    }
                    else
                    {
                        AdvanceToNextDay();
                    }
                    return;
            }

            currentPhase = DeterminePhaseFromHour(currentHour);
            EventBus.TriggerPhaseChanged(currentPhase, currentDay);
            EventBus.TriggerHourChanged(currentHour, currentPhase);

            CC.Systems.Actions.HourlyActionManager.Instance?.HandleExternalHourAdvance();
        }

        public void AdvanceToNextDay()
        {
            currentDay++;
            currentHour = startingHour;
            currentPhase = DayPhase.Morning;

            if (currentDay > totalDeadlineDays)
            {
                EventBus.TriggerDeadlineReached();
            }

            EventBus.TriggerDayChanged(currentDay, DaysRemaining);
            EventBus.TriggerHourChanged(currentHour, currentPhase);
            EventBus.TriggerPhaseChanged(currentPhase, currentDay);
        }

        /// <summary>
        /// Returns the target cut-off hour for the current daily session:
        /// Morning -> 12:00 (Lunch Break)
        /// Work/Afternoon -> 18:00 (Dinner Break)
        /// Evening/Night -> 22:00 (or 24:00 if already past 22:00)
        /// </summary>
        public int GetSessionCutoffHour()
        {
            if (currentHour < 12) return 12;
            if (currentHour < 18) return 18;
            if (currentHour < 22) return 22;
            return 24;
        }

        /// <summary>
        /// Returns remaining available hours in the current session until cut-off.
        /// </summary>
        public int GetRemainingSessionHours()
        {
            if (currentHour >= 24) return 0;
            int cutoff = GetSessionCutoffHour();
            return Mathf.Max(1, cutoff - currentHour);
        }

        /// <summary>
        /// Human-readable label for the current schedule block.
        /// </summary>
        public string GetSessionName()
        {
            if (currentHour < 12) return "รอบเช้า (08:00 - 12:00)";
            if (currentHour == 12) return "พักเที่ยง (12:00 - 13:00)";
            if (currentHour < 18) return "รอบบ่าย (13:00 - 18:00)";
            if (currentHour == 18) return "พักเย็น (18:00 - 19:00)";
            return "รอบค่ำ/ดึก (19:00 - 24:00)";
        }

        /// <summary>
        /// Restores day, hour, phase, and deadline in a single atomic step when loading a save file.
        /// </summary>
        public void LoadTime(int day, int hour, DayPhase phase, int deadlineDays = -1)
        {
            currentDay = Mathf.Max(1, day);
            currentHour = Mathf.Clamp(hour, startingHour, 23);
            currentPhase = DeterminePhaseFromHour(currentHour);
            if (deadlineDays > 0)
            {
                totalDeadlineDays = deadlineDays;
            }

            BroadcastCurrentTime();
        }

        /// <summary>
        /// Directly set hour and phase for debug / testing purposes
        /// </summary>
        public void DebugSetTime(int hour, DayPhase phase)
        {
            currentHour = Mathf.Clamp(hour, 0, 24);
            currentPhase = phase;
            EventBus.TriggerPhaseChanged(currentPhase, currentDay);
            EventBus.TriggerHourChanged(currentHour, currentPhase);
        }

        public void DebugSetPhase(DayPhase phase)
        {
            currentPhase = phase;
            EventBus.TriggerPhaseChanged(currentPhase, currentDay);
        }
    }
}
