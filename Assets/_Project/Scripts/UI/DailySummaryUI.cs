using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CC.Core;
using CC.Systems.Actions;
using CC.Systems.Stats;
using CC.Systems.Time;
using CC.Systems.Project;
using CC.Systems.Events;

namespace CC.UI
{
    /// <summary>
    /// Displays an end-of-day summary popup after player goes to sleep.
    /// Summarizes money earned, game progress made, affection gained, and fatigue recovered.
    /// </summary>
    public class DailySummaryUI : MonoBehaviour
    {
        public static DailySummaryUI Instance { get; private set; }

        [Header("Components")]
        [SerializeField] private CanvasGroup modalCanvasGroup;
        [SerializeField] private RectTransform modalRect;
        [SerializeField] private Image curtainOverlay;

        [Header("Labels - Main")]
        [SerializeField] private TextMeshProUGUI titleText;

        [Header("Stat Rows - Left Label")]
        [SerializeField] private TextMeshProUGUI moneyLabelText;
        [SerializeField] private TextMeshProUGUI progressLabelText;
        [SerializeField] private TextMeshProUGUI affectionLabelText;
        [SerializeField] private TextMeshProUGUI fatigueLabelText;

        [Header("Stat Rows - Right Value Badge")]
        [SerializeField] private TextMeshProUGUI moneyBadgeText;
        [SerializeField] private TextMeshProUGUI progressBadgeText;
        [SerializeField] private TextMeshProUGUI affectionBadgeText;
        [SerializeField] private TextMeshProUGUI fatigueBadgeText;

        [Header("Buttons")]
        [SerializeField] private Button wakeUpButton;
        [SerializeField] private Button closeButton;

        [Header("Polaroid Photo")]
        [SerializeField] private Image polaroidPhotoImage;
        [SerializeField] private Sprite[] randomRoomSprites;

        [Header("Tracking for Daily Delta")]
        private int dayStartMoney = 0;
        private float dayStartProgress = 0f;
        private float dayStartAffection = 0f;
        private int currentSummaryDay = 1;

        private Coroutine activeAnimCoroutine;
        private bool isShowing = false;
        private bool isClosing = false;

        public bool IsShowing => isShowing;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (modalCanvasGroup == null && modalRect != null)
                modalCanvasGroup = modalRect.GetComponent<CanvasGroup>();

            if (wakeUpButton != null)
            {
                wakeUpButton.onClick.RemoveAllListeners();
                wakeUpButton.onClick.AddListener(OnWakeUpClicked);
            }

            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(OnWakeUpClicked);
            }

            SetImmediateHidden();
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

        private void Start()
        {
            SnapshotDayStartStats();
        }

        public void SetImmediateHidden()
        {
            isShowing = false;
            isClosing = false;
            if (modalCanvasGroup != null)
            {
                modalCanvasGroup.alpha = 0f;
                modalCanvasGroup.interactable = false;
                modalCanvasGroup.blocksRaycasts = false;
            }
            if (modalRect != null)
            {
                modalRect.localScale = new Vector3(0.92f, 0.92f, 1f);
            }
            if (curtainOverlay != null)
            {
                var c = curtainOverlay.color;
                c.a = 0f;
                curtainOverlay.color = c;
                curtainOverlay.gameObject.SetActive(false);
            }
        }

        private void HandleDayChanged(int newDay, int daysRemaining)
        {
            SnapshotDayStartStats();
        }

        public void SnapshotDayStartStats()
        {
            var statMgr = StatManager.Instance;
            var projMgr = ProjectManager.Instance;
            var timeMgr = TimeManager.Instance;

            currentSummaryDay = timeMgr != null ? timeMgr.CurrentDay : 1;
            dayStartMoney = statMgr != null ? statMgr.Money : 0;
            dayStartAffection = statMgr != null ? statMgr.Affection : 0f;
            dayStartProgress = projMgr != null ? projMgr.CurrentProgress : 0f;
        }

        public void ExportDayStartSnapshot(out int day, out int money, out float progress, out float affection)
        {
            day = currentSummaryDay;
            money = dayStartMoney;
            progress = dayStartProgress;
            affection = dayStartAffection;
        }

        public void RestoreDayStartSnapshot(int day, int money, float progress, float affection)
        {
            currentSummaryDay = Mathf.Max(1, day);
            dayStartMoney = money;
            dayStartProgress = progress;
            dayStartAffection = affection;
        }

