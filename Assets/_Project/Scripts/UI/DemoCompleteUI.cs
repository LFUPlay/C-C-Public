using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using CC.Core;
using CC.Systems.Stats;
using CC.Systems.Project;
using CC.Systems.SaveLoad;
using CC.Systems.Actions;

namespace CC.UI
{
    /// <summary>
    /// End-of-Demo Summary Screen displayed upon finishing Day 7.
    /// Shows 7-day Prototype progress, Affection, Trust, Money, and options to return to Main Menu or continue free-play.
    /// </summary>
    public class DemoCompleteUI : MonoBehaviour
    {
        public static DemoCompleteUI Instance { get; private set; }
        public static bool HasShownDemoEnd { get; private set; } = false;

        [Header("Root & Panels")]
        [SerializeField] private CanvasGroup rootCanvasGroup;
        [SerializeField] private TextMeshProUGUI headlineText;
        [SerializeField] private TextMeshProUGUI subtitleText;
        [SerializeField] private TextMeshProUGUI statsSummaryText;
        [SerializeField] private TextMeshProUGUI milestoneText;
        [SerializeField] private TextMeshProUGUI progressValueText;
        [SerializeField] private TextMeshProUGUI affectionValueText;
        [SerializeField] private TextMeshProUGUI trustValueText;
        [SerializeField] private TextMeshProUGUI moneyValueText;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private Button continueButton;

        public bool IsOpen { get; private set; }

        private GameObject topBarCache;
        private GameObject statusDrawerCache;
        private bool topBarWasActive;
        private bool statusDrawerWasActive;

        public static void ResetStaticState()
        {
            HasShownDemoEnd = false;
        }

        public static void SetShownFromSave(bool shown)
        {
            HasShownDemoEnd = shown;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            HasShownDemoEnd = false;

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.RemoveAllListeners();
                mainMenuButton.onClick.AddListener(OnMainMenuClicked);
            }

            if (continueButton != null)
            {
                continueButton.onClick.RemoveAllListeners();
                continueButton.onClick.AddListener(OnContinueClicked);
            }

            SetVisible(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ShowDemoComplete()
        {
            HasShownDemoEnd = true;
            IsOpen = true;
            HUDController.Instance?.SetStatusDrawerOpen(false);
            HideBackgroundHUD();
            gameObject.SetActive(true);
            transform.SetAsLastSibling();

            var statMgr = StatManager.Instance;
            var projMgr = ProjectManager.Instance;
            var saveMgr = SaveManager.Instance;

            string playerName = saveMgr != null && saveMgr.Profile != null && !string.IsNullOrEmpty(saveMgr.Profile.playerName)
                ? saveMgr.Profile.playerName
                : "Dev";
            string studioName = saveMgr != null && saveMgr.Profile != null && !string.IsNullOrEmpty(saveMgr.Profile.studioName)
                ? saveMgr.Profile.studioName
                : "C&C Studio";

            float progress = projMgr != null ? projMgr.CurrentProgress : 0f;
            float affection = statMgr != null ? statMgr.Affection : 0f;
            float trust = statMgr != null ? statMgr.Trust : 0f;
            int money = statMgr != null ? statMgr.Money : 0;

            string milestoneNote = progress >= 25f
                ? "<color=#4ECCA3><b>ผ่านเป้าหมายสัปดาห์แรก (25%+) สำเร็จ!</b></color>"
                : "<color=#FF9F68><b>Prototype แรกพร้อมลุยต่อแล้ว!</b></color>";

            if (headlineText != null)
            {
                headlineText.text = "DEMO COMPLETE — จบสัปดาห์ที่ 1 (Day 1–7)";
            }

            if (subtitleText != null)
            {
                subtitleText.text = $"ขอบคุณที่ร่วมปั่นเกมไปกับเนวี่ในค่าย <b>{studioName}</b> (โดย {playerName}) ตลอด 7 วันแรก!\n"
                    + "เรื่องราวในอีก 23 วันที่เหลือและความลับของเนวี่กำลังรออยู่ในตัวเกมเต็ม!";
            }

            if (milestoneText != null)
            {
                milestoneText.text = milestoneNote;
            }
            if (progressValueText != null) progressValueText.text = $"{progress:F1}% / 100%";
            if (affectionValueText != null) affectionValueText.text = $"{affection:F0}";
            if (trustValueText != null) trustValueText.text = $"{trust:F0}";
            if (moneyValueText != null) moneyValueText.text = $"${money:N0}";

            if (statsSummaryText != null)
            {
                statsSummaryText.text =
                    $"{milestoneNote}\n\n" +
                    $"<b>ความคืบหน้าเกม (Progress):</b>  <color=#7CC4FF>{progress:F1}% / 100%</color>\n" +
                    $"<b>ความสนิทสนม (Affection):</b>  <color=#FF7EB3>{affection:F0}</color>\n" +
                    $"<b>ความไว้ใจ (Trust):</b>  <color=#7CC4FF>{trust:F0}</color>\n" +
                    $"<b>งบประมาณคงเหลือ (Money):</b>  <color=#4ECCA3>${money:N0}</color>";
            }

            SetVisible(true);
        }

        private void OnMainMenuClicked()
        {
            IsOpen = false;
            SetVisible(false);

            // Cleanly tear down DontDestroyOnLoad CORE SYSTEMS and EventBus listeners via GameManager
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ReturnToMainMenu();
            }
            else
            {
                EventBus.ClearAllListeners();
                CodingMinigameController.ClearStaticListeners();
                SceneManager.LoadScene(SceneNames.MainMenu);
            }
        }

        private void OnContinueClicked()
        {
            IsOpen = false;
            SetVisible(false);
            RestoreBackgroundHUD();
            HourlyActionManager.Instance?.ConfirmWakeUpAndStartNewDay();

            if ((CC.Systems.Events.EventManager.Instance == null || !CC.Systems.Events.EventManager.Instance.IsEventRunning)
                && (CCYarnDialogueUI.Instance == null || !CCYarnDialogueUI.Instance.IsOpen))
            {
                CCYarnDialogueUI.Instance?.PlayNode("Daily_Morning", onComplete: () =>
                {
                    CC.Systems.Events.EventManager.Instance?.CheckAndTriggerEligibleEvent();
                });
            }
        }

        private void HideBackgroundHUD()
        {
            var canvas = transform.parent;
            if (canvas == null) return;

            var tb = canvas.Find("TopBarContainer");
            if (tb != null)
            {
                topBarCache = tb.gameObject;
                topBarWasActive = topBarCache.activeSelf;
                topBarCache.SetActive(false);
            }

            var dr = canvas.Find("StatusDrawerContainer");
            if (dr != null)
            {
                statusDrawerCache = dr.gameObject;
                statusDrawerWasActive = statusDrawerCache.activeSelf;
                statusDrawerCache.SetActive(false);
            }
        }

        private void RestoreBackgroundHUD()
        {
            if (topBarCache != null) topBarCache.SetActive(topBarWasActive);
            if (statusDrawerCache != null) statusDrawerCache.SetActive(statusDrawerWasActive);
        }

        private void SetVisible(bool visible)
        {
            if (rootCanvasGroup == null) return;
            rootCanvasGroup.alpha = visible ? 1f : 0f;
            rootCanvasGroup.blocksRaycasts = visible;
            rootCanvasGroup.interactable = visible;
        }
    }
}
