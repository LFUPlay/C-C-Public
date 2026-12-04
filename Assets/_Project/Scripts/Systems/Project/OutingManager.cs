using System;
using System.Collections.Generic;
using UnityEngine;
using CC.Core;
using CC.Systems.Stats;
using CC.Systems.Time;
using CC.Systems.Character;
using CC.Systems.Actions;
using CC.Systems.SaveLoad;
using CC.Systems.Events;

namespace CC.Systems.Project
{
    public class OutingResult
    {
        public OutingDestinationSO Destination { get; set; }
        public bool IsAllDayDate { get; set; }
        public bool WithNavy { get; set; }
        public int CostPaid { get; set; }
        public float DevFatigueChange { get; set; }
        public float HeroineFatigueChange { get; set; }
        public int AffectionGained { get; set; }
        public int TrustGained { get; set; }
        public float ProjectProgressGained { get; set; }
        public string NavyReactionSpeech { get; set; }
        public string HighlightTitle { get; set; }
        public string HighlightDescription { get; set; }
    }

    /// <summary>
    /// Core Outing & Dating Manager: Manages errand shopping runs (Solo/Duo) and all-day date excursions.
    /// Controls validation rules, Day 4 soft-lock protection, clock advancement, stat deltas, and companion reactions.
    /// </summary>
    public class OutingManager : MonoBehaviour
    {
        public static OutingManager Instance { get; private set; }

        [Header("Destinations Catalog")]
        [SerializeField] private List<OutingDestinationSO> destinations = new List<OutingDestinationSO>();

        [Header("State Tracking")]
        [SerializeField] private int lastDateDay = -99;
        [SerializeField] private int minDaysBetweenDates = 1; // Wait 1 full rest day between dates

        public IReadOnlyList<OutingDestinationSO> Destinations => destinations;
        public int LastDateDay => lastDateDay;

        private Action pendingPostOutingFlow;

        public event Action<OutingResult> OnOutingCompleted;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            ReloadAllDestinations();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ResetForNewGame()
        {
            lastDateDay = -99;
            pendingPostOutingFlow = null;
        }

        public void CompletePendingPostOutingFlow()
        {
            var flow = pendingPostOutingFlow;
            pendingPostOutingFlow = null;
            flow?.Invoke();
        }

        public void RestoreLastDateDay(int day)
        {
            lastDateDay = day;
        }

        public void ReloadAllDestinations()
        {
            destinations = ResourceDatabase.LoadAll<OutingDestinationSO>("Outings");
            Debug.Log($"[OutingManager] Loaded {destinations.Count} outing destinations from Resources/Outings.");
        }

        public List<OutingDestinationSO> GetDestinationsByType(OutingType type)
        {
            if (destinations.Count == 0) ReloadAllDestinations();
            return destinations.FindAll(d => d != null && d.outingType == type);
        }

        public int GetCheapestAllDayDateCost()
        {
            var dates = GetDestinationsByType(OutingType.AllDayDate);
            int minCost = int.MaxValue;
            foreach (var d in dates)
            {
                if (d != null && d.baseCost < minCost)
                {
                    minCost = d.baseCost;
                }
            }
            return minCost == int.MaxValue ? 0 : minCost;
        }

        public bool CanAffordAnyAllDayDate()
        {
            var statMgr = StatManager.Instance;
            if (statMgr == null) return true;
            return statMgr.Money >= GetCheapestAllDayDateCost();
        }

        /// <summary>
        /// Single source of truth for Day 4 Morning tutorial outing lock.
        /// Automatically relaxes if player cannot afford any All-Day Date or Navy is sick, preventing a hard soft-lock.
        /// </summary>
        public bool IsDay4MandatoryOutingActive()
        {
            var timeMgr = TimeManager.Instance;
            if (timeMgr == null || timeMgr.CurrentDay != 4 || timeMgr.CurrentHour >= 10)
                return false;

            var prog = SaveManager.Instance?.Progression;
            if (prog != null && prog.GetFlag("last_date_day") == 4)
                return false;

            if (!CanGoOnAllDayDate(out _))
                return false;

            // Soft-lock guard: if player has less money than the cheapest date destination, do not lock Freelance/Work
            if (!CanAffordAnyAllDayDate())
                return false;

            return true;
        }

