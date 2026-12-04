using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CC.Core;
using CC.Systems.Actions;
using CC.Systems.Time;
using CC.Systems.Project;
using CC.Systems.SaveLoad;

namespace CC.UI
{
    /// <summary>
    /// Raising Sim action panel with customizable session duration (1 to X hours).
    /// Hidden by default, pops up when player clicks on the heroine.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class HourlyActionUI : MonoBehaviour
    {
        public static HourlyActionUI Instance { get; private set; }

        [Header("Root & Containers")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform panelRectTransform;
        [SerializeField] private Button backdropCloseButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private TextMeshProUGUI panelTitleText;

        [Header("Clock & Status Display")]
        [SerializeField] private TextMeshProUGUI clockText;
        [SerializeField] private TextMeshProUGUI statusBadgeText;

        [Header("Duration Selector")]
        [SerializeField] private TextMeshProUGUI sessionInfoText;
        [SerializeField] private TextMeshProUGUI durationDisplayText;
        [SerializeField] private Button minusHourButton;
        [SerializeField] private Button plusHourButton;
        [SerializeField] private Button maxCutoffButton;
        [SerializeField] private TextMeshProUGUI maxCutoffButtonText;

        [Header("Action Buttons")]
        [SerializeField] private Button workGameButton;
        [SerializeField] private Button freelanceButton;
        [SerializeField] private Button restTeaButton;
        [SerializeField] private Button chatButton;
        [SerializeField] private Button skinshipButton;

        [Header("Action Button Labels")]
        [SerializeField] private TextMeshProUGUI workGameLabel;
        [SerializeField] private TextMeshProUGUI freelanceLabel;
        [SerializeField] private TextMeshProUGUI restTeaLabel;
        [SerializeField] private TextMeshProUGUI chatLabel;
        [SerializeField] private TextMeshProUGUI skinshipLabel;

        [Header("Special Contextual Buttons")]
        [SerializeField] private Button specialNightButton;
        [SerializeField] private Button sleepButton;

        [Header("Outing & Dating Buttons")]
        [SerializeField] private Button errandButton;
        [SerializeField] private Button allDayDateButton;
        [SerializeField] private TextMeshProUGUI allDayDateLabel;

        [Header("Animation Settings")]
        [SerializeField] private float animationDuration = 0.18f;
        private Coroutine activeAnimCoroutine;
        private bool isOpen = false;
        private int selectedHours = 1;

        public bool IsOpen => isOpen;
        public int SelectedHours => selectedHours;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (panelRoot == null) panelRoot = gameObject;
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (panelRectTransform == null) panelRectTransform = GetComponent<RectTransform>();

            WireButtons();
            SetImmediateState(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            EventBus.OnHourChanged += HandleHourChanged;
            EventBus.OnPhaseChanged += HandlePhaseChanged;
            EventBus.OnHourlyActionExecuted += HandleActionExecuted;
            EventBus.OnFeatureUnlocksChanged += RefreshUI;
        }

        private void OnDisable()
        {
            EventBus.OnHourChanged -= HandleHourChanged;
            EventBus.OnPhaseChanged -= HandlePhaseChanged;
            EventBus.OnHourlyActionExecuted -= HandleActionExecuted;
            EventBus.OnFeatureUnlocksChanged -= RefreshUI;
        }

        private void Start()
        {
            RefreshUI();
            SetImmediateState(false);
        }

        private void WireButtons()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(CloseMenu);
            }

            if (backdropCloseButton != null)
            {
                backdropCloseButton.onClick.RemoveAllListeners();
                backdropCloseButton.onClick.AddListener(CloseMenu);
            }

            if (minusHourButton != null)
            {
                minusHourButton.onClick.RemoveAllListeners();
                minusHourButton.onClick.AddListener(() => ModifySelectedHours(-1));
            }

            if (plusHourButton != null)
            {
                plusHourButton.onClick.RemoveAllListeners();
                plusHourButton.onClick.AddListener(() => ModifySelectedHours(1));
            }

            if (maxCutoffButton != null)
            {
                maxCutoffButton.onClick.RemoveAllListeners();
                maxCutoffButton.onClick.AddListener(() =>
                {
                    var timeMgr = TimeManager.Instance;
                    int max = timeMgr != null ? timeMgr.GetRemainingSessionHours() : 4;
                    SetSelectedHours(max);
                });
            }

            if (workGameButton != null)
            {
                workGameButton.onClick.RemoveAllListeners();
                workGameButton.onClick.AddListener(() =>
                {
                    if (HourlyActionManager.Instance != null && HourlyActionManager.Instance.HasPendingHourAdvance) return;
                    if (CodingMinigameController.Instance != null && CodingMinigameController.Instance.IsMinigameActive) return;

                    int hoursToWork = selectedHours;
                    CloseMenu();

                    if (CodingMinigameController.Instance != null)
                    {
                        CodingMinigameController.Instance.StartWorkMinigameSession(hoursToWork);
                    }
                    else
                    {
                        HourlyActionManager.Instance?.ExecuteAction(HourlyActionType.DevelopGame, hoursToWork);
                    }
                });
            }

            if (freelanceButton != null)
            {
                freelanceButton.onClick.RemoveAllListeners();
                freelanceButton.onClick.AddListener(() =>
                {
                    HourlyActionManager.Instance?.ExecuteAction(HourlyActionType.Freelance, selectedHours);
                    CloseMenu();
                });
            }

            if (restTeaButton != null)
            {
                restTeaButton.onClick.RemoveAllListeners();
                restTeaButton.onClick.AddListener(() =>
                {
                    HourlyActionManager.Instance?.ExecuteAction(HourlyActionType.RestAndTea, selectedHours);
                    CloseMenu();
                });
            }

            if (chatButton != null)
            {
                chatButton.onClick.RemoveAllListeners();
                chatButton.onClick.AddListener(() =>
                {
                    HourlyActionManager.Instance?.ExecuteAction(HourlyActionType.Chat, selectedHours);
                    CloseMenu();
                });
            }

            if (skinshipButton != null)
            {
                skinshipButton.onClick.RemoveAllListeners();
                skinshipButton.onClick.AddListener(() =>
                {
                    HourlyActionManager.Instance?.ExecuteAction(HourlyActionType.Skinship, selectedHours);
                    CloseMenu();
                });
            }

            if (specialNightButton != null)
            {
                specialNightButton.onClick.RemoveAllListeners();
                specialNightButton.onClick.AddListener(() =>
                {
                    HourlyActionManager.Instance?.ExecuteAction(HourlyActionType.SpecialNight, 1);
                    CloseMenu();
                });
            }

            if (sleepButton != null)
            {
                sleepButton.onClick.RemoveAllListeners();
                sleepButton.onClick.AddListener(() =>
                {
                    HourlyActionManager.Instance?.ExecuteAction(HourlyActionType.Sleep, 0);
                    CloseMenu();
                });
            }

            if (errandButton != null)
            {
                errandButton.onClick.RemoveAllListeners();
                errandButton.onClick.AddListener(() =>
                {
                    CloseMenu();
                    var outing = OutingUI.Instance ?? FindAnyObjectByType<OutingUI>(FindObjectsInactive.Include);
                    outing?.OpenErrandsMenu();
                });
            }

            if (allDayDateButton != null)
            {
                allDayDateButton.onClick.RemoveAllListeners();
                allDayDateButton.onClick.AddListener(() =>
                {
                    var outingMgr = OutingManager.Instance;
                    if (outingMgr != null && !outingMgr.CanGoOnAllDayDate(out string reason))
                    {
                        EventBus.TriggerToast(reason, 3.5f);
                        return;
                    }

                    CloseMenu();
                    var outing = OutingUI.Instance ?? FindAnyObjectByType<OutingUI>(FindObjectsInactive.Include);
                    outing?.OpenAllDayDateMenu();
                });
            }
        }

