using System;
using UnityEngine;
using CC.Core;
using CC.Systems.Time;
using CC.Systems.Stats;
using CC.Systems.Project;
using CC.Systems.Actions;
using CC.Systems.Events;
using CC.Systems.Character;

namespace CC.Systems.SaveLoad
{
    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

        public const int AutoSaveSlot = SaveStorage.AutoSaveSlot;
        public const int MaxManualSlots = SaveStorage.MaxManualSlots;

        [Header("Runtime Active Data")]
        [SerializeField] private SaveData currentSaveData = new SaveData();

        private float playTimeCounter = 0f;
        private bool isLoading = false;
        private int lastAutoSaveFrame = -1;
        private bool suppressNextAutoSave = false;
        private bool pendingAutoSaveAfterEvent = false;
        private string pendingAutoSaveName = "Auto-Save";

        public bool IsLoading => isLoading;
        public SaveData CurrentData => currentSaveData;
        public ProgressionSaveData Progression => currentSaveData.progression;
        public PlayerProfileSaveData Profile => currentSaveData.profile;

        public void UpdatePlayerProfile(string name, PlayerGender gender, string studio)
        {
            currentSaveData ??= new SaveData();
            currentSaveData.profile ??= new PlayerProfileSaveData();
            currentSaveData.profile.playerName = string.IsNullOrWhiteSpace(name) ? "Dev" : name.Trim();
            currentSaveData.profile.playerGender = gender;
            currentSaveData.profile.studioName = string.IsNullOrWhiteSpace(studio) ? "C&C Studio" : studio.Trim();
            EventBus.TriggerProfileUpdated();
        }

        public void ResetForNewGame(string playerName, PlayerGender gender, string studioName, bool prologueCompleted)
        {
            currentSaveData = new SaveData();
            playTimeCounter = 0f;
            lastAutoSaveFrame = -1;

            currentSaveData.profile.playerName = string.IsNullOrWhiteSpace(playerName) ? "Dev" : playerName.Trim();
            currentSaveData.profile.playerGender = gender;
            currentSaveData.profile.studioName = string.IsNullOrWhiteSpace(studioName) ? "C&C Studio" : studioName.Trim();

            if (prologueCompleted)
            {
                currentSaveData.progression.SetFlag("prologue_completed", 1);
            }

            EventBus.TriggerProfileUpdated();
        }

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

        public void SuppressNextAutoSave()
        {
            suppressNextAutoSave = true;
        }

        public void RequestDeferredAutoSave(string customSaveName = "Auto-Save")
        {
            pendingAutoSaveAfterEvent = true;
            pendingAutoSaveName = string.IsNullOrEmpty(customSaveName) ? "Auto-Save" : customSaveName;
        }

        public void TriggerDeferredAutoSaveIfPending()
        {
            if (!pendingAutoSaveAfterEvent || isLoading) return;
            if (EventManager.Instance != null && EventManager.Instance.IsEventRunning) return;
            if (CC.UI.CCYarnDialogueUI.Instance != null && CC.UI.CCYarnDialogueUI.Instance.IsOpen) return;

            pendingAutoSaveAfterEvent = false;
            SaveGame(AutoSaveSlot, pendingAutoSaveName);
        }

        private void OnEnable()
        {
            if (Instance != this) return;
            EventBus.OnPhaseChanged += HandlePhaseChangedForAutoSave;
        }

        private void OnDisable()
        {
            EventBus.OnPhaseChanged -= HandlePhaseChangedForAutoSave;
        }

        private void Update()
        {
            playTimeCounter += UnityEngine.Time.deltaTime;
        }

        private void HandlePhaseChangedForAutoSave(DayPhase newPhase, int currentDay)
        {
            if (isLoading) return;

            if (suppressNextAutoSave)
            {
                suppressNextAutoSave = false;
                return;
            }

            if (newPhase == DayPhase.Morning)
            {
                bool midEvent = (EventManager.Instance != null && EventManager.Instance.IsEventRunning)
                             || (CC.UI.CCYarnDialogueUI.Instance != null && CC.UI.CCYarnDialogueUI.Instance.IsOpen);
                if (midEvent)
                {
                    RequestDeferredAutoSave("Auto-Save (Start of Day)");
                }
                else
                {
                    SaveGame(AutoSaveSlot, "Auto-Save (Start of Day)");
                }
            }
        }