        #region Validation Rules
        public bool IsAllDayDateUnlocked()
        {
            var timeMgr = TimeManager.Instance;
            int day = timeMgr != null ? timeMgr.CurrentDay : 1;
            var prog = SaveManager.Instance?.Progression;
            return day >= 4 || (prog != null && prog.GetFlag("unlocked_outing") > 0);
        }

        public bool CanGoOnAllDayDate(out string reason)
        {
            var timeMgr = TimeManager.Instance;
            var heroine = HeroineController.Instance;

            if (timeMgr == null)
            {
                reason = "ระบบเวลาไม่พร้อมใช้งาน";
                return false;
            }

            if (!IsAllDayDateUnlocked())
            {
                reason = "ระบบออกไปเที่ยวจะปลดล็อกในวันที่ 4";
                return false;
            }

            if (timeMgr.CurrentHour >= 10)
            {
                reason = "สายเกินกว่าจะเตรียมตัวไปเที่ยวเต็มวันแล้ว (ต้องชวนก่อน 10:00 น.)";
                return false;
            }

            if (heroine != null && heroine.IsSick)
            {
                reason = "เนวี่กำลังป่วยไม่สบาย ไม่สามารถออกไปเที่ยวไกลๆ ได้";
                return false;
            }

            if (timeMgr.CurrentDay <= lastDateDay)
            {
                reason = "วันนี้ได้ไปเที่ยวกันมาแล้ว พักผ่อนทำงานต่อก่อนนะ";
                return false;
            }

            if (timeMgr.CurrentDay - lastDateDay <= minDaysBetweenDates)
            {
                reason = "เพิ่งไปเที่ยวมาไม่นาน ให้เวลาร่างกายได้พักผ่อนสัก 1-2 วันก่อนนะ";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public bool CanGoOnErrand(bool withNavy, out string reason)
        {
            var timeMgr = TimeManager.Instance;
            var heroine = HeroineController.Instance;

            if (timeMgr == null)
            {
                reason = "ระบบเวลาไม่พร้อมใช้งาน";
                return false;
            }

            if (timeMgr.CurrentHour < 8 || timeMgr.CurrentHour >= 22)
            {
                reason = "ดึกเกินไปแล้ว ร้านค้าปิดให้บริการ";
                return false;
            }

            if (withNavy && heroine != null && heroine.IsSick)
            {
                reason = "เนวี่กำลังป่วย พักผ่อนอยู่ในห้องจะดีกว่า";
                return false;
            }

            reason = string.Empty;
            return true;
        }
        #endregion

        #region Execution
        public bool ExecuteErrand(OutingDestinationSO destination, bool withNavy, Action<OutingResult> onComplete = null)
        {
            if (destination == null) return false;
            if (HourlyActionManager.Instance != null && HourlyActionManager.Instance.HasPendingHourAdvance) return false;
            if (CC.UI.CCYarnDialogueUI.Instance != null && CC.UI.CCYarnDialogueUI.Instance.IsOpen) return false;

            var statMgr = StatManager.Instance;
            var timeMgr = TimeManager.Instance;

            if (!CanGoOnErrand(withNavy, out string reason))
            {
                EventBus.TriggerToast(reason, 3f);
                return false;
            }

            int totalCost = destination.baseCost + (withNavy ? destination.companionExtraCost : 0);
            if (totalCost > 0 && statMgr != null && statMgr.Money < totalCost)
            {
                EventBus.TriggerToast($"เงินกองกลางไม่พอ (ต้องการ ${totalCost})", 3f);
                return false;
            }

            if (totalCost > 0 && statMgr != null)
            {
                statMgr.ModifyStat(StatType.Money, -totalCost);
            }

            float devFatigueChange;
            float heroineFatigueChange = 0f;
            int affectionGain = 0;
            int trustGain = 0;

            if (withNavy)
            {
                heroineFatigueChange = destination.heroineFatigueDelta != 0f ? destination.heroineFatigueDelta : -10f;
                devFatigueChange = destination.devFatigueDelta != 0f ? destination.devFatigueDelta : -3f;
                affectionGain = destination.affectionReward > 0 ? destination.affectionReward : 6;
                trustGain = destination.trustReward > 0 ? destination.trustReward : 5;

                if (statMgr != null)
                {
                    statMgr.ModifyStat(StatType.HeroineFatigue, heroineFatigueChange);
                    statMgr.ModifyStat(StatType.PlayerFatigue, devFatigueChange);
                    statMgr.ModifyStat(StatType.Affection, affectionGain);
                    statMgr.ModifyStat(StatType.Trust, trustGain);
                }
            }
            else
            {
                devFatigueChange = destination.devFatigueDelta != 0f ? destination.devFatigueDelta : -5f;
                if (statMgr != null)
                {
                    statMgr.ModifyStat(StatType.PlayerFatigue, devFatigueChange);
                }
            }

            string navySpeech = withNavy
                ? (string.IsNullOrEmpty(destination.atmosphereText) ? "ดีใจจังเลยค่ะที่ได้ออกมาข้างนอกด้วยกัน!" : destination.atmosphereText)
                : string.Empty;

            HourlyActionManager.Instance?.ResetConsecutiveWork();
            timeMgr?.AdvanceHour(1);

            var result = new OutingResult
            {
                Destination = destination,
                IsAllDayDate = false,
                WithNavy = withNavy,
                CostPaid = totalCost,
                DevFatigueChange = devFatigueChange,
                HeroineFatigueChange = heroineFatigueChange,
                AffectionGained = affectionGain,
                TrustGained = trustGain,
                NavyReactionSpeech = navySpeech,
                HighlightTitle = withNavy ? $"แวะไป {destination.destinationName} กับเนวี่" : $"ออกไปทำธุระที่ {destination.destinationName} คนเดียว",
                HighlightDescription = destination.atmosphereText
            };

            OnOutingCompleted?.Invoke(result);
            onComplete?.Invoke(result);

            Action postFlow = () =>
            {
                if (withNavy && !string.IsNullOrEmpty(destination.yarnNodeName))
                {
                    CC.UI.CCYarnDialogueUI.Instance?.PlayNode(destination.yarnNodeName, () =>
                    {
                        HourlyActionManager.Instance?.HandleExternalHourAdvance();
                    });
                }
                else
                {
                    // Ensures Meal Break (12:00 / 18:00), Day 1 Lunch Tutorial, Auto-Save, and Story Events still fire cleanly
                    HourlyActionManager.Instance?.HandleExternalHourAdvance();
                }
            };

            if (onComplete != null)
            {
                pendingPostOutingFlow = postFlow;
            }
            else
            {
                postFlow();
            }

            return true;
        }

        public bool ExecuteAllDayDate(OutingDestinationSO destination, Action<OutingResult> onComplete = null)
        {
            if (destination == null) return false;
            if (HourlyActionManager.Instance != null && HourlyActionManager.Instance.HasPendingHourAdvance) return false;
            if (CC.UI.CCYarnDialogueUI.Instance != null && CC.UI.CCYarnDialogueUI.Instance.IsOpen) return false;

            var statMgr = StatManager.Instance;
            var timeMgr = TimeManager.Instance;

            if (!CanGoOnAllDayDate(out string reason))
            {
                EventBus.TriggerToast(reason, 3.5f);
                return false;
            }

            int cost = destination.baseCost;
            if (cost > 0 && statMgr != null && statMgr.Money < cost)
            {
                EventBus.TriggerToast($"เงินกองกลางไม่พอสำหรับทริปนี้ (ต้องการ ${cost})", 3f);
                return false;
            }

            if (cost > 0 && statMgr != null)
            {
                statMgr.ModifyStat(StatType.Money, -cost);
            }

            float devFatigueBefore = statMgr != null ? statMgr.PlayerFatigue : 0f;
            float heroineFatigueBefore = statMgr != null ? statMgr.HeroineFatigue : 0f;
            float mult = destination.fatigueMultiplier > 0f ? destination.fatigueMultiplier : 0.5f;

            float devFatigueDelta = -(devFatigueBefore * mult);
            float heroineFatigueDelta = -(heroineFatigueBefore * mult);

            int affectionGain = destination.affectionReward > 0 ? destination.affectionReward : UnityEngine.Random.Range(25, 36);
            int trustGain = destination.trustReward > 0 ? destination.trustReward : UnityEngine.Random.Range(15, 26);

            if (statMgr != null)
            {
                statMgr.ModifyStat(StatType.PlayerFatigue, devFatigueDelta);
                statMgr.ModifyStat(StatType.HeroineFatigue, heroineFatigueDelta);
                statMgr.ModifyStat(StatType.Affection, affectionGain);
                statMgr.ModifyStat(StatType.Trust, trustGain);

                if (destination.artInsightBonus > 0f)
                {
                    ProjectManager.Instance?.AddProgress(destination.artInsightBonus);
                }
            }

            if (timeMgr != null)
            {
                lastDateDay = timeMgr.CurrentDay;
                SaveManager.Instance?.Progression.SetFlag("last_date_day", lastDateDay);
            }

            HourlyActionManager.Instance?.ResetConsecutiveWork();
            timeMgr?.FastForwardToHour(19);
            EventBus.TriggerFeatureUnlocksChanged();

            string navySpeech = string.IsNullOrEmpty(destination.atmosphereText)
                ? "ดีใจจังเลยค่ะที่ได้ออกมาข้างนอกด้วยกัน!"
                : destination.atmosphereText;

            var result = new OutingResult
            {
                Destination = destination,
                IsAllDayDate = true,
                WithNavy = true,
                CostPaid = cost,
                DevFatigueChange = devFatigueDelta,
                HeroineFatigueChange = heroineFatigueDelta,
                AffectionGained = affectionGain,
                TrustGained = trustGain,
                ProjectProgressGained = destination.artInsightBonus,
                NavyReactionSpeech = navySpeech,
                HighlightTitle = string.IsNullOrEmpty(destination.highlightTitle) ? $"ความทรงจำที่ {destination.destinationName}" : destination.highlightTitle,
                HighlightDescription = string.IsNullOrEmpty(destination.highlightDescription) ? destination.atmosphereText : destination.highlightDescription
            };

            OnOutingCompleted?.Invoke(result);
            onComplete?.Invoke(result);

            Action postFlow = () =>
            {
                if (!string.IsNullOrEmpty(destination.yarnNodeName))
                {
                    CC.UI.CCYarnDialogueUI.Instance?.PlayNode(destination.yarnNodeName, () =>
                    {
                        SaveManager.Instance?.SaveGame(SaveManager.AutoSaveSlot, "Auto-Save");
                        EventManager.Instance?.CheckAndTriggerEligibleEvent();
                    });
                }
                else
                {
                    SaveManager.Instance?.SaveGame(SaveManager.AutoSaveSlot, "Auto-Save");
                    EventManager.Instance?.CheckAndTriggerEligibleEvent();
                }
            };

            if (onComplete != null)
            {
                pendingPostOutingFlow = postFlow;
            }
            else
            {
                postFlow();
            }

            return true;
        }
        #endregion
    }
}
