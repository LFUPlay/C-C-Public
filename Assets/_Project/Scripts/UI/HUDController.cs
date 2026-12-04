using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CC.Core;
using CC.Systems.Time;
using CC.Systems.Stats;
using CC.Systems.Project;
using CC.Systems.Character;
using CC.Systems.Actions;
using CC.Systems.SaveLoad;

namespace CC.UI
{
    public class HUDController : MonoBehaviour
    {
        public static HUDController Instance { get; private set; }

        [Header("Date & Time Bar")]
        [SerializeField] private TextMeshProUGUI dayLabel;
        [SerializeField] private TextMeshProUGUI phaseBadge;
        [SerializeField] private TextMeshProUGUI deadlineLabel;

        [Header("Economy & Stats")]
        [SerializeField] private TextMeshProUGUI moneyLabel;
        [SerializeField] private TextMeshProUGUI affectionLabel;
        [SerializeField] private TextMeshProUGUI trustLabel;
        [SerializeField] private TextMeshProUGUI houseworkSkillLabel;

        [Header("Fatigue & Vital Bars")]
        [SerializeField] private Slider devFatigueSlider;
        [SerializeField] private TextMeshProUGUI devFatigueText;
        [SerializeField] private Slider heroineFatigueSlider;
        [SerializeField] private TextMeshProUGUI heroineFatigueText;

        [Header("Project Progress")]
        [SerializeField] private Slider projectProgressSlider;
        [SerializeField] private TextMeshProUGUI projectProgressText;

        [Header("Heroine Live Status")]
        [SerializeField] private TextMeshProUGUI heroineActivityLabel;

        [Header("Menu & Action Buttons")]
        [SerializeField] private Button tasksMenuButton;
        [SerializeField] private Button shopMenuButton;
        [SerializeField] private Button wardrobeMenuButton;
        [SerializeField] private Button saveLoadMenuButton;
        [SerializeField] private Button nextPhaseButton;

        [Header("Slide-Out Status Drawer")]
        [SerializeField] private RectTransform statusDrawerPanel;
        [SerializeField] private Button statusDrawerToggleButton;
        [SerializeField] private Button statusDrawerCloseButton;
        [SerializeField] private RectTransform statusDrawerArrowIcon;
        [SerializeField] private Button drawerSaveLoadButton;
        [SerializeField] private Button drawerWardrobeButton;
        [SerializeField] private float drawerClosedX = 0f;
        [SerializeField] private float drawerOpenX = -346f;

        private bool isDrawerOpen = false;
        private float drawerAnimT = 0f;
        private HeroineState lastHeroineState = (HeroineState)(-1);
        private string lastHeroineDesc = null;
        private bool lastHeroineIncident = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            WireButtons();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            RefreshAll();
        }

        private void WireButtons()
        {
            if (tasksMenuButton != null)
            {
                tasksMenuButton.onClick.RemoveAllListeners();
                tasksMenuButton.onClick.AddListener(() => UIManager.Instance?.OpenTaskSelection());
            }

            if (shopMenuButton != null)
            {
                shopMenuButton.onClick.RemoveAllListeners();
                shopMenuButton.onClick.AddListener(() => UIManager.Instance?.OpenShop());
            }

            if (wardrobeMenuButton != null)
            {
                wardrobeMenuButton.onClick.RemoveAllListeners();
                wardrobeMenuButton.onClick.AddListener(() => UIManager.Instance?.OpenProfileWardrobe());
            }

            if (saveLoadMenuButton != null)
            {
                saveLoadMenuButton.onClick.RemoveAllListeners();
                saveLoadMenuButton.onClick.AddListener(() => UIManager.Instance?.OpenSaveLoad());
            }

            if (nextPhaseButton != null)
            {
                nextPhaseButton.onClick.RemoveAllListeners();
                nextPhaseButton.onClick.AddListener(() => UIManager.Instance?.AdvancePhase());
            }

            if (statusDrawerToggleButton != null)
            {
                statusDrawerToggleButton.onClick.RemoveAllListeners();
                statusDrawerToggleButton.onClick.AddListener(ToggleStatusDrawer);
            }

            if (statusDrawerCloseButton != null)
            {
                statusDrawerCloseButton.onClick.RemoveAllListeners();
                statusDrawerCloseButton.onClick.AddListener(() => SetStatusDrawerOpen(false));
            }

            if (drawerSaveLoadButton != null)
            {
                drawerSaveLoadButton.onClick.RemoveAllListeners();
                drawerSaveLoadButton.onClick.AddListener(() =>
                {
                    SetStatusDrawerOpen(false);
                    UIManager.Instance?.OpenSaveLoad();
                });
            }

            if (drawerWardrobeButton != null)
            {
                drawerWardrobeButton.onClick.RemoveAllListeners();
                drawerWardrobeButton.onClick.AddListener(() =>
                {
                    SetStatusDrawerOpen(false);
                    UIManager.Instance?.OpenProfileWardrobe();
                });
            }
        }