        public bool HasSave(int slotIndex) => SaveStorage.HasSave(slotIndex);

        public bool SaveGame(int slotIndex, string customSaveName = "")
        {
            if (isLoading) return false;

            // Avoid redundant back-to-back disk writes to AutoSaveSlot within the same frame
            if (slotIndex == AutoSaveSlot && lastAutoSaveFrame == UnityEngine.Time.frameCount)
            {
                return true;
            }

            try
            {
                currentSaveData ??= new SaveData();
                currentSaveData.meta ??= new SaveMetaData();
                currentSaveData.profile ??= new PlayerProfileSaveData();
                currentSaveData.timeAndProject ??= new TimeAndProjectSaveData();
                currentSaveData.stats ??= new StatsSaveData();
                currentSaveData.progression ??= new ProgressionSaveData();
                currentSaveData.progression.EnsureValidLists();

                var timeMgr = TimeManager.Instance;
                var statMgr = StatManager.Instance;
                var projMgr = ProjectManager.Instance;
                var shopMgr = ShopManager.Instance;
                var actionMgr = HourlyActionManager.Instance;
                var summaryUI = CC.UI.DailySummaryUI.Instance;

                // 1. Meta Data
                currentSaveData.meta.timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                currentSaveData.meta.playTimeSeconds = playTimeCounter;
                currentSaveData.meta.currentDay = timeMgr != null ? timeMgr.CurrentDay : 1;
                currentSaveData.meta.currentPhase = timeMgr != null ? timeMgr.CurrentPhase : DayPhase.Morning;
                currentSaveData.meta.projectProgress = projMgr != null ? projMgr.CurrentProgress : 0f;
                currentSaveData.meta.saveName = string.IsNullOrEmpty(customSaveName)
                    ? (slotIndex == AutoSaveSlot ? "Auto-Save" : $"Manual Slot {slotIndex}")
                    : customSaveName;
                currentSaveData.meta.playerName = currentSaveData.profile != null ? currentSaveData.profile.playerName : "Dev";
                currentSaveData.meta.playerGender = currentSaveData.profile != null ? currentSaveData.profile.playerGender : PlayerGender.Male;

                // 2. Time & Project
                if (timeMgr != null)
                {
                    currentSaveData.timeAndProject.currentDay = timeMgr.CurrentDay;
                    currentSaveData.timeAndProject.currentHour = timeMgr.CurrentHour;
                    currentSaveData.timeAndProject.currentPhase = timeMgr.CurrentPhase;
                    currentSaveData.timeAndProject.totalDeadlineDays = timeMgr.TotalDeadlineDays;
                }
                if (projMgr != null)
                {
                    currentSaveData.timeAndProject.projectProgress = projMgr.CurrentProgress;
                    currentSaveData.timeAndProject.projectName = projMgr.ProjectName;
                }

                // 3. Stats
                if (statMgr != null)
                {
                    currentSaveData.stats.money = statMgr.Money;
                    currentSaveData.stats.playerFatigue = statMgr.PlayerFatigue;
                    currentSaveData.stats.heroineFatigue = statMgr.HeroineFatigue;
                    currentSaveData.stats.affection = statMgr.Affection;
                    currentSaveData.stats.trust = statMgr.Trust;
                    currentSaveData.stats.houseworkSkill = statMgr.HouseworkSkill;
                }

                // 4. Progression & Inventory
                if (shopMgr != null)
                {
                    currentSaveData.progression.ownedUpgradeIds.Clear();
                    foreach (var item in shopMgr.OwnedPermanentUpgrades)
                    {
                        if (item != null && !string.IsNullOrEmpty(item.itemId))
                            currentSaveData.progression.ownedUpgradeIds.Add(item.itemId);
                    }
                }

                var heroine = HeroineController.Instance;
                if (heroine != null && heroine.CurrentOutfit != null)
                {
                    currentSaveData.progression.currentOutfitId = heroine.CurrentOutfit.outfitId;
                }

                var eventMgr = EventManager.Instance;
                if (eventMgr != null)
                {
                    currentSaveData.progression.eventLastTriggeredDays = eventMgr.GetLastTriggeredDaysList();
                }

                if (actionMgr != null)
                {
                    currentSaveData.progression.consecutiveWorkHours = actionMgr.ConsecutiveWorkHours;
                    currentSaveData.progression.isDay1LunchShopPending = actionMgr.IsDay1LunchShopPending;
                }

                if (summaryUI != null)
                {
                    summaryUI.ExportDayStartSnapshot(
                        out currentSaveData.progression.dayStartRecordedDay,
                        out currentSaveData.progression.dayStartMoney,
                        out currentSaveData.progression.dayStartProgress,
                        out currentSaveData.progression.dayStartAffection
                    );
                }

                if (!SaveStorage.WriteAtomic(slotIndex, currentSaveData, out string writeError))
                {
                    Debug.LogError($"[SaveManager] Failed to save game to Slot {slotIndex}: {writeError}");
                    EventBus.TriggerToast("บันทึกเกมไม่สำเร็จ!", 3f, new Color(0.6f, 0.15f, 0.15f, 0.92f));
                    return false;
                }

                if (slotIndex == AutoSaveSlot)
                {
                    lastAutoSaveFrame = UnityEngine.Time.frameCount;
                }

                Debug.Log($"[SaveManager] Game saved atomically to Slot {slotIndex} ({SaveStorage.GetSlotPath(slotIndex)})");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Failed to save game: {ex.Message}");
                return false;
            }
        }

