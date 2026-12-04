using System.Collections;
using UnityEngine;
using CC.Core;
using CC.Systems.Stats;
using CC.Systems.Time;
using CC.Systems.Project;
using CC.Systems.Character;
using CC.Systems.SaveLoad;
using CC.Systems.Events;
using CC.Systems.Room;

namespace CC.Systems.Actions
{
    /// <summary>
    /// Core Raising Sim Engine: Dispatches player actions with customizable durations (1 to X hours),
    /// applies dynamic stat changes (Flow State, Overwork, Burnout, Creative Spark, Outfit Perks),
    /// triggers heroine reactions, meal breaks (Lunch/Dinner checkpoints), and advances the clock.
    /// </summary>
    public class HourlyActionManager : MonoBehaviour
    {
        public static HourlyActionManager Instance { get; private set; }

        [Header("State Tracking")]
        [SerializeField] private int consecutiveWorkHours = 0;
        [SerializeField] private int consecutiveRestHours = 0;
        [SerializeField] private int morningWorkHours = 0;
        [SerializeField] private bool hasPendingHourAdvance = false;
        [SerializeField] private int pendingHoursToAdvance = 0;

        public int ConsecutiveWorkHours => consecutiveWorkHours;
        public int MorningWorkHours => morningWorkHours;
        public bool IsInFlowState => consecutiveWorkHours == 2;
        public bool IsOverworked => consecutiveWorkHours >= 3;
        public bool HasPendingHourAdvance => hasPendingHourAdvance;
        public int PendingHoursToAdvance => pendingHoursToAdvance;
        public bool IsDay1LunchShopPending { get; private set; } = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            if (Instance != this) return;
            EventBus.OnDayChanged += HandleDayChanged;
        }

        private void OnDisable()
        {
            EventBus.OnDayChanged -= HandleDayChanged;
        }

        public void ResetForNewGame()
        {
            StopAllCoroutines();
            consecutiveWorkHours = 0;
            consecutiveRestHours = 0;
            morningWorkHours = 0;
            hasPendingHourAdvance = false;
            pendingHoursToAdvance = 0;
            IsDay1LunchShopPending = false;
        }

        public void RestoreFromSave(int savedMorningWorkHours, int savedConsecutiveWorkHours = 0, bool savedDay1LunchPending = false)
        {
            StopAllCoroutines();
            consecutiveWorkHours = Mathf.Max(0, savedConsecutiveWorkHours);
            consecutiveRestHours = 0;
            morningWorkHours = Mathf.Max(0, savedMorningWorkHours);
            hasPendingHourAdvance = false;
            pendingHoursToAdvance = 0;
            IsDay1LunchShopPending = savedDay1LunchPending;
        }

        public void ResetConsecutiveWork()
        {
            consecutiveWorkHours = 0;
        }

        private void HandleDayChanged(int day, int daysRemaining)
        {
            if (SaveManager.Instance != null && SaveManager.Instance.IsLoading) return;

            consecutiveWorkHours = 0;
            consecutiveRestHours = 0;
            morningWorkHours = 0;
            hasPendingHourAdvance = false;
            pendingHoursToAdvance = 0;
            IsDay1LunchShopPending = false;
            SaveManager.Instance?.Progression.SetFlag("morning_work_hours", 0);
        }

