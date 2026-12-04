using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CC.Core;
using CC.Systems.Actions;
using CC.Systems.Project;
using CC.Systems.Stats;
using CC.Systems.Time;

namespace CC.UI
{
    public enum MapFilterMode
    {
        All,
        Errands,
        AllDayDates
    }

    /// <summary>
    /// CreatorOS Interactive City Map & Outing Panel.
    /// Displays all 1-hour Errands/Shops and All-Day Date spots as interactive pins on a city map,
    /// with time-of-day atmospheric tinting, a dynamic route line from the condo, and live cost/stat previews.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class OutingUI : MonoBehaviour
    {
        public static OutingUI Instance { get; private set; }

        [Header("Root & Containers")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform windowRect;
        [SerializeField] private Button backdropCloseButton;
        [SerializeField] private Button closeButton;

        [Header("Header Elements")]
        [SerializeField] private TextMeshProUGUI headerTitleText;
        [SerializeField] private TextMeshProUGUI timeStatusText;
        [SerializeField] private TextMeshProUGUI playerMoneyText;

        [Header("Map Filter Tabs")]
        [SerializeField] private Button tabAllButton;
        [SerializeField] private Button tabErrandsButton;
        [SerializeField] private Button tabDateButton;
        [SerializeField] private Image tabAllIndicator;
        [SerializeField] private Image tabErrandsIndicator;
        [SerializeField] private Image tabDateIndicator;

        [Header("City Map Viewport")]
        [SerializeField] private RectTransform mapViewport;
        [SerializeField] private Image mapBackgroundImage;
        [SerializeField] private RectTransform routeLineRect;
        [SerializeField] private Image routeLineImage;
        [SerializeField] private RectTransform homeMarkerRect;
        [SerializeField] private Transform pinsContainer;
        [SerializeField] private Vector2 homeNormalizedPosition = new Vector2(0.335f, 0.590f);

        // Legacy fallback container (if scene hasn't been rebuilt yet, pins fall back to this)
        [Header("Legacy Fallback")]
        [SerializeField] private Transform destinationContainer;

        [Header("Companion Mode (Errands Only)")]
        [SerializeField] private GameObject companionSelectorGroup;
        [SerializeField] private Button soloButton;
        [SerializeField] private Button duoButton;
        [SerializeField] private Image soloActiveIndicator;
        [SerializeField] private Image duoActiveIndicator;
        [SerializeField] private TextMeshProUGUI duoCostExtraText;

        [Header("Preview Section")]
        [SerializeField] private GameObject previewGroup;
        [SerializeField] private TextMeshProUGUI previewTitleText;
        [SerializeField] private TextMeshProUGUI previewAtmosphereText;
        [SerializeField] private TextMeshProUGUI previewCostText;
        [SerializeField] private TextMeshProUGUI previewStatRewardsText;
        [SerializeField] private Button departButton;
        [SerializeField] private TextMeshProUGUI departButtonText;

        [Header("Summary / Polaroid Result Modal")]
        [SerializeField] private GameObject summaryModalRoot;
        [SerializeField] private CanvasGroup summaryCanvasGroup;
        [SerializeField] private TextMeshProUGUI summaryTitleText;
        [SerializeField] private TextMeshProUGUI summarySpeechText;
        [SerializeField] private TextMeshProUGUI summaryStatsDeltaText;
        [SerializeField] private Button summaryOpenShopButton;
        [SerializeField] private Button summaryReturnHomeButton;

        [Header("Animation Settings")]
        [SerializeField] private float animationDuration = 0.2f;

        private class MapPinVisual
        {
            public OutingDestinationSO Destination;
            public RectTransform RootRect;
            public CanvasGroup Group;
            public Image BadgeBg;
            public Image PulseRing;
            public Outline BadgeOutline;
            public Button Button;
            public TextMeshProUGUI StatusChipText;
            public GameObject StatusChipRoot;
            public bool IsTutorialHighlighted;
        }

        private MapFilterMode currentFilter = MapFilterMode.All;
        private OutingDestinationSO selectedDestination = null;
        private bool isWithNavy = true;
        private OutingResult pendingResult = null;
        private Coroutine activeAnimCoroutine;
        private Vector3 initialScale = Vector3.one;
        private bool isOpen = false;

        private readonly Dictionary<OutingDestinationSO, MapPinVisual> spawnedPins = new Dictionary<OutingDestinationSO, MapPinVisual>();

        public bool IsShowingSummary => summaryModalRoot != null && summaryModalRoot.activeSelf;
        public bool IsOpen => isOpen;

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
            if (windowRect == null) windowRect = GetComponent<RectTransform>();
            if (windowRect != null) initialScale = windowRect.localScale;

            WireButtons();
            SetImmediateState(false);
            if (summaryModalRoot != null) summaryModalRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            WireButtons();
            if (!isOpen) SetImmediateState(false);
        }

        private void Update()
        {
            if (!isOpen || IsShowingSummary) return;

            float pulse = 0.5f + 0.5f * Mathf.Sin(UnityEngine.Time.unscaledTime * 4.5f);
            foreach (var kvp in spawnedPins)
            {
                var pin = kvp.Value;
                if (pin == null || pin.RootRect == null) continue;

                bool isSelected = kvp.Key == selectedDestination;
                bool shouldPulse = isSelected || pin.IsTutorialHighlighted;

                if (pin.PulseRing != null)
                {
                    pin.PulseRing.gameObject.SetActive(shouldPulse);
                    if (shouldPulse)
                    {
                        float s = Mathf.Lerp(1.05f, 1.38f, pulse);
                        pin.PulseRing.rectTransform.localScale = new Vector3(s, s, 1f);
                        var c = pin.PulseRing.color;
                        c.a = Mathf.Lerp(0.75f, 0.12f, pulse);
                        pin.PulseRing.color = c;
                    }
                }

                float targetScale = isSelected ? 1.16f : (pin.IsTutorialHighlighted ? Mathf.Lerp(1.02f, 1.12f, pulse) : 1f);
                pin.RootRect.localScale = Vector3.Lerp(pin.RootRect.localScale, Vector3.one * targetScale, UnityEngine.Time.unscaledDeltaTime * 14f);
            }
        }

        private void WireButtons()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }

            if (backdropCloseButton != null)
            {
                backdropCloseButton.onClick.RemoveAllListeners();
                backdropCloseButton.onClick.AddListener(Close);
            }

            if (tabAllButton != null)
            {
                tabAllButton.onClick.RemoveAllListeners();
                tabAllButton.onClick.AddListener(() => SwitchFilter(MapFilterMode.All));
            }

            if (tabErrandsButton != null)
            {
                tabErrandsButton.onClick.RemoveAllListeners();
                tabErrandsButton.onClick.AddListener(() => SwitchFilter(MapFilterMode.Errands));
            }

            if (tabDateButton != null)
            {
                tabDateButton.onClick.RemoveAllListeners();
                tabDateButton.onClick.AddListener(() => SwitchFilter(MapFilterMode.AllDayDates));
            }

            if (soloButton != null)
            {
                soloButton.onClick.RemoveAllListeners();
                soloButton.onClick.AddListener(() => SetCompanionMode(false));
            }

            if (duoButton != null)
            {
                duoButton.onClick.RemoveAllListeners();
                duoButton.onClick.AddListener(() => SetCompanionMode(true));
            }

            if (departButton != null)
            {
                departButton.onClick.RemoveAllListeners();
                departButton.onClick.AddListener(OnDepartClicked);
            }

            if (summaryReturnHomeButton != null)
            {
                summaryReturnHomeButton.onClick.RemoveAllListeners();
                summaryReturnHomeButton.onClick.AddListener(() => CloseSummaryAndFinish());
            }