        public bool LoadGame(int slotIndex)
        {
            if (!SaveStorage.HasSave(slotIndex))
            {
                Debug.LogWarning($"[SaveManager] No save file found at slot {slotIndex}");
                return false;
            }

            isLoading = true;
            try
            {
                var loaded = SaveStorage.ReadSlot(slotIndex, out bool fromBackup, out string readError);
                if (loaded == null)
                {
                    Debug.LogError($"[SaveManager] Failed to load Slot {slotIndex}: {readError}");
                    EventBus.TriggerToast("ไฟล์เซฟเสียหาย ไม่สามารถโหลดได้", 3.5f, new Color(0.6f, 0.15f, 0.15f, 0.92f));
                    return false;
                }

                currentSaveData = loaded;
                playTimeCounter = Mathf.Max(0f, currentSaveData.meta.playTimeSeconds);
                pendingAutoSaveAfterEvent = false;
                suppressNextAutoSave = false;

                CC.UI.CCYarnDialogueUI.Instance?.ForceStopDialogue();
                CodingMinigameController.Instance?.CloseMinigame();
                CC.UI.UIManager.Instance?.CloseAllModals();
                GameManager.Instance?.SetInGameState();

                ApplyLoadedDataToGame();

                if (fromBackup)
                {
                    EventBus.TriggerToast("กู้คืนไฟล์เซฟจากไฟล์สำรอง (.bak) สำเร็จ", 3.5f);
                }

                Debug.Log($"[SaveManager] Game loaded from Slot {slotIndex} (Day {currentSaveData.timeAndProject.currentDay}, Hour {currentSaveData.timeAndProject.currentHour}:00, Phase {currentSaveData.timeAndProject.currentPhase})");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Failed to load game: {ex.Message}");
                return false;
            }
            finally
            {
                isLoading = false;
            }
        }