        /// <summary>
        /// Executes an action chosen by the player for a duration of X hours (up to session cut-off).
        /// </summary>
        public void ExecuteAction(HourlyActionType actionType, int hours = 1, float minigameMultiplier = 1.0f)
        {
            if (hasPendingHourAdvance) return;
            if (CC.UI.CCYarnDialogueUI.Instance != null && CC.UI.CCYarnDialogueUI.Instance.IsOpen) return;

            var statMgr = StatManager.Instance;
            var timeMgr = TimeManager.Instance;
            var heroine = HeroineController.Instance;
            var projMgr = ProjectManager.Instance;
            var shopMgr = ShopManager.Instance;

            if (statMgr == null || timeMgr == null)
            {
                Debug.LogError("[HourlyActionManager] Core managers missing!");
                return;
            }

            if (actionType == HourlyActionType.Sleep)
            {
                ExecuteSleepTransition();
                return;
            }

            int maxAllowed = timeMgr.GetRemainingSessionHours();
            hours = Mathf.Clamp(hours, 1, maxAllowed);

            float devFatigueReduction = shopMgr != null ? shopMgr.TotalDevFatigueReductionRate : 0f;
            float outfitFatigueReduction = (heroine != null && heroine.CurrentOutfit != null)
                ? heroine.CurrentOutfit.fatigueReductionRate
                : 0f;
            float heroineFatigueReduction = (shopMgr != null ? shopMgr.TotalHeroineFatigueReductionRate : 0f) + outfitFatigueReduction;
            float devEfficiencyBoost = shopMgr != null ? shopMgr.TotalDevEfficiencyBoost : 0f;
            float artistEfficiencyBoost = shopMgr != null ? shopMgr.TotalArtistEfficiencyBoost : 0f;

            if (actionType == HourlyActionType.DevelopGame || actionType == HourlyActionType.Freelance)
            {
                if (timeMgr.CurrentPhase == DayPhase.Morning)
                {
                    morningWorkHours += hours;
                    SaveManager.Instance?.Progression.SetFlag("morning_work_hours", morningWorkHours);
                }
            }

            // Mark pending BEFORE applying stats so reactive listeners know an action is in flight
            hasPendingHourAdvance = true;
            pendingHoursToAdvance = hours;

            switch (actionType)
            {
                case HourlyActionType.DevelopGame:
                    consecutiveRestHours = 0;
                    float totalProgressGain = 0f;
                    float totalDevFatigue = 0f;
                    float totalHeroineFatigue = 0f;
                    bool hadFlow = false;
                    bool hadOverwork = false;
                    bool hadBurnout = statMgr.IsBurnout(TaskTarget.Both);
                    bool hadCreativeSpark = !hadBurnout && statMgr.HeroineFatigue < 30f && statMgr.Affection >= 50f;

                    for (int h = 0; h < hours; h++)
                    {
                        consecutiveWorkHours++;
                        float efficiency = 1.0f + ((devEfficiencyBoost + artistEfficiencyBoost) * 0.5f);

                        if (hadBurnout)
                        {
                            efficiency *= 0.5f;
                        }
                        else if (hadCreativeSpark)
                        {
                            efficiency *= 1.25f;
                        }

                        if (IsInFlowState)
                        {
                            efficiency *= 1.2f;
                            hadFlow = true;
                        }
                        else if (IsOverworked)
                        {
                            efficiency *= 0.7f;
                            hadOverwork = true;
                        }

                        totalProgressGain += 2.0f * efficiency;
                        totalDevFatigue += 10f * Mathf.Max(0.2f, 1f - devFatigueReduction);
                        totalHeroineFatigue += 10f * Mathf.Max(0.2f, 1f - heroineFatigueReduction);
                    }

                    totalProgressGain *= Mathf.Max(0.5f, minigameMultiplier);
                    projMgr?.AddProgress(totalProgressGain);
                    statMgr.ModifyStat(StatType.PlayerFatigue, totalDevFatigue);
                    statMgr.ModifyStat(StatType.HeroineFatigue, totalHeroineFatigue);

                    if (heroine != null)
                    {
                        heroine.MoveToSpot(RoomSpotType.ArtistDesk, HeroineState.WorkingAtDesk, $"นั่งทำงานวาดสไปรต์เคียงข้างคุณ ({hours} ชม.)");
                        if (hadOverwork || hadBurnout)
                            heroine.EmotionBubble?.ShowEmotion(EmotionType.Tired, 2.5f);
                        else if (hadFlow || hadCreativeSpark)
                            heroine.EmotionBubble?.ShowEmotion(EmotionType.Idea, 2.5f);
                        else
                            heroine.EmotionBubble?.ShowEmotion(EmotionType.Happy, 2.5f);
                    }

                    string bonusTag = minigameMultiplier > 1.05f ? $" (โบนัสโค้ด x{minigameMultiplier:F1}!)" : "";
                    string workMsg;
                    if (hadBurnout)
                        workMsg = $"ฝืนทำงานทั้งที่หมดแรง {hours} ชม. ประสิทธิภาพลดลง (+{totalProgressGain:F1}% Progress{bonusTag})";
                    else if (hadOverwork)
                        workMsg = $"ทำงานลากยาว {hours} ชม. เธอเริ่มล้า (+{totalProgressGain:F1}% Progress{bonusTag})";
                    else if (hadFlow)
                        workMsg = $"เข้าสู่ช่วง Flow State! ลุยงาน {hours} ชม. (+{totalProgressGain:F1}% Progress{bonusTag})";
                    else if (hadCreativeSpark)
                        workMsg = $"เนวี่กำลังไฟแรง! ลุยงาน {hours} ชม. (+{totalProgressGain:F1}% Progress{bonusTag})";
                    else
                        workMsg = $"ทำงานร่วมกัน {hours} ชม. อย่างตั้งใจ (+{totalProgressGain:F1}% Progress{bonusTag})";

                    EventBus.TriggerHourlyActionExecuted(actionType, workMsg);
                    break;

                case HourlyActionType.Freelance:
                    consecutiveRestHours = 0;
                    int totalMoney = 0;
                    float totalFreelanceFatigue = 0f;
                    float freelanceScale = statMgr.IsBurnout(TaskTarget.Dev) ? 0.6f : 1.0f;

                    for (int h = 0; h < hours; h++)
                    {
                        consecutiveWorkHours++;
                        totalMoney += Mathf.RoundToInt(75 * (1f + devEfficiencyBoost) * freelanceScale);
                        totalFreelanceFatigue += 12f * Mathf.Max(0.2f, 1f - devFatigueReduction);
                    }

                    statMgr.ModifyStat(StatType.Money, totalMoney);
                    statMgr.ModifyStat(StatType.PlayerFatigue, totalFreelanceFatigue);

                    if (heroine != null)
                    {
                        heroine.EmotionBubble?.ShowEmotion(EmotionType.Idea, 2.0f);
                    }

                    EventBus.TriggerHourlyActionExecuted(actionType, $"ทำงานฟรีแลนซ์ด่วน {hours} ชม. ได้รับเงิน +${totalMoney}");
                    break;

                case HourlyActionType.RestAndTea:
                    consecutiveWorkHours = 0;
                    consecutiveRestHours += hours;

                    statMgr.ModifyStat(StatType.PlayerFatigue, -20f * hours);
                    statMgr.ModifyStat(StatType.HeroineFatigue, -20f * hours);
                    statMgr.ModifyStat(StatType.Affection, 1f * hours);

                    if (heroine != null)
                    {
                        heroine.MoveToSpot(RoomSpotType.LivingSofa, HeroineState.RelaxingOnSofa, $"นั่งจิบชาร้อนผ่อนคลายบนโซฟา ({hours} ชม.)");
                        heroine.EmotionBubble?.ShowEmotion(EmotionType.Happy, 3.0f);
                    }

                    EventBus.TriggerHourlyActionExecuted(actionType, $"ชงชาร้อนพักผ่อน {hours} ชม. (-{20 * hours}% Fatigue ทั้งคู่ สดชื่นขึ้น)");
                    break;

                case HourlyActionType.Chat:
                    consecutiveWorkHours = 0;
                    consecutiveRestHours += hours;

                    statMgr.ModifyStat(StatType.Trust, 2f * hours);
                    statMgr.ModifyStat(StatType.Affection, 2f * hours);
                    statMgr.ModifyStat(StatType.PlayerFatigue, -5f * hours);
                    statMgr.ModifyStat(StatType.HeroineFatigue, -6f * hours);

                    if (heroine != null)
                    {
                        heroine.EmotionBubble?.ShowEmotion(EmotionType.Happy, 3.0f);
                    }

                    CC.UI.CCYarnDialogueUI.Instance?.TryPlayContextualChat(timeMgr.CurrentPhase);
                    EventBus.TriggerHourlyActionExecuted(actionType, $"นั่งพูดคุยเปิดใจ {hours} ชม. (+{2 * hours} Trust, +{2 * hours} Affection)");
                    break;

                case HourlyActionType.Skinship:
                    consecutiveWorkHours = 0;
                    consecutiveRestHours += hours;

                    statMgr.ModifyStat(StatType.Affection, 4f * hours);
                    statMgr.ModifyStat(StatType.Trust, 1f * hours);
                    statMgr.ModifyStat(StatType.HeroineFatigue, -8f * hours);

                    if (heroine != null)
                    {
                        heroine.EmotionBubble?.ShowEmotion(EmotionType.Love, 3.5f);
                    }

                    EventBus.TriggerHourlyActionExecuted(actionType, $"สกินชิพใกล้ชิด {hours} ชม. (+{4 * hours} Affection)");
                    break;

                case HourlyActionType.SpecialNight:
                    if (timeMgr.CurrentPhase != DayPhase.Night)
                    {
                        hasPendingHourAdvance = false;
                        pendingHoursToAdvance = 0;
                        Debug.LogWarning("[HourlyActionManager] Special Night action only available during Night phase!");
                        return;
                    }

                    consecutiveWorkHours = 0;
                    consecutiveRestHours += 1;
                    pendingHoursToAdvance = 1;

                    statMgr.ModifyStat(StatType.Affection, 6f);
                    statMgr.ModifyStat(StatType.Trust, 3f);
                    statMgr.ModifyStat(StatType.HeroineFatigue, -15f);

                    if (heroine != null)
                    {
                        heroine.MoveToSpot(RoomSpotType.BedroomBed, HeroineState.SleepingInBed, "นั่งพูดคุยและสกินชิพใกล้ชิดบนเตียง");
                        heroine.EmotionBubble?.ShowEmotion(EmotionType.Love, 4.0f);
                    }

                    EventBus.TriggerHourlyActionExecuted(actionType, "บรรยากาศเงียบสงบยามดึก... ทั้งคู่สกินชิพและพูดคุยกันอย่างแนบชิด (+6 Affection)");
                    break;
            }

            if (CC.UI.CCYarnDialogueUI.Instance != null && CC.UI.CCYarnDialogueUI.Instance.IsOpen)
            {
                StartCoroutine(WaitDialogueThenAdvanceHour());
            }
            else
            {
                CompleteActivityAndAdvanceHour();
            }
        }