            if (summaryOpenShopButton != null)
            {
                summaryOpenShopButton.onClick.RemoveAllListeners();
                summaryOpenShopButton.onClick.AddListener(OnOpenShopFromSummary);
            }
        }

        private bool IsAllDayDateUnlocked()
        {
            return OutingManager.Instance != null && OutingManager.Instance.IsAllDayDateUnlocked();
        }

        public void OpenCityMap()
        {
            currentFilter = IsAllDayDateUnlocked() ? MapFilterMode.All : MapFilterMode.Errands;
            selectedDestination = null;
            Open(OutingType.Errand);
        }

        public void OpenErrandsMenu()
        {
            bool isDay1Lunch = HourlyActionManager.Instance != null && HourlyActionManager.Instance.IsDay1LunchShopPending;
            currentFilter = (!IsAllDayDateUnlocked() || isDay1Lunch) ? MapFilterMode.Errands : MapFilterMode.All;
            selectedDestination = null;
            Open(OutingType.Errand);
        }

        public void OpenAllDayDateMenu()
        {
            if (!IsAllDayDateUnlocked())
            {
                OpenErrandsMenu();
                return;
            }

            bool isDay4Mandatory = OutingManager.Instance != null && OutingManager.Instance.IsDay4MandatoryOutingActive();
            currentFilter = isDay4Mandatory ? MapFilterMode.AllDayDates : MapFilterMode.All;
            selectedDestination = null;
            Open(OutingType.AllDayDate);
        }

        public void Open() => Open(OutingType.Errand);

        private void Open(OutingType preferredInitialType)
        {
            isOpen = true;
            HUDController.Instance?.SetStatusDrawerOpen(false);
            if (summaryModalRoot != null) summaryModalRoot.SetActive(false);
            if (windowRect != null)
            {
                windowRect.gameObject.SetActive(true);
                windowRect.localScale = initialScale;
            }

            gameObject.SetActive(true);
            if (panelRoot != null) panelRoot.SetActive(true);

            ApplyTimeOfDayMapTint();
            PositionHomeMarker();
            SwitchFilter(currentFilter, preferredInitialType);

            if (activeAnimCoroutine != null) StopCoroutine(activeAnimCoroutine);
            activeAnimCoroutine = StartCoroutine(AnimatePanel(true));
        }

        public void Close() => Close(false);

        public void Close(bool force)
        {
            if (!force && IsShowingSummary) return;
            bool isDay1Lunch = HourlyActionManager.Instance != null && HourlyActionManager.Instance.IsDay1LunchShopPending;
            if (!force && isDay1Lunch) return;

            isOpen = false;
            if (activeAnimCoroutine != null) StopCoroutine(activeAnimCoroutine);
            activeAnimCoroutine = StartCoroutine(AnimatePanel(false));
        }

        private void SetImmediateState(bool visible)
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = visible ? 1f : 0f;
                canvasGroup.blocksRaycasts = visible;
                canvasGroup.interactable = visible;
            }
        }

        private IEnumerator AnimatePanel(bool show)
        {
            float elapsed = 0f;
            float startAlpha = canvasGroup != null ? canvasGroup.alpha : (show ? 0f : 1f);
            float targetAlpha = show ? 1f : 0f;

            Vector3 startScale = show ? initialScale * 0.94f : initialScale;
            Vector3 targetScale = show ? initialScale : initialScale * 0.94f;

            if (show && canvasGroup != null)
            {
                canvasGroup.blocksRaycasts = true;
                canvasGroup.interactable = true;
            }

            while (elapsed < animationDuration)
            {
                elapsed += UnityEngine.Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / animationDuration);
                float ease = 1f - Mathf.Pow(1f - t, 3);

                if (canvasGroup != null) canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, ease);
                if (windowRect != null) windowRect.localScale = Vector3.Lerp(startScale, targetScale, ease);
                yield return null;
            }

            if (canvasGroup != null) canvasGroup.alpha = targetAlpha;
            if (windowRect != null) windowRect.localScale = targetScale;

            if (!show && canvasGroup != null)
            {
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
            }

            if (show)
            {
                UpdateRouteLine();
            }
        }

        // Legacy compatibility wrapper
        public void SwitchMode(OutingType mode)
        {
            SwitchFilter(mode == OutingType.AllDayDate ? MapFilterMode.AllDayDates : MapFilterMode.Errands, mode);
        }

        public void SwitchFilter(MapFilterMode filter, OutingType preferredType = OutingType.Errand)
        {
            bool dateUnlocked = IsAllDayDateUnlocked();
            bool isDay1Lunch = HourlyActionManager.Instance != null && HourlyActionManager.Instance.IsDay1LunchShopPending;
            bool isDay4Mandatory = OutingManager.Instance != null && OutingManager.Instance.IsDay4MandatoryOutingActive();

            if (!dateUnlocked)
            {
                filter = MapFilterMode.Errands;
                preferredType = OutingType.Errand;
            }

            if (isDay1Lunch)
            {
                filter = MapFilterMode.Errands;
                preferredType = OutingType.Errand;
                isWithNavy = false;
            }
            else if (isDay4Mandatory)
            {
                filter = MapFilterMode.AllDayDates;
                preferredType = OutingType.AllDayDate;
            }

            currentFilter = filter;
            UpdateFilterTabVisuals();
            PopulateMapPins(preferredType);
            RefreshHeader();
            RefreshPreview();
            UpdateRouteLine();
        }

        private void UpdateFilterTabVisuals()
        {
            bool dateUnlocked = IsAllDayDateUnlocked();
            bool isDay1Lunch = HourlyActionManager.Instance != null && HourlyActionManager.Instance.IsDay1LunchShopPending;
            bool isDay4Mandatory = OutingManager.Instance != null && OutingManager.Instance.IsDay4MandatoryOutingActive();

            if (tabAllButton != null) tabAllButton.gameObject.SetActive(dateUnlocked && !isDay1Lunch && !isDay4Mandatory);
            if (tabErrandsButton != null) tabErrandsButton.gameObject.SetActive(!isDay4Mandatory);
            if (tabDateButton != null) tabDateButton.gameObject.SetActive(dateUnlocked && !isDay1Lunch);
            if (closeButton != null) closeButton.gameObject.SetActive(!isDay1Lunch);
            if (backdropCloseButton != null) backdropCloseButton.interactable = !isDay1Lunch;

            if (tabAllIndicator != null)
            {
                tabAllIndicator.color = (currentFilter == MapFilterMode.All)
                    ? new Color(0.24f, 0.58f, 0.72f, 0.96f)
                    : new Color(0.15f, 0.18f, 0.25f, 0.72f);
            }
            if (tabErrandsIndicator != null)
            {
                tabErrandsIndicator.color = (currentFilter == MapFilterMode.Errands)
                    ? new Color(0.28f, 0.45f, 0.85f, 0.96f)
                    : new Color(0.15f, 0.18f, 0.25f, 0.72f);
            }
            if (tabDateIndicator != null)
            {
                tabDateIndicator.color = (currentFilter == MapFilterMode.AllDayDates)
                    ? new Color(0.85f, 0.32f, 0.55f, 0.96f)
                    : new Color(0.15f, 0.18f, 0.25f, 0.72f);
            }
        }

        private void SetCompanionMode(bool withNavy)
        {
            isWithNavy = withNavy;
            if (soloActiveIndicator != null)
            {
                soloActiveIndicator.color = !withNavy
                    ? new Color(0.22f, 0.65f, 0.88f, 0.95f)
                    : new Color(0.16f, 0.18f, 0.25f, 0.65f);
            }
            if (duoActiveIndicator != null)
            {
                duoActiveIndicator.color = withNavy
                    ? new Color(0.88f, 0.32f, 0.55f, 0.95f)
                    : new Color(0.16f, 0.18f, 0.25f, 0.65f);
            }
            RefreshPreview();
        }

        private void ApplyTimeOfDayMapTint()
        {
            if (mapBackgroundImage == null) return;

            var timeMgr = TimeManager.Instance;
            if (timeMgr == null)
            {
                mapBackgroundImage.color = Color.white;
                return;
            }

            mapBackgroundImage.color = timeMgr.CurrentPhase switch
            {
                DayPhase.Morning => new Color(1.00f, 0.99f, 0.96f, 1f),
                DayPhase.Work => new Color(0.98f, 0.96f, 0.92f, 1f),
                DayPhase.Evening => new Color(0.95f, 0.78f, 0.68f, 1f),
                DayPhase.Night => new Color(0.55f, 0.62f, 0.80f, 1f),
                _ => Color.white
            };
        }

        private void PositionHomeMarker()
        {
            if (homeMarkerRect == null) return;
            homeMarkerRect.anchorMin = homeNormalizedPosition;
            homeMarkerRect.anchorMax = homeNormalizedPosition;
            homeMarkerRect.pivot = new Vector2(0.5f, 0.5f);
            homeMarkerRect.anchoredPosition = Vector2.zero;
        }

        private void RefreshHeader()
        {
            var timeMgr = TimeManager.Instance;
            var statMgr = StatManager.Instance;

            if (headerTitleText != null)
            {
                headerTitleText.text = currentFilter switch
                {
                    MapFilterMode.Errands => "แผนที่เมือง — ร้านค้า & ทำธุระ (1 ชม.)",
                    MapFilterMode.AllDayDates => "แผนที่เมือง — สถานที่เที่ยวเต็มวัน",
                    _ => "แผนที่เมือง — เลือกจุดหมายที่อยากไป"
                };
            }

            if (timeStatusText != null && timeMgr != null)
            {
                bool isDateSelected = selectedDestination != null && selectedDestination.outingType == OutingType.AllDayDate;
                if (isDateSelected || currentFilter == MapFilterMode.AllDayDates)
                {
                    bool canDate = timeMgr.CurrentHour < 10;
                    timeStatusText.text = canDate
                        ? $"<color=#4ECCA3>{timeMgr.FormattedTimeWithAmPm} (ทันเวลาชวนเที่ยว! ข้ามไป 19:00 น.)</color>"
                        : $"<color=#FF6B6B>{timeMgr.FormattedTimeWithAmPm} (เลย 10:00 น. แล้ว — ไปร้านค้าได้ปกติ)</color>";
                }
                else
                {
                    timeStatusText.text = IsAllDayDateUnlocked()
                        ? $"เวลาปัจจุบัน: {timeMgr.FormattedTimeWithAmPm} (ร้านค้าใช้ 1 ชม. | เที่ยวเต็มวันก่อน 10:00 น.)"
                        : $"เวลาปัจจุบัน: {timeMgr.FormattedTimeWithAmPm} (ใช้เวลาเดินทางไป-กลับ 1 ชั่วโมง)";
                }
            }

            if (playerMoneyText != null && statMgr != null)
            {
                playerMoneyText.text = $"เงินกองกลาง: ${statMgr.Money:N0}";
            }

            SetCompanionMode(isWithNavy);
        }

        private List<OutingDestinationSO> GetFilteredDestinations()
        {
            var mgr = OutingManager.Instance;
            var result = new List<OutingDestinationSO>();
            if (mgr == null) return result;

            if (mgr.Destinations.Count == 0) mgr.ReloadAllDestinations();

            foreach (var dest in mgr.Destinations)
            {
                if (dest == null) continue;
                if (currentFilter == MapFilterMode.Errands && dest.outingType != OutingType.Errand) continue;
                if (currentFilter == MapFilterMode.AllDayDates && dest.outingType != OutingType.AllDayDate) continue;
                result.Add(dest);
            }
            return result;
        }

        private void PopulateMapPins(OutingType preferredType)
        {
            Transform targetContainer = pinsContainer != null ? pinsContainer : destinationContainer;
            if (targetContainer == null) return;

            spawnedPins.Clear();
            foreach (Transform child in targetContainer)
            {
                Destroy(child.gameObject);
            }

            var list = GetFilteredDestinations();
            bool isDay1Lunch = HourlyActionManager.Instance != null && HourlyActionManager.Instance.IsDay1LunchShopPending;
            bool isDay4Mandatory = OutingManager.Instance != null && OutingManager.Instance.IsDay4MandatoryOutingActive();

            OutingDestinationSO fallbackFirst = null;
            OutingDestinationSO preferredFirst = null;

            for (int i = 0; i < list.Count; i++)
            {
                var dest = list[i];
                if (dest == null) continue;

                var pin = CreateMapPin(dest, targetContainer, isDay1Lunch, isDay4Mandatory);
                spawnedPins[dest] = pin;

                if (fallbackFirst == null) fallbackFirst = dest;
                if (isDay1Lunch && dest.destinationId == "errand_convenience")
                {
                    preferredFirst = dest;
                }
                else if (preferredFirst == null && dest.outingType == preferredType)
                {
                    preferredFirst = dest;
                }
            }

            if (selectedDestination == null || !spawnedPins.ContainsKey(selectedDestination))
            {
                selectedDestination = preferredFirst ?? fallbackFirst;
            }

            UpdatePinSelectionVisuals();
        }

        private MapPinVisual CreateMapPin(OutingDestinationSO dest, Transform parent, bool isDay1Lunch, bool isDay4Mandatory)
        {
            bool isDate = dest.outingType == OutingType.AllDayDate;
            Color accent = GetPinAccentColor(dest);
            Vector2 mapPos = GetNormalizedMapPosition(dest);
            string label = GetShortPinLabel(dest);
            string emoji = GetPinEmoji(dest);

            bool isAvailable = true;
            string statusTag = string.Empty;
            var mgr = OutingManager.Instance;
            if (mgr != null)
            {
                if (isDate)
                {
                    if (!mgr.CanGoOnAllDayDate(out _))
                    {
                        isAvailable = false;
                        statusTag = TimeManager.Instance != null && TimeManager.Instance.CurrentHour >= 10
                            ? "เลย 10:00"
                            : "พักผ่อน";
                    }
                    else
                    {
                        statusTag = dest.baseCost > 0 ? $"${dest.baseCost}" : "เต็มวัน";
                    }
                }
                else
                {
                    if (!mgr.CanGoOnErrand(false, out _))
                    {
                        isAvailable = false;
                        statusTag = "ปิดแล้ว";
                    }
                    else
                    {
                        statusTag = "1 ชม.";
                    }
                }
            }

            bool isLockedByDay1 = isDay1Lunch && dest.destinationId != "errand_convenience";
            bool isLockedByDay4 = isDay4Mandatory && !isDate;
            bool isPinLocked = isLockedByDay1 || isLockedByDay4;
            bool isTutorialHighlight = (isDay1Lunch && dest.destinationId == "errand_convenience") ||
                                       (isDay4Mandatory && isDate && isAvailable);

            // Pin Root positioned via normalized anchor inside mapViewport
            var rootGO = new GameObject($"Pin_{dest.destinationId}", typeof(RectTransform), typeof(CanvasGroup));
            rootGO.transform.SetParent(parent, false);

            var rootRT = rootGO.GetComponent<RectTransform>();
            rootRT.anchorMin = mapPos;
            rootRT.anchorMax = mapPos;
            rootRT.pivot = new Vector2(0.5f, 0.5f);
            rootRT.anchoredPosition = Vector2.zero;
            rootRT.sizeDelta = new Vector2(116f, 84f);

            var pinCG = rootGO.GetComponent<CanvasGroup>();
            pinCG.alpha = isPinLocked ? 0.30f : (isAvailable ? 1f : 0.62f);
            pinCG.interactable = !isPinLocked;
            pinCG.blocksRaycasts = !isPinLocked;

            // Pulse Ring behind pin badge
            var pulseGO = new GameObject("PulseRing", typeof(RectTransform), typeof(Image));
            pulseGO.transform.SetParent(rootGO.transform, false);
            var pulseRT = pulseGO.GetComponent<RectTransform>();
            pulseRT.anchorMin = new Vector2(0.5f, 0.64f);
            pulseRT.anchorMax = new Vector2(0.5f, 0.64f);
            pulseRT.pivot = new Vector2(0.5f, 0.5f);
            pulseRT.sizeDelta = new Vector2(54f, 54f);
            var pulseImg = pulseGO.GetComponent<Image>();
            pulseImg.color = new Color(accent.r, accent.g, accent.b, 0.55f);
            pulseImg.raycastTarget = false;
            pulseGO.SetActive(false);

            // Main Pin Button Badge
            var badgeGO = new GameObject("Badge", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            badgeGO.transform.SetParent(rootGO.transform, false);
            var badgeRT = badgeGO.GetComponent<RectTransform>();
            badgeRT.anchorMin = new Vector2(0.5f, 0.64f);
            badgeRT.anchorMax = new Vector2(0.5f, 0.64f);
            badgeRT.pivot = new Vector2(0.5f, 0.5f);
            badgeRT.sizeDelta = new Vector2(46f, 46f);

            var badgeImg = badgeGO.GetComponent<Image>();
            badgeImg.color = isAvailable ? accent : new Color(0.28f, 0.30f, 0.38f, 0.95f);
            badgeImg.raycastTarget = true;

            var badgeOutline = badgeGO.GetComponent<Outline>();
            badgeOutline.effectColor = Color.white;
            badgeOutline.effectDistance = new Vector2(2f, -2f);

            var btn = badgeGO.GetComponent<Button>();
            btn.targetGraphic = badgeImg;
            var btnColors = btn.colors;
            btnColors.normalColor = Color.white;
            btnColors.highlightedColor = new Color(1.12f, 1.12f, 1.18f, 1f);
            btnColors.pressedColor = new Color(0.88f, 0.88f, 0.92f, 1f);
            btn.colors = btnColors;

            var capturedDest = dest;
            btn.onClick.AddListener(() => SelectDestination(capturedDest));

            // Icon or Emoji inside Badge
            if (dest.mapPinIcon != null)
            {
                var iconGO = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconGO.transform.SetParent(badgeGO.transform, false);
                var iconRT = iconGO.GetComponent<RectTransform>();
                iconRT.anchorMin = new Vector2(0.15f, 0.15f);
                iconRT.anchorMax = new Vector2(0.85f, 0.85f);
                iconRT.offsetMin = Vector2.zero;
                iconRT.offsetMax = Vector2.zero;
                var iconImg = iconGO.GetComponent<Image>();
                iconImg.sprite = dest.mapPinIcon;
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
            }
            else
            {
                var emojiGO = new GameObject("Emoji", typeof(RectTransform), typeof(TextMeshProUGUI));
                emojiGO.transform.SetParent(badgeGO.transform, false);
                var emojiRT = emojiGO.GetComponent<RectTransform>();
                emojiRT.anchorMin = Vector2.zero;
                emojiRT.anchorMax = Vector2.one;
                emojiRT.offsetMin = Vector2.zero;
                emojiRT.offsetMax = Vector2.zero;
                var emojiTmp = emojiGO.GetComponent<TextMeshProUGUI>();
                if (headerTitleText != null && headerTitleText.font != null) emojiTmp.font = headerTitleText.font;
                emojiTmp.text = emoji;
                emojiTmp.fontSize = 21f;
                emojiTmp.alignment = TextAlignmentOptions.Center;
                emojiTmp.color = Color.white;
                emojiTmp.raycastTarget = false;
            }

            // Label Pill underneath Badge
            var labelBgGO = new GameObject("LabelPill", typeof(RectTransform), typeof(Image), typeof(Button));
            labelBgGO.transform.SetParent(rootGO.transform, false);
            var labelBgRT = labelBgGO.GetComponent<RectTransform>();
            labelBgRT.anchorMin = new Vector2(0.5f, 0.18f);
            labelBgRT.anchorMax = new Vector2(0.5f, 0.18f);
            labelBgRT.pivot = new Vector2(0.5f, 0.5f);
            labelBgRT.sizeDelta = new Vector2(114f, 24f);

            var labelBgImg = labelBgGO.GetComponent<Image>();
            labelBgImg.color = new Color(0.08f, 0.10f, 0.17f, 0.90f);
            labelBgImg.raycastTarget = true;

            var labelBtn = labelBgGO.GetComponent<Button>();
            labelBtn.targetGraphic = labelBgImg;
            labelBtn.onClick.AddListener(() => SelectDestination(capturedDest));

            var labelTextGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelTextGO.transform.SetParent(labelBgGO.transform, false);
            var labelRT = labelTextGO.GetComponent<RectTransform>();
            labelRT.anchorMin = Vector2.zero;
            labelRT.anchorMax = Vector2.one;
            labelRT.offsetMin = new Vector2(4f, 1f);
            labelRT.offsetMax = new Vector2(-4f, -1f);
            var labelTmp = labelTextGO.GetComponent<TextMeshProUGUI>();
            if (headerTitleText != null && headerTitleText.font != null) labelTmp.font = headerTitleText.font;
            labelTmp.text = label;
            labelTmp.fontSize = 11.5f;
            labelTmp.fontStyle = FontStyles.Bold;
            labelTmp.alignment = TextAlignmentOptions.Center;
            labelTmp.color = Color.white;
            labelTmp.enableAutoSizing = true;
            labelTmp.fontSizeMin = 9f;
            labelTmp.fontSizeMax = 12f;
            labelTmp.raycastTarget = false;

            // Small Status/Cost Chip at top-right of Badge
            var chipGO = new GameObject("StatusChip", typeof(RectTransform), typeof(Image));
            chipGO.transform.SetParent(rootGO.transform, false);
            var chipRT = chipGO.GetComponent<RectTransform>();
            chipRT.anchorMin = new Vector2(0.5f, 0.92f);
            chipRT.anchorMax = new Vector2(0.5f, 0.92f);
            chipRT.pivot = new Vector2(0.5f, 0.5f);
            chipRT.anchoredPosition = new Vector2(26f, -2f);
            chipRT.sizeDelta = new Vector2(54f, 18f);

            var chipImg = chipGO.GetComponent<Image>();
            chipImg.color = isAvailable
                ? (isDate ? new Color(0.88f, 0.30f, 0.52f, 0.95f) : new Color(0.16f, 0.60f, 0.45f, 0.95f))
                : new Color(0.35f, 0.20f, 0.24f, 0.95f);
            chipImg.raycastTarget = false;

            var chipTextGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            chipTextGO.transform.SetParent(chipGO.transform, false);
            var chipTextRT = chipTextGO.GetComponent<RectTransform>();
            chipTextRT.anchorMin = Vector2.zero;
            chipTextRT.anchorMax = Vector2.one;
            chipTextRT.offsetMin = new Vector2(2f, 0f);
            chipTextRT.offsetMax = new Vector2(-2f, 0f);
            var chipTmp = chipTextGO.GetComponent<TextMeshProUGUI>();
            if (headerTitleText != null && headerTitleText.font != null) chipTmp.font = headerTitleText.font;
            chipTmp.text = statusTag;
            chipTmp.fontSize = 9.5f;
            chipTmp.fontStyle = FontStyles.Bold;
            chipTmp.alignment = TextAlignmentOptions.Center;
            chipTmp.color = Color.white;
            chipTmp.raycastTarget = false;
            chipGO.SetActive(!string.IsNullOrEmpty(statusTag));

            return new MapPinVisual
            {
                Destination = dest,
                RootRect = rootRT,
                Group = pinCG,
                BadgeBg = badgeImg,
                PulseRing = pulseImg,
                BadgeOutline = badgeOutline,
                Button = btn,
                StatusChipText = chipTmp,
                StatusChipRoot = chipGO,
                IsTutorialHighlighted = isTutorialHighlight
            };
        }

        private void SelectDestination(OutingDestinationSO dest)
        {
            selectedDestination = dest;
            UpdatePinSelectionVisuals();
            RefreshHeader();
            RefreshPreview();
            UpdateRouteLine();
        }

        private void UpdatePinSelectionVisuals()
        {
            foreach (var kvp in spawnedPins)
            {
                var dest = kvp.Key;
                var pin = kvp.Value;
                if (pin == null || pin.BadgeOutline == null) continue;

                bool isSelected = dest == selectedDestination;
                pin.BadgeOutline.effectColor = isSelected ? new Color(1f, 0.90f, 0.40f, 1f) : new Color(1f, 1f, 1f, 0.85f);
                pin.BadgeOutline.effectDistance = isSelected ? new Vector2(3f, -3f) : new Vector2(1.8f, -1.8f);

                if (isSelected && pin.RootRect != null)
                {
                    pin.RootRect.SetAsLastSibling();
                }
            }
        }

        private void UpdateRouteLine()
        {
            if (routeLineRect == null || mapViewport == null) return;

            if (selectedDestination == null)
            {
                routeLineRect.gameObject.SetActive(false);
                return;
            }

            Vector2 size = mapViewport.rect.size;
            if (size.x <= 1f || size.y <= 1f)
            {
                routeLineRect.gameObject.SetActive(false);
                return;
            }

            Vector2 startLocal = new Vector2(
                (homeNormalizedPosition.x - 0.5f) * size.x,
                (homeNormalizedPosition.y - 0.5f) * size.y
            );

            Vector2 destNorm = GetNormalizedMapPosition(selectedDestination);
            Vector2 endLocal = new Vector2(
                (destNorm.x - 0.5f) * size.x,
                (destNorm.y - 0.5f) * size.y
            );

            Vector2 delta = endLocal - startLocal;
            float distance = delta.magnitude;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

            routeLineRect.gameObject.SetActive(true);
            routeLineRect.anchorMin = new Vector2(0.5f, 0.5f);
            routeLineRect.anchorMax = new Vector2(0.5f, 0.5f);
            routeLineRect.pivot = new Vector2(0f, 0.5f);
            routeLineRect.anchoredPosition = startLocal;
            routeLineRect.sizeDelta = new Vector2(distance, 4f);
            routeLineRect.localRotation = Quaternion.Euler(0f, 0f, angle);

            if (routeLineImage != null)
            {
                Color accent = GetPinAccentColor(selectedDestination);
                routeLineImage.color = new Color(accent.r, accent.g, accent.b, 0.82f);
            }
        }

        private void RefreshPreview()
        {
            if (selectedDestination == null)
            {
                if (previewGroup != null) previewGroup.SetActive(false);
                if (companionSelectorGroup != null) companionSelectorGroup.SetActive(false);
                return;
            }

            bool isDate = selectedDestination.outingType == OutingType.AllDayDate;
            bool isDay1Lunch = HourlyActionManager.Instance != null && HourlyActionManager.Instance.IsDay1LunchShopPending;

            if (companionSelectorGroup != null)
            {
                companionSelectorGroup.SetActive(!isDate && !isDay1Lunch);
            }

            if (previewGroup != null) previewGroup.SetActive(true);
            if (previewTitleText != null)
            {
                string typeTag = isDate ? "<size=12><color=#FF8FB8>[เที่ยวเต็มวัน]</color></size>" : "<size=12><color=#6BD4FF>[ร้านค้า 1 ชม.]</color></size>";
                previewTitleText.text = $"{selectedDestination.destinationName}\n{typeTag}";
            }
            if (previewAtmosphereText != null)
            {
                previewAtmosphereText.text = $"<i>\"{selectedDestination.atmosphereText}\"</i>";
            }

            if (duoCostExtraText != null)
            {
                duoCostExtraText.text = $"(+${selectedDestination.companionExtraCost} ค่าเดินทาง/ขนมรองท้อง)";
            }
            else if (duoButton != null)
            {
                var duoTmp = duoButton.GetComponentInChildren<TMP_Text>();
                if (duoTmp != null)
                {
                    duoTmp.text = $"ชวนเนวี่ (+${selectedDestination.companionExtraCost})";
                }
            }

            int totalCost = selectedDestination.baseCost;
            if (!isDate && isWithNavy)
            {
                totalCost += selectedDestination.companionExtraCost;
            }

            var statMgr = StatManager.Instance;
            bool hasEnoughMoney = statMgr == null || statMgr.Money >= totalCost;

            if (previewCostText != null)
            {
                string costColor = hasEnoughMoney ? "#4ECCA3" : "#FF6B6B";
                previewCostText.text = totalCost > 0
                    ? $"ค่าใช้จ่าย: <color={costColor}><b>${totalCost:N0}</b></color> (เงินที่มี: ${statMgr?.Money:N0})"
                    : "<color=#4ECCA3><b>ฟรี</b> (จ่ายเฉพาะค่าสินค้าที่ซื้อ)</color>";
            }

            if (previewStatRewardsText != null)
            {
                if (isDate)
                {
                    string affText = selectedDestination.affectionReward > 0 ? $"+{selectedDestination.affectionReward}" : "+25 ~ +35";
                    string trustText = selectedDestination.trustReward > 0 ? $"+{selectedDestination.trustReward}" : "+15 ~ +25";
                    float fatiguePct = Mathf.Round((selectedDestination.fatigueMultiplier > 0f ? selectedDestination.fatigueMultiplier : 0.5f) * 100f);
                    string insightLine = selectedDestination.artInsightBonus > 0f
                        ? $"\n<b>แรงบันดาลใจโปรเจกต์:</b> +{selectedDestination.artInsightBonus:F1}% Progress"
                        : string.Empty;

                    previewStatRewardsText.text =
                        $"<b>Affection:</b> {affText}   <b>Trust:</b> {trustText}\n" +
                        $"<b>ฟื้นฟูสภาพจิตใจ:</b> Fatigue ทั้งคู่ลดลง <b>-{fatiguePct:F0}%</b>\n" +
                        $"<b>เวลา:</b> ข้ามไปถึง <b>19:00 น.</b> (ช่วงค่ำ){insightLine}";
                }
                else if (isWithNavy)
                {
                    int aff = selectedDestination.affectionReward > 0 ? selectedDestination.affectionReward : 6;
                    int tr = selectedDestination.trustReward > 0 ? selectedDestination.trustReward : 5;
                    float hFat = selectedDestination.heroineFatigueDelta != 0f ? selectedDestination.heroineFatigueDelta : -10f;
                    float dFat = selectedDestination.devFatigueDelta != 0f ? selectedDestination.devFatigueDelta : -3f;

                    previewStatRewardsText.text =
                        $"<b>Affection:</b> +{aff}   <b>Trust:</b> +{tr}\n" +
                        $"<b>Heroine Fatigue:</b> {hFat:F0}   <b>Player Fatigue:</b> {dFat:F0}\n" +
                        $"ชวนเนวี่ออกมาเปลี่ยนบรรยากาศด้วยกัน";
                }
                else
                {
                    float dFat = selectedDestination.devFatigueDelta != 0f ? selectedDestination.devFatigueDelta : -5f;
                    previewStatRewardsText.text =
                        $"<b>Player Fatigue:</b> {dFat:F0} (เดินเปลี่ยนบรรยากาศ)\n" +
                        $"เนวี่พักผ่อน/ทำกิจกรรมในห้องตามปกติ";
                }
            }

            if (departButton != null)
            {
                var mgr = OutingManager.Instance;
                string reason = string.Empty;
                bool canProceed = true;

                if (!hasEnoughMoney)
                {
                    canProceed = false;
                    reason = "เงินไม่พอ";
                }
                else if (isDate)
                {
                    canProceed = mgr != null && mgr.CanGoOnAllDayDate(out reason);
                }
                else
                {
                    canProceed = mgr != null && mgr.CanGoOnErrand(isWithNavy, out reason);
                }

                departButton.interactable = canProceed;
                if (departButtonText != null)
                {
                    departButtonText.text = canProceed
                        ? (isDate ? "ออกไปเที่ยวด้วยกัน!" : "ออกเดินทางไปร้านนี้")
                        : reason;
                }
            }
        }

        private void OnDepartClicked()
        {
            if (selectedDestination == null) return;

            // Day 1 Lunch Tutorial: go from City Map straight into ConvenienceStore so time only advances once (12:00 -> 13:00) on purchase
            bool isDay1Lunch = HourlyActionManager.Instance != null && HourlyActionManager.Instance.IsDay1LunchShopPending;
            if (isDay1Lunch)
            {
                Close(true);
                var shop = ShopUI.Instance ?? UIManager.Instance?.Shop ?? FindAnyObjectByType<ShopUI>(FindObjectsInactive.Include);
                if (shop != null)
                {
                    shop.OpenStore(StoreType.ConvenienceStore);
                }
                else
                {
                    HourlyActionManager.Instance?.CompleteDay1LunchShopping();
                }
                return;
            }

            var mgr = OutingManager.Instance;
            if (mgr == null) return;

            if (selectedDestination.outingType == OutingType.AllDayDate)
            {
                mgr.ExecuteAllDayDate(selectedDestination, HandleOutingCompleted);
            }
            else
            {
                mgr.ExecuteErrand(selectedDestination, isWithNavy, HandleOutingCompleted);
            }
        }

        private void HandleOutingCompleted(OutingResult result)
        {
            pendingResult = null;
            if (summaryModalRoot != null) summaryModalRoot.SetActive(false);
            if (windowRect != null) windowRect.gameObject.SetActive(true);

            bool hasStore = result != null
                && !result.IsAllDayDate
                && result.Destination != null
                && result.Destination.associatedStore != StoreType.All;

            if (hasStore)
            {
                var store = result.Destination.associatedStore;
                Close(true);

                var shop = ShopUI.Instance ?? UIManager.Instance?.Shop ?? FindAnyObjectByType<ShopUI>(FindObjectsInactive.Include);
                if (shop != null)
                {
                    shop.OpenStore(store);
                }
                else
                {
                    Debug.LogWarning("[OutingUI] ShopUI not found in scene!");
                    OutingManager.Instance?.CompletePendingPostOutingFlow();
                }
            }
            else
            {
                Close(true);
                OutingManager.Instance?.CompletePendingPostOutingFlow();
            }
        }

        private void ShowSummaryModal(OutingResult result)
        {
            pendingResult = result;
            if (summaryModalRoot == null) return;

            if (windowRect != null) windowRect.gameObject.SetActive(false);

            summaryModalRoot.SetActive(true);
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.blocksRaycasts = true;
                canvasGroup.interactable = true;
            }

            if (summaryTitleText != null) summaryTitleText.text = result.HighlightTitle;

            if (summarySpeechText != null)
            {
                summarySpeechText.text = string.IsNullOrEmpty(result.NavyReactionSpeech)
                    ? $"<i>\"{result.HighlightDescription}\"</i>"
                    : $"<b>เนวี่:</b>\n\"{result.NavyReactionSpeech}\"";
            }

            if (summaryStatsDeltaText != null)
            {
                string deltaStr = string.Empty;
                if (result.CostPaid > 0) deltaStr += $"ค่าใช้จ่าย: -${result.CostPaid:N0}   ";
                if (result.AffectionGained > 0) deltaStr += $"Affection: +{result.AffectionGained}   ";
                if (result.TrustGained > 0) deltaStr += $"Trust: +{result.TrustGained}   ";
                if (result.ProjectProgressGained > 0f) deltaStr += $"Project Progress: +{result.ProjectProgressGained:F0}%   ";
                if (result.DevFatigueChange < 0) deltaStr += $"\nPlayer Fatigue: {result.DevFatigueChange:F0}   ";
                if (result.HeroineFatigueChange < 0) deltaStr += $"Heroine Fatigue: {result.HeroineFatigueChange:F0}";

                summaryStatsDeltaText.text = deltaStr;
            }

            if (summaryOpenShopButton != null)
            {
                bool hasStore = !result.IsAllDayDate && result.Destination.associatedStore != StoreType.All;
                summaryOpenShopButton.gameObject.SetActive(hasStore);
            }
        }

        private void OnOpenShopFromSummary()
        {
            var store = pendingResult != null ? pendingResult.Destination.associatedStore : StoreType.All;
            CloseSummaryAndFinish(runPostFlow: false);

            var shop = ShopUI.Instance ?? UIManager.Instance?.Shop ?? FindAnyObjectByType<ShopUI>(FindObjectsInactive.Include);
            if (shop != null)
            {
                shop.OpenStore(store);
            }
            else
            {
                Debug.LogWarning("[OutingUI] ShopUI not found in scene!");
                OutingManager.Instance?.CompletePendingPostOutingFlow();
            }
        }

        private void CloseSummaryAndFinish(bool runPostFlow = true)
        {
            if (summaryModalRoot != null) summaryModalRoot.SetActive(false);
            if (windowRect != null) windowRect.gameObject.SetActive(true);
            pendingResult = null;
            Close(true);
            if (runPostFlow)
            {
                OutingManager.Instance?.CompletePendingPostOutingFlow();
            }
        }

        #region Map Pin Defaults & Helpers
        public static Vector2 GetDefaultMapPosition(string destinationId, OutingType type)
        {
            return destinationId switch
            {
                "errand_convenience" => new Vector2(0.435f, 0.470f),
                "errand_techmall" => new Vector2(0.805f, 0.635f),
                "errand_cafe" => new Vector2(0.533f, 0.620f),
                "date_amusement" => new Vector2(0.690f, 0.125f),
                "date_aquarium" => new Vector2(0.158f, 0.505f),
                "date_artgallery" => new Vector2(0.358f, 0.892f),
                "date_seaside" => new Vector2(0.255f, 0.105f),
                _ => type == OutingType.AllDayDate ? new Vector2(0.70f, 0.72f) : new Vector2(0.38f, 0.45f)
            };
        }

        public static string GetDefaultPinEmoji(string destinationId, OutingType type)
        {
            return destinationId switch
            {
                "errand_convenience" => "M",
                "errand_cafe" => "C",
                "errand_techmall" => "T",
                "date_artgallery" => "A",
                "date_amusement" => "P",
                "date_aquarium" => "Q",
                "date_seaside" => "S",
                _ => type == OutingType.AllDayDate ? "D" : "E"
            };
        }

        public static string GetDefaultShortLabel(string destinationId, string fallbackName)
        {
            return destinationId switch
            {
                "errand_convenience" => "มินิมาร์ท",
                "errand_cafe" => "คาเฟ่",
                "errand_techmall" => "ตึกไอที",
                "date_artgallery" => "หอศิลป์",
                "date_amusement" => "สวนสนุก",
                "date_aquarium" => "อควาเรียม",
                "date_seaside" => "ทะเล",
                _ => fallbackName
            };
        }

        private Vector2 GetNormalizedMapPosition(OutingDestinationSO dest)
        {
            bool isUnset = (Mathf.Approximately(dest.mapPosition.x, 0.5f) && Mathf.Approximately(dest.mapPosition.y, 0.5f)) ||
                           dest.mapPosition == Vector2.zero;
            Vector2 pos = isUnset ? GetDefaultMapPosition(dest.destinationId, dest.outingType) : dest.mapPosition;
            return new Vector2(Mathf.Clamp(pos.x, 0.06f, 0.94f), Mathf.Clamp(pos.y, 0.06f, 0.94f));
        }

        private string GetShortPinLabel(OutingDestinationSO dest)
        {
            if (!string.IsNullOrEmpty(dest.shortMapLabel)) return dest.shortMapLabel;
            return GetDefaultShortLabel(dest.destinationId, dest.destinationName);
        }

        private string GetPinEmoji(OutingDestinationSO dest)
        {
            if (!string.IsNullOrEmpty(dest.mapPinEmoji)) return dest.mapPinEmoji;
            return GetDefaultPinEmoji(dest.destinationId, dest.outingType);
        }

        private Color GetPinAccentColor(OutingDestinationSO dest)
        {
            if (dest.pinAccentColor.a > 0.05f) return dest.pinAccentColor;

            return dest.destinationId switch
            {
                "errand_convenience" => new Color(0.18f, 0.72f, 0.45f, 1f),
                "errand_cafe" => new Color(0.82f, 0.34f, 0.26f, 1f),
                "errand_techmall" => new Color(0.18f, 0.52f, 0.92f, 1f),
                "date_artgallery" => new Color(0.58f, 0.32f, 0.86f, 1f),
                "date_amusement" => new Color(0.92f, 0.30f, 0.55f, 1f),
                "date_aquarium" => new Color(0.16f, 0.62f, 0.88f, 1f),
                "date_seaside" => new Color(0.18f, 0.44f, 0.82f, 1f),
                _ => dest.outingType == OutingType.AllDayDate
                    ? new Color(0.90f, 0.36f, 0.58f, 1f)
                    : new Color(0.24f, 0.62f, 0.88f, 1f)
            };
        }
        #endregion
    }
}