        private void HandleHourChanged(int hour, DayPhase phase) => RefreshUI();
        private void HandlePhaseChanged(DayPhase phase, int day) => RefreshUI();

        private void HandleActionExecuted(HourlyActionType type, string feedback)
        {
            RefreshUI();
        }

        public void ModifySelectedHours(int delta)
        {
            var timeMgr = TimeManager.Instance;
            int max = timeMgr != null ? timeMgr.GetRemainingSessionHours() : 4;
            selectedHours = Mathf.Clamp(selectedHours + delta, 1, max);
            UpdateDurationUI();
        }

        public void SetSelectedHours(int hours)
        {
            var timeMgr = TimeManager.Instance;
            int max = timeMgr != null ? timeMgr.GetRemainingSessionHours() : 4;
            selectedHours = Mathf.Clamp(hours, 1, max);
            UpdateDurationUI();
        }

        private void UpdateDurationUI()
        {
            var timeMgr = TimeManager.Instance;
            int max = timeMgr != null ? timeMgr.GetRemainingSessionHours() : 4;
            selectedHours = Mathf.Clamp(selectedHours, 1, max);

            if (durationDisplayText != null)
                durationDisplayText.text = $"<b>{selectedHours}</b> ชม.";

            if (sessionInfoText != null && timeMgr != null)
                sessionInfoText.text = $"{timeMgr.GetSessionName()}\n<color=#66ffff>เหลืออีก {max} ชม. ถึงเวลาตัดรอบ</color>";

            if (maxCutoffButtonText != null)
                maxCutoffButtonText.text = $"ทำจนถึงตัดรอบ ({max} ชม.)";

            if (minusHourButton != null) minusHourButton.interactable = selectedHours > 1;
            if (plusHourButton != null) plusHourButton.interactable = selectedHours < max;

            if (workGameLabel != null) workGameLabel.text = $"นั่งทำงานเกมหลัก ({selectedHours} ชม.)";
            if (freelanceLabel != null) freelanceLabel.text = $"รับงานฟรีแลนซ์ด่วน ({selectedHours} ชม.)";
            if (restTeaLabel != null) restTeaLabel.text = $"พักผ่อน / ชงชาร้อน ({selectedHours} ชม.)";
            if (chatLabel != null) chatLabel.text = $"พูดคุย / ชวนคุย ({selectedHours} ชม.)";
            if (skinshipLabel != null) skinshipLabel.text = $"ลูบหัว / สกินชิพ ({selectedHours} ชม.)";

            var outingMgr = OutingManager.Instance;
            if (allDayDateButton != null)
            {
                string reason = string.Empty;
                bool canDate = outingMgr != null && outingMgr.CanGoOnAllDayDate(out reason);
                bool canAfford = outingMgr == null || outingMgr.CanAffordAnyAllDayDate();

                allDayDateButton.interactable = canDate && canAfford;
                if (allDayDateLabel != null)
                {
                    if (canDate && canAfford)
                    {
                        allDayDateLabel.text = "ออกไปเที่ยวเต็มวัน (ถึง 19:00 น.)";
                    }
                    else if (canDate && !canAfford)
                    {
                        int minCost = outingMgr.GetCheapestAllDayDateCost();
                        allDayDateLabel.text = $"ออกไปเที่ยว (ต้องมีอย่างน้อย ${minCost})";
                    }
                    else
                    {
                        allDayDateLabel.text = (timeMgr != null && timeMgr.CurrentHour >= 10)
                            ? "ออกไปเที่ยว (หมดเวลาชวนหลัง 10:00 น.)"
                            : $"ออกไปเที่ยว ({reason})";
                    }
                }
            }

            if (errandButton != null)
            {
                // Check withNavy=false so player can still run Solo errands even when Navy is sick
                bool canErrand = outingMgr != null && outingMgr.CanGoOnErrand(false, out _);
                errandButton.interactable = canErrand;
            }
        }