        private IEnumerator WaitDialogueThenAdvanceHour()
        {
            while (CC.UI.CCYarnDialogueUI.Instance != null && CC.UI.CCYarnDialogueUI.Instance.IsOpen)
            {
                yield return null;
            }
            CompleteActivityAndAdvanceHour();
        }

        /// <summary>
        /// Finalizes the activity: advances time by pendingHoursToAdvance and auto-saves the game.
        /// Also handles Meal Break transitions (Lunch at 12:00, Dinner at 18:00).
        /// </summary>
        public void CompleteActivityAndAdvanceHour()
        {
            if (!hasPendingHourAdvance) return;
            hasPendingHourAdvance = false;

            int advanceCount = pendingHoursToAdvance > 0 ? pendingHoursToAdvance : 1;
            pendingHoursToAdvance = 0;

            var timeMgr = TimeManager.Instance;
            if (timeMgr != null)
            {
                timeMgr.AdvanceHour(advanceCount);
                Debug.Log($"[HourlyActionManager] Activity completed ({advanceCount}h). Time advanced to {timeMgr.FormattedTimeWithAmPm}");
            }

            HandlePostTimeAdvanceCheckpoints();
        }

        /// <summary>
        /// Called by external time-advancing flows (e.g. OutingManager errands) so Meal Breaks (12:00 / 18:00),
        /// Day 1 Lunch Tutorial, Auto-Save, and Story Events are never skipped.
        /// </summary>
        public void HandleExternalHourAdvance()
        {
            HandlePostTimeAdvanceCheckpoints();
        }