        public void ShowDailySummary()
        {
            if (isShowing) return;

            HUDController.Instance?.SetStatusDrawerOpen(false);
            transform.SetAsLastSibling();

            var statMgr = StatManager.Instance;
            var projMgr = ProjectManager.Instance;

            int currentMoney = statMgr != null ? statMgr.Money : 0;
            float currentProgress = projMgr != null ? projMgr.CurrentProgress : 0f;
            float currentAffection = statMgr != null ? statMgr.Affection : 0f;

            int deltaMoney = currentMoney - dayStartMoney;
            float deltaProgress = Mathf.Max(0f, currentProgress - dayStartProgress);
            float deltaAffection = Mathf.Max(0f, currentAffection - dayStartAffection);

            if (titleText != null)
            {
                titleText.text = $"DAY {currentSummaryDay:D2} COMPLETED";
            }

            string moneyDeltaStr = deltaMoney > 0
                ? $"<color=#2e7d32><b>+${deltaMoney}</b></color>"
                : (deltaMoney < 0 ? $"<color=#c62828><b>-${Mathf.Abs(deltaMoney)}</b></color>" : "<color=#6b7280>+$0</color>");

            if (moneyBadgeText != null && moneyLabelText != null)
            {
                moneyLabelText.text = $"<b>รายได้จากการทำงาน</b>\n<size=13><color=#4b5563>ยอดสะสมในกระเป๋า: ${currentMoney}</color></size>";
                moneyBadgeText.text = moneyDeltaStr;
            }
            else if (moneyLabelText != null)
            {
                moneyLabelText.text = $"รายได้วันนี้: {moneyDeltaStr} (ยอดรวม: ${currentMoney})";
            }

            if (progressBadgeText != null && progressLabelText != null)
            {
                progressLabelText.text = $"<b>ความคืบหน้าเกมอินดี้</b>\n<size=13><color=#4b5563>ความสมบูรณ์โปรเจกต์: {currentProgress:F1}%</color></size>";
                progressBadgeText.text = deltaProgress > 0f ? $"<color=#1565c0><b>+{deltaProgress:F1}%</b></color>" : "<color=#6b7280>+0.0%</color>";
            }
            else if (progressLabelText != null)
            {
                progressLabelText.text = $"โปรเกรสเกม: <color=#1565c0>+{deltaProgress:F1}%</color> (ความสมบูรณ์รวม: {currentProgress:F1}%)";
            }

            if (affectionBadgeText != null && affectionLabelText != null)
            {
                affectionLabelText.text = $"<b>ระดับความผูกพันกับเนวี่</b>\n<size=13><color=#4b5563>คะแนนสะสม: {currentAffection:F0}</color></size>";
                affectionBadgeText.text = deltaAffection > 0f ? $"<color=#c2185b><b>+{deltaAffection:F0}</b></color>" : "<color=#9d174d>สบายใจร่วมกัน</color>";
            }
            else if (affectionLabelText != null)
            {
                affectionLabelText.text = $"ความผูกพันเนวี่: {(deltaAffection > 0f ? $"<color=#c2185b>+{deltaAffection:F0}</color>" : "<color=#9d174d>สบายใจร่วมกัน</color>")}";
            }

            if (fatigueBadgeText != null && fatigueLabelText != null)
            {
                fatigueLabelText.text = "<b>การนอนหลับพักผ่อน</b>\n<size=13><color=#4b5563>พักผ่อนเต็มอิ่ม ฟื้นฟูร่างกาย</color></size>";
                fatigueBadgeText.text = "<color=#e65100><b>-60% Fatigue</b></color>";
            }
            else if (fatigueLabelText != null)
            {
                fatigueLabelText.text = "การนอนหลับ: <color=#e65100>ฟื้นฟูเต็มที่ -60% Fatigue</color>";
            }

            ApplyRandomPolaroidRoomPhoto();

            isShowing = true;
            isClosing = false;
            if (activeAnimCoroutine != null) StopCoroutine(activeAnimCoroutine);
            activeAnimCoroutine = StartCoroutine(AnimateOpenSummary());
        }

        private void ApplyRandomPolaroidRoomPhoto()
        {
            if (polaroidPhotoImage == null)
            {
                polaroidPhotoImage = transform.Find("ModalBox/PolaroidPhotoFrame/PolaroidPhoto")?.GetComponent<Image>();
            }
            if (polaroidPhotoImage == null || randomRoomSprites == null || randomRoomSprites.Length == 0)
            {
                return;
            }

            var chosen = randomRoomSprites[Random.Range(0, randomRoomSprites.Length)];
            if (chosen == null) return;

            polaroidPhotoImage.sprite = chosen;
            var fitter = polaroidPhotoImage.GetComponent<AspectRatioFitter>();
            if (fitter != null && chosen.rect.height > 0f)
            {
                fitter.aspectRatio = chosen.rect.width / chosen.rect.height;
            }
        }