        public void ToggleMenu()
        {
            if (isOpen) CloseMenu();
            else OpenMenu();
        }

        public void OpenMenu()
        {
            if (isOpen) return;
            isOpen = true;

            var timeMgr = TimeManager.Instance;
            int max = timeMgr != null ? timeMgr.GetRemainingSessionHours() : 4;
            selectedHours = Mathf.Clamp(selectedHours, 1, max);

            RefreshUI();

            if (activeAnimCoroutine != null) StopCoroutine(activeAnimCoroutine);
            activeAnimCoroutine = StartCoroutine(AnimateMenu(true));
        }

        public void CloseMenu()
        {
            if (!isOpen) return;
            isOpen = false;

            if (activeAnimCoroutine != null) StopCoroutine(activeAnimCoroutine);
            activeAnimCoroutine = StartCoroutine(AnimateMenu(false));
        }

        private void SetImmediateState(bool open)
        {
            isOpen = open;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = open ? 1f : 0f;
                canvasGroup.interactable = open;
                canvasGroup.blocksRaycasts = open;
            }
            if (backdropCloseButton != null)
            {
                backdropCloseButton.gameObject.SetActive(open);
            }
        }

        private IEnumerator AnimateMenu(bool show)
        {
            if (backdropCloseButton != null)
            {
                backdropCloseButton.gameObject.SetActive(show);
            }

            float elapsed = 0f;
            float startAlpha = canvasGroup != null ? canvasGroup.alpha : (show ? 0f : 1f);
            float targetAlpha = show ? 1f : 0f;

            if (canvasGroup != null)
            {
                canvasGroup.interactable = show;
                canvasGroup.blocksRaycasts = show;
            }

            while (elapsed < animationDuration)
            {
                elapsed += UnityEngine.Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / animationDuration);
                float smoothT = Mathf.SmoothStep(0f, 1f, t);

                if (canvasGroup != null)
                {
                    canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, smoothT);
                }

                yield return null;
            }

            SetImmediateState(show);
            activeAnimCoroutine = null;
        }

        public void RefreshUI()
        {
            if (panelTitleText == null)
            {
                panelTitleText = transform.Find("Header_Title/PanelTitle")?.GetComponent<TextMeshProUGUI>();
            }
            if (panelTitleText != null)
            {
                string studioName = SaveManager.Instance != null && SaveManager.Instance.Profile != null && !string.IsNullOrEmpty(SaveManager.Instance.Profile.studioName)
                    ? SaveManager.Instance.Profile.studioName
                    : GameSessionContext.PendingStudioName;
                if (string.IsNullOrEmpty(studioName)) studioName = "C&C Studio";
                panelTitleText.text = $"<b>ระบบวางแผนงานของ {studioName}</b>";
            }

            var timeMgr = TimeManager.Instance;
            var actionMgr = HourlyActionManager.Instance;

            if (timeMgr != null && clockText != null)
                clockText.text = timeMgr.FormattedTimeWithAmPm;

            if (statusBadgeText != null && actionMgr != null)
            {
                if (actionMgr.IsInFlowState)
                {
                    statusBadgeText.text = "<color=#66ffff>Flow State (+20%)</color>";
                    statusBadgeText.gameObject.SetActive(true);
                }
                else if (actionMgr.IsOverworked)
                {
                    statusBadgeText.text = "<color=#ff6666>Overworked (-30%)</color>";
                    statusBadgeText.gameObject.SetActive(true);
                }
                else
                {
                    statusBadgeText.gameObject.SetActive(false);
                }
            }

            int day = timeMgr != null ? timeMgr.CurrentDay : 1;
            var prog = SaveManager.Instance?.Progression;
            bool isDay4OutingLock = OutingManager.Instance != null && OutingManager.Instance.IsDay4MandatoryOutingActive();

            bool caretakingUnlocked = day >= 3 || (prog != null && prog.GetFlag("unlocked_caretaking") > 0);
            bool shopUnlocked = day >= 3 || (prog != null && (prog.GetFlag("unlocked_shop") > 0 || prog.GetFlag("unlocked_convenience_shop") > 0));
            bool outingUnlocked = day >= 4 || (prog != null && prog.GetFlag("unlocked_outing") > 0);

            if (workGameButton != null) workGameButton.gameObject.SetActive(!isDay4OutingLock);
            if (freelanceButton != null) freelanceButton.gameObject.SetActive(!isDay4OutingLock);
            if (chatButton != null) chatButton.gameObject.SetActive(!isDay4OutingLock);
            if (restTeaButton != null) restTeaButton.gameObject.SetActive(!isDay4OutingLock && caretakingUnlocked);
            if (skinshipButton != null) skinshipButton.gameObject.SetActive(false);
            if (errandButton != null) errandButton.gameObject.SetActive(!isDay4OutingLock && shopUnlocked);
            if (allDayDateButton != null) allDayDateButton.gameObject.SetActive(outingUnlocked || isDay4OutingLock);

            bool isNight = timeMgr != null && timeMgr.CurrentPhase == DayPhase.Night;
            if (specialNightButton != null) specialNightButton.gameObject.SetActive(false);
            if (sleepButton != null) sleepButton.gameObject.SetActive(isNight);

            UpdateDurationUI();
        }
    }
}