        private void HandlePostTimeAdvanceCheckpoints()
        {
            var timeMgr = TimeManager.Instance;
            if (timeMgr != null)
            {
                if (timeMgr.CurrentHour == 12)
                {
                    TriggerMealBreak(isLunch: true);
                    return;
                }
                if (timeMgr.CurrentHour == 18)
                {
                    TriggerMealBreak(isLunch: false);
                    return;
                }
                if (timeMgr.CurrentHour >= 24)
                {
                    return;
                }
            }

            var eventMgr = EventManager.Instance;
            bool triggeredEvent = false;
            if (eventMgr != null && !eventMgr.IsEventRunning)
            {
                triggeredEvent = eventMgr.CheckAndTriggerEligibleEvent();
            }

            if (triggeredEvent || (eventMgr != null && eventMgr.IsEventRunning)
                || (CC.UI.CCYarnDialogueUI.Instance != null && CC.UI.CCYarnDialogueUI.Instance.IsOpen))
            {
                SaveManager.Instance?.RequestDeferredAutoSave("Auto-Save");
            }
            else
            {
                SaveManager.Instance?.SaveGame(SaveManager.AutoSaveSlot, "Auto-Save");
            }
        }

        /// <summary>
        /// Automated Meal Break (Slice-of-Life checkpoint):
        /// Recovers -25% fatigue for both characters. Upon dismissal, advances clock by 1 hour (12->13 or 18->19).
        /// </summary>
        public void TriggerMealBreak(bool isLunch)
        {
            var statMgr = StatManager.Instance;
            var timeMgr = TimeManager.Instance;
            var heroine = HeroineController.Instance;
            var dialogueUI = CC.UI.CCYarnDialogueUI.Instance;

            // Special Day 1 Lunch Tutorial: talk first, then pause at 12:00 and require buying lunch from ConvenienceStore
            if (isLunch && timeMgr != null && timeMgr.CurrentDay == 1)
            {
                if (heroine != null)
                {
                    heroine.MoveToSpot(RoomSpotType.ArtistDesk, HeroineState.WorkingAtDesk, "ปั่นเส้นร่างรอตัวเอกออกไปซื้อข้าวเที่ยง");
                }

                EventBus.TriggerToast("พักเที่ยงวันที่ 1 (12:00 น.)", 3.0f);
                System.Action openDay1Shop = () =>
                {
                    IsDay1LunchShopPending = true;
                    EventBus.TriggerFeatureUnlocksChanged();
                    if (CC.UI.OutingUI.Instance != null)
                    {
                        CC.UI.OutingUI.Instance.OpenErrandsMenu();
                    }
                    else if (CC.UI.ShopUI.Instance != null)
                    {
                        CC.UI.ShopUI.Instance.OpenStore(StoreType.ConvenienceStore);
                    }
                    else
                    {
                        CompleteDay1LunchShopping();
                    }
                };

                if (dialogueUI != null)
                {
                    dialogueUI.PlayNode("Daily_Lunch", onComplete: openDay1Shop);
                }
                else
                {
                    openDay1Shop();
                }
                return;
            }

            if (statMgr != null)
            {
                statMgr.ModifyStat(StatType.PlayerFatigue, -25f);
                statMgr.ModifyStat(StatType.HeroineFatigue, -25f);
                statMgr.ModifyStat(StatType.Affection, 2f);
            }

            if (heroine != null)
            {
                heroine.MoveToSpot(RoomSpotType.LivingSofa, HeroineState.RelaxingOnSofa, isLunch ? "พักกินข้าวเที่ยงด้วยกัน" : "กินข้าวเย็นด้วยกัน");
                heroine.EmotionBubble?.ShowEmotion(EmotionType.Happy, 3.5f);
            }

            string mealTitle = isLunch ? "พักเที่ยงเติมพลัง! (12:00 - 13:00)" : "มื้อเย็นแสนอร่อย! (18:00 - 19:00)";
            EventBus.TriggerToast(mealTitle, 3.5f);

            System.Action finishMeal = () =>
            {
                timeMgr?.AdvanceHour(1);
                SaveManager.Instance?.SaveGame(SaveManager.AutoSaveSlot, "Auto-Save");
                EventManager.Instance?.CheckAndTriggerEligibleEvent();
            };

            string mealNode = isLunch ? "Daily_Lunch" : "Daily_Dinner";
            if (dialogueUI != null)
            {
                dialogueUI.PlayNode(mealNode, onComplete: finishMeal);
            }
            else
            {
                finishMeal();
            }
        }