        public void ToggleStatusDrawer() => SetStatusDrawerOpen(!isDrawerOpen);

        public void SetStatusDrawerOpen(bool open)
        {
            isDrawerOpen = open;
            if (statusDrawerArrowIcon != null)
            {
                statusDrawerArrowIcon.localScale = new Vector3(isDrawerOpen ? -1f : 1f, 1f, 1f);
            }
        }

        private void OnEnable()
        {
            EventBus.OnPhaseChanged += HandlePhaseChanged;
            EventBus.OnDayChanged += HandleDayChanged;
            EventBus.OnHourChanged += HandleHourChanged;
            EventBus.OnStatChanged += HandleStatChanged;
            EventBus.OnProjectProgressChanged += HandleProgressChanged;
            EventBus.OnFeatureUnlocksChanged += RefreshFeatureUnlocks;
        }

        private void OnDisable()
        {
            EventBus.OnPhaseChanged -= HandlePhaseChanged;
            EventBus.OnDayChanged -= HandleDayChanged;
            EventBus.OnHourChanged -= HandleHourChanged;
            EventBus.OnStatChanged -= HandleStatChanged;
            EventBus.OnProjectProgressChanged -= HandleProgressChanged;
            EventBus.OnFeatureUnlocksChanged -= RefreshFeatureUnlocks;
        }

        private void Update()
        {
            if (statusDrawerPanel != null)
            {
                float targetT = isDrawerOpen ? 1f : 0f;
                if (!Mathf.Approximately(drawerAnimT, targetT))
                {
                    drawerAnimT = Mathf.MoveTowards(drawerAnimT, targetT, UnityEngine.Time.unscaledDeltaTime * 6f);
                    float eased = Mathf.SmoothStep(0f, 1f, drawerAnimT);
                    var pos = statusDrawerPanel.anchoredPosition;
                    pos.x = Mathf.Lerp(drawerClosedX, drawerOpenX, eased);
                    statusDrawerPanel.anchoredPosition = pos;
                }
            }

            var heroine = HeroineController.Instance;
            if (heroine != null && heroineActivityLabel != null)
            {
                if (heroine.CurrentState != lastHeroineState ||
                    heroine.CurrentActivityDescription != lastHeroineDesc ||
                    heroine.HasActiveIncident != lastHeroineIncident)
                {
                    lastHeroineState = heroine.CurrentState;
                    lastHeroineDesc = heroine.CurrentActivityDescription;
                    lastHeroineIncident = heroine.HasActiveIncident;

                    string statusColor = lastHeroineIncident ? "#FF8A8A" : "#E8F0FF";
                    heroineActivityLabel.text = $"<color={statusColor}>{lastHeroineDesc}</color>";
                }
            }
        }

        public void RefreshAll()
        {
            var timeMgr = TimeManager.Instance;
            var statMgr = StatManager.Instance;
            var projMgr = ProjectManager.Instance;

            if (timeMgr != null)
            {
                HandleDayChanged(timeMgr.CurrentDay, timeMgr.DaysRemaining);
                HandlePhaseChanged(timeMgr.CurrentPhase, timeMgr.CurrentDay);
            }

            if (statMgr != null)
            {
                UpdateStatVisual(StatType.Money, statMgr.Money);
                UpdateStatVisual(StatType.PlayerFatigue, statMgr.PlayerFatigue);
                UpdateStatVisual(StatType.HeroineFatigue, statMgr.HeroineFatigue);
                UpdateStatVisual(StatType.Affection, statMgr.Affection);
                UpdateStatVisual(StatType.Trust, statMgr.Trust);
                UpdateStatVisual(StatType.HouseworkSkill, statMgr.HouseworkSkill);
            }

            if (projMgr != null)
            {
                HandleProgressChanged(projMgr.CurrentProgress, ProjectManager.TargetProgress);
            }

            RefreshFeatureUnlocks();
        }