        private void ApplyLoadedDataToGame()
        {
            var timeMgr = TimeManager.Instance;
            var statMgr = StatManager.Instance;
            var projMgr = ProjectManager.Instance;
            var shopMgr = ShopManager.Instance;
            var eventMgr = EventManager.Instance;
            var outingMgr = OutingManager.Instance;
            var actionMgr = HourlyActionManager.Instance;
            var heroineCtrl = HeroineController.Instance;

            // 1. Restore Shop Upgrades & Passives
            shopMgr?.RestoreOwnedUpgrades(currentSaveData.progression.ownedUpgradeIds);

            // 2. Restore Event Cooldowns
            eventMgr?.RestoreLastTriggeredDays(currentSaveData.progression.eventLastTriggeredDays);

            // 3. Restore Outing Cooldowns (explicitly reset to -99 when unset)
            if (outingMgr != null)
            {
                int savedDateDay = currentSaveData.progression.HasFlag("last_date_day")
                    ? currentSaveData.progression.GetFlag("last_date_day", -99)
                    : -99;
                outingMgr.RestoreLastDateDay(savedDateDay);
            }

            // 4. Restore Daily Action Tracking
            if (actionMgr != null)
            {
                int savedMorningWork = currentSaveData.progression.GetFlag("morning_work_hours", 0);
                actionMgr.RestoreFromSave(
                    savedMorningWork,
                    currentSaveData.progression.consecutiveWorkHours,
                    currentSaveData.progression.isDay1LunchShopPending
                );
            }

            // 5. Restore Stats atomically (broadcasts every stat to HUD without firing burnout)
            if (statMgr != null)
            {
                statMgr.LoadStats(
                    currentSaveData.stats.money,
                    currentSaveData.stats.playerFatigue,
                    currentSaveData.stats.heroineFatigue,
                    currentSaveData.stats.affection,
                    currentSaveData.stats.trust,
                    currentSaveData.stats.houseworkSkill
                );
            }

            // 6. Restore Project Progress & Name BEFORE LoadTime so DailySummaryUI snapshots accurate progress
            if (projMgr != null)
            {
                projMgr.LoadProject(
                    currentSaveData.timeAndProject.projectName,
                    currentSaveData.timeAndProject.projectProgress
                );
            }

            // 6b. Restore DailySummaryUI day-start snapshot & DemoCompleteUI state
            if (CC.UI.DailySummaryUI.Instance != null &&
                currentSaveData.progression.dayStartRecordedDay == currentSaveData.timeAndProject.currentDay)
            {
                CC.UI.DailySummaryUI.Instance.RestoreDayStartSnapshot(
                    currentSaveData.progression.dayStartRecordedDay,
                    currentSaveData.progression.dayStartMoney,
                    currentSaveData.progression.dayStartProgress,
                    currentSaveData.progression.dayStartAffection
                );
            }
            bool demoAlreadyCompleted = currentSaveData.progression.GetFlag("demo_completed") == 1
                                        && currentSaveData.timeAndProject.currentDay > 7;
            CC.UI.DemoCompleteUI.SetShownFromSave(demoAlreadyCompleted);

            // 7. Restore Heroine Outfit & clear transient incidents
            if (heroineCtrl != null)
            {
                heroineCtrl.ClearIncidentOnLoad();
                string outfitId = !string.IsNullOrEmpty(currentSaveData.progression.currentOutfitId)
                    ? currentSaveData.progression.currentOutfitId
                    : "outfit_casual";
                heroineCtrl.EquipOutfitById(outfitId);
            }

            // 8. Restore Time & Deadline (broadcasts Day/Hour/Phase while isLoading == true)
            if (timeMgr != null)
            {
                timeMgr.LoadTime(
                    currentSaveData.timeAndProject.currentDay,
                    currentSaveData.timeAndProject.currentHour,
                    currentSaveData.timeAndProject.currentPhase,
                    currentSaveData.timeAndProject.totalDeadlineDays
                );
            }

            // 9. Notify Profile & Feature Unlock listeners
            EventBus.TriggerProfileUpdated();
            EventBus.TriggerFeatureUnlocksChanged();
        }

        public SaveMetaData GetMetaData(int slotIndex) => SaveStorage.ReadMeta(slotIndex);
    }
}