        public void CompleteDay1LunchShopping()
        {
            if (!IsDay1LunchShopPending) return;
            IsDay1LunchShopPending = false;

            SaveManager.Instance?.Progression.SetFlag("unlocked_convenience_shop", 1);
            EventBus.TriggerFeatureUnlocksChanged();

            var statMgr = StatManager.Instance;
            if (statMgr != null)
            {
                statMgr.ModifyStat(StatType.PlayerFatigue, -20f);
                statMgr.ModifyStat(StatType.HeroineFatigue, -20f);
                statMgr.ModifyStat(StatType.Affection, 2f);
            }

            System.Action finishReturn = () =>
            {
                TimeManager.Instance?.AdvanceHour(1);
                SaveManager.Instance?.SaveGame(SaveManager.AutoSaveSlot, "Auto-Save");
                EventManager.Instance?.CheckAndTriggerEligibleEvent();
            };

            if (CC.UI.CCYarnDialogueUI.Instance != null)
            {
                CC.UI.CCYarnDialogueUI.Instance.PlayNode("Day1_Lunch_Return", onComplete: finishReturn);
            }
            else
            {
                finishReturn();
            }
        }

        public void HandleMidnightReached()
        {
            var eventMgr = EventManager.Instance;
            if (eventMgr != null && !eventMgr.IsEventRunning)
            {
                eventMgr.CheckAndTriggerEligibleEvent();
            }

            if ((eventMgr != null && eventMgr.IsEventRunning)
                || (CC.UI.CCYarnDialogueUI.Instance != null && CC.UI.CCYarnDialogueUI.Instance.IsOpen))
            {
                StartCoroutine(WaitDialogueThenForceSleep());
            }
            else
            {
                EventBus.TriggerToast("เที่ยงคืนแล้ว! ถึงเวลาเข้านอนพักผ่อน...", 2.5f);
                ExecuteSleepTransition();
            }
        }