        private IEnumerator AnimateOpenSummary()
        {
            if (curtainOverlay != null)
            {
                curtainOverlay.gameObject.SetActive(true);
                float curtainFadeDuration = 0.35f;
                float elapsed = 0f;
                while (elapsed < curtainFadeDuration)
                {
                    elapsed += Mathf.Min(UnityEngine.Time.unscaledDeltaTime, 0.05f);
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / curtainFadeDuration));
                    var c = curtainOverlay.color;
                    c.a = Mathf.Lerp(0f, 0.78f, t);
                    curtainOverlay.color = c;
                    yield return null;
                }
                var finalC = curtainOverlay.color;
                finalC.a = 0.78f;
                curtainOverlay.color = finalC;
            }

            if (modalCanvasGroup != null)
            {
                modalCanvasGroup.interactable = true;
                modalCanvasGroup.blocksRaycasts = true;
            }

            float modalDuration = 0.28f;
            float modalElapsed = 0f;
            while (modalElapsed < modalDuration)
            {
                modalElapsed += UnityEngine.Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(modalElapsed / modalDuration);
                float smoothT = Mathf.SmoothStep(0f, 1f, t);

                if (modalCanvasGroup != null) modalCanvasGroup.alpha = smoothT;
                if (modalRect != null) modalRect.localScale = Vector3.Lerp(new Vector3(0.92f, 0.92f, 1f), Vector3.one, smoothT);

                yield return null;
            }

            if (modalCanvasGroup != null) modalCanvasGroup.alpha = 1f;
            if (modalRect != null) modalRect.localScale = Vector3.one;

            activeAnimCoroutine = null;
        }

        public void OnWakeUpClicked()
        {
            // Strict double-click guard: prevents advancing 2 days if clicked twice during close animation
            if (!isShowing || isClosing) return;
            isClosing = true;

            if (modalCanvasGroup != null)
            {
                modalCanvasGroup.interactable = false;
                modalCanvasGroup.blocksRaycasts = false;
            }

            if (activeAnimCoroutine != null) StopCoroutine(activeAnimCoroutine);
            activeAnimCoroutine = StartCoroutine(AnimateCloseAndWakeUp());
        }

        private IEnumerator AnimateCloseAndWakeUp()
        {
            float modalDuration = 0.22f;
            float elapsed = 0f;
            while (elapsed < modalDuration)
            {
                elapsed += UnityEngine.Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / modalDuration);
                float smoothT = Mathf.SmoothStep(0f, 1f, t);

                if (modalCanvasGroup != null) modalCanvasGroup.alpha = 1f - smoothT;
                if (modalRect != null) modalRect.localScale = Vector3.Lerp(Vector3.one, new Vector3(0.92f, 0.92f, 1f), smoothT);

                yield return null;
            }

            if (modalCanvasGroup != null)
            {
                modalCanvasGroup.alpha = 0f;
            }

            // Fade out curtain BEFORE triggering next-day dialogue/events so dialogue never opens behind black screen
            if (curtainOverlay != null)
            {
                float curtainDuration = 0.32f;
                elapsed = 0f;
                while (elapsed < curtainDuration)
                {
                    elapsed += Mathf.Min(UnityEngine.Time.unscaledDeltaTime, 0.05f);
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / curtainDuration));
                    var c = curtainOverlay.color;
                    c.a = Mathf.Lerp(0.78f, 0f, t);
                    curtainOverlay.color = c;
                    yield return null;
                }
                var cFinal = curtainOverlay.color;
                cFinal.a = 0f;
                curtainOverlay.color = cFinal;
                curtainOverlay.gameObject.SetActive(false);
            }

            isShowing = false;
            isClosing = false;
            activeAnimCoroutine = null;

            // Advance to next morning (08:00 AM) or open DemoCompleteUI on end of Day 7
            HourlyActionManager.Instance?.ConfirmWakeUpAndStartNewDay();

            if (DemoCompleteUI.Instance != null && DemoCompleteUI.Instance.IsOpen)
            {
                yield break;
            }

            if ((EventManager.Instance == null || !EventManager.Instance.IsEventRunning)
                && (CCYarnDialogueUI.Instance == null || !CCYarnDialogueUI.Instance.IsOpen))
            {
                CCYarnDialogueUI.Instance?.PlayNode("Daily_Morning", onComplete: () =>
                {
                    EventManager.Instance?.CheckAndTriggerEligibleEvent();
                });
            }
        }
    }
}