        private void HandleDayChanged(int day, int daysRemaining)
        {
            var timeMgr = TimeManager.Instance;
            string timeStr = timeMgr != null ? timeMgr.FormattedTimeWithAmPm : "08:00 AM";
            if (dayLabel != null) dayLabel.text = $"DAY {day:D2}  •  {timeStr}";
            if (deadlineLabel != null) deadlineLabel.text = $"Deadline: {daysRemaining} days left";
            RefreshFeatureUnlocks();
        }

        private void HandleHourChanged(int hour, DayPhase phase)
        {
            var timeMgr = TimeManager.Instance;
            if (timeMgr != null && dayLabel != null)
            {
                dayLabel.text = $"DAY {timeMgr.CurrentDay:D2}  •  {timeMgr.FormattedTimeWithAmPm}";
            }
            RefreshFeatureUnlocks();
        }

        private void HandlePhaseChanged(DayPhase phase, int day)
        {
            if (phaseBadge != null)
            {
                phaseBadge.text = phase.ToString().ToUpper();
                phaseBadge.color = phase switch
                {
                    DayPhase.Morning => new Color(1.0f, 0.85f, 0.2f),
                    DayPhase.Work => new Color(0.3f, 0.8f, 1.0f),
                    DayPhase.Evening => new Color(1.0f, 0.5f, 0.8f),
                    DayPhase.Night => new Color(0.5f, 0.6f, 1.0f),
                    _ => Color.white
                };
            }
        }

        private void HandleStatChanged(StatType type, float oldVal, float newVal)
        {
            UpdateStatVisual(type, newVal);
            if (type == StatType.Money)
            {
                RefreshFeatureUnlocks();
            }
        }

        private void UpdateStatVisual(StatType type, float value)
        {
            switch (type)
            {
                case StatType.Money:
                    if (moneyLabel != null) moneyLabel.text = $"${Mathf.RoundToInt(value)}";
                    break;

                case StatType.PlayerFatigue:
                    if (devFatigueSlider != null) devFatigueSlider.value = value / 100f;
                    if (devFatigueText != null) devFatigueText.text = $"{value:F0}%";
                    break;

                case StatType.HeroineFatigue:
                    if (heroineFatigueSlider != null) heroineFatigueSlider.value = value / 100f;
                    if (heroineFatigueText != null) heroineFatigueText.text = $"{value:F0}%";
                    break;

                case StatType.Affection:
                    if (affectionLabel != null) affectionLabel.text = $"ความชอบ: {value:F0}";
                    break;

                case StatType.Trust:
                    if (trustLabel != null) trustLabel.text = $"ความไว้ใจ: {value:F0}";
                    break;

                case StatType.HouseworkSkill:
                    if (houseworkSkillLabel != null) houseworkSkillLabel.text = $"งานบ้าน: {value:F0}";
                    break;
            }
        }

        private void HandleProgressChanged(float current, float target)
        {
            if (projectProgressSlider != null) projectProgressSlider.value = current / target;
            if (projectProgressText != null) projectProgressText.text = $"{current:F1}% / {target:F0}%";
        }

        public void RefreshFeatureUnlocks()
        {
            var timeMgr = TimeManager.Instance;
            int day = timeMgr != null ? timeMgr.CurrentDay : 1;
            var prog = SaveManager.Instance?.Progression;
            bool isDay1LunchPending = HourlyActionManager.Instance != null && HourlyActionManager.Instance.IsDay1LunchShopPending;
            bool isDay4OutingLock = OutingManager.Instance != null && OutingManager.Instance.IsDay4MandatoryOutingActive();

            bool shopUnlocked = isDay1LunchPending
                || day >= 3
                || (prog != null && (prog.GetFlag("unlocked_shop") > 0 || prog.GetFlag("unlocked_convenience_shop") > 0));

            if (shopMenuButton != null)
                shopMenuButton.gameObject.SetActive(!isDay4OutingLock && shopUnlocked);
            if (tasksMenuButton != null)
                tasksMenuButton.gameObject.SetActive(!isDay1LunchPending && !isDay4OutingLock);
            // Wardrobe menu hidden for Demo build
            if (wardrobeMenuButton != null)
                wardrobeMenuButton.gameObject.SetActive(false);
            if (drawerWardrobeButton != null)
                drawerWardrobeButton.gameObject.SetActive(false);
            if (drawerSaveLoadButton != null)
                drawerSaveLoadButton.gameObject.SetActive(false);
            if (saveLoadMenuButton != null)
                saveLoadMenuButton.gameObject.SetActive(!isDay1LunchPending && !isDay4OutingLock);
            if (nextPhaseButton != null)
                nextPhaseButton.gameObject.SetActive(!isDay1LunchPending && !isDay4OutingLock);
        }
    }
}