        private IEnumerator WaitDialogueThenForceSleep()
        {
            while ((EventManager.Instance != null && EventManager.Instance.IsEventRunning)
                || (CC.UI.CCYarnDialogueUI.Instance != null && CC.UI.CCYarnDialogueUI.Instance.IsOpen))
            {
                yield return null;
            }
            EventBus.TriggerToast("เที่ยงคืนแล้ว! ถึงเวลาเข้านอนพักผ่อน...", 2.5f);
            ExecuteSleepTransition();
        }

        /// <summary>
        /// Initiates the Sleep transition: triggers Daily Summary popup.
        /// </summary>
        public void ExecuteSleepTransition()
        {
            CC.UI.DailySummaryUI.Instance?.ShowDailySummary();
        }

        /// <summary>
        /// Night Sleep Lifecycle: Heals fatigue, applies outfit daily bonus, saves game, and advances to tomorrow 08:00 AM.
        /// Called when player confirms wake-up from the Daily Summary UI.
        /// </summary>
        public void ConfirmWakeUpAndStartNewDay()
        {
            var statMgr = StatManager.Instance;
            var timeMgr = TimeManager.Instance;
            var saveMgr = SaveManager.Instance;
            var heroine = HeroineController.Instance;

            // End of Day 7 Demo Cap: show Demo Complete screen before advancing to Day 8
            if (timeMgr != null && timeMgr.CurrentDay == 7 && CC.UI.DemoCompleteUI.Instance != null && !CC.UI.DemoCompleteUI.HasShownDemoEnd)
            {
                if (saveMgr != null)
                {
                    saveMgr.Progression.SetFlag("demo_completed", 1);
                    saveMgr.SaveGame(SaveManager.AutoSaveSlot, "Demo Completed (Day 7)");
                }
                CC.UI.DemoCompleteUI.Instance.ShowDemoComplete();
                return;
            }

            if (statMgr != null)
            {
                statMgr.ApplyNightRest(devRecovery: 60f, artistRecovery: 60f);

                if (heroine != null && heroine.CurrentOutfit != null && heroine.CurrentOutfit.dailyAffectionBonus > 0f)
                {
                    statMgr.ModifyStat(StatType.Affection, heroine.CurrentOutfit.dailyAffectionBonus);
                }
            }

            consecutiveWorkHours = 0;
            consecutiveRestHours = 0;

            timeMgr?.AdvanceToNextDay();

            if (heroine != null)
            {
                heroine.MoveToSpot(RoomSpotType.LivingSofa, HeroineState.Idle, "ตื่นนอนเตรียมเริ่มวันใหม่");
                heroine.EmotionBubble?.HideEmotion();
            }

            Debug.Log("[HourlyActionManager] Good morning! New day started at 08:00 AM.");
        }
    }
}
