using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CC.Core;
using CC.Systems.Character;
using CC.Systems.Stats;
using CC.Systems.Time;
using CC.Systems.Events;

namespace CC.UI
{
    /// <summary>
    /// UI Panel for Evening caretaking, clumsy incident resolution, and Night phase resting.
    /// </summary>
    public class CaretakingUI : MonoBehaviour
    {
        [Header("Panel Root")]
        [SerializeField] private GameObject panelRoot;

        [Header("Incident Section")]
        [SerializeField] private GameObject incidentGroup;
        [SerializeField] private TextMeshProUGUI incidentPromptText;
        [SerializeField] private Button helpCleanButton;
        [SerializeField] private Button comfortButton;

        [Header("Normal Evening Actions")]
        [SerializeField] private GameObject normalEveningGroup;
        [SerializeField] private Button makeTeaButton;
        [SerializeField] private Button orderPizzaButton;
        [SerializeField] private Button eveningChatButton;

        [Header("Night Section")]
        [SerializeField] private GameObject nightGroup;
        [SerializeField] private Button nightTalkButton;
        [SerializeField] private Button sleepButton;

        [Header("Phase Control")]
        [SerializeField] private Button toNightPhaseButton;

        private void Awake()
        {
            WireButtons();
        }

        private void OnEnable()
        {
            EventBus.OnPhaseChanged += HandlePhaseChanged;
            EventBus.OnClumsyIncidentTriggered += HandleClumsyTriggered;
            EventBus.OnCaretakingActionResolved += HandleCaretakingResolved;
        }

        private void OnDisable()
        {
            EventBus.OnPhaseChanged -= HandlePhaseChanged;
            EventBus.OnClumsyIncidentTriggered -= HandleClumsyTriggered;
            EventBus.OnCaretakingActionResolved -= HandleCaretakingResolved;
        }

        private void Start()
        {
            RefreshVisibility();
        }

        private void Update()
        {
            // Update incident state dynamically if in Evening
            var timeMgr = TimeManager.Instance;
            if (timeMgr != null && timeMgr.CurrentPhase == DayPhase.Evening)
            {
                var heroine = HeroineController.Instance;
                bool hasIncident = heroine != null && heroine.HasActiveIncident;
                if (incidentGroup != null && incidentGroup.activeSelf != hasIncident)
                {
                    RefreshVisibility();
                }
            }
        }

        private void WireButtons()
        {
            if (helpCleanButton != null)
            {
                helpCleanButton.onClick.RemoveAllListeners();
                helpCleanButton.onClick.AddListener(() =>
                {
                    HeroineController.Instance?.ResolveIncidentHelpClean();
                    ToastUI.Instance?.Show("🧽 คุณช่วยเธอเก็บกวาดเรียบร้อย (+Affection, +Housework)", 2.5f);
                    RefreshVisibility();
                });
            }

            if (comfortButton != null)
            {
                comfortButton.onClick.RemoveAllListeners();
                comfortButton.onClick.AddListener(() =>
                {
                    HeroineController.Instance?.ResolveIncidentComfort();
                    ToastUI.Instance?.Show("💖 คุณลูบหัวปลอบโยนเธออย่างอบอุ่น (+Affection, +Trust)", 2.5f);
                    RefreshVisibility();
                });
            }

            if (makeTeaButton != null)
            {
                makeTeaButton.onClick.RemoveAllListeners();
                makeTeaButton.onClick.AddListener(() =>
                {
                    var statMgr = StatManager.Instance;
                    if (statMgr != null)
                    {
                        statMgr.ModifyStat(StatType.Affection, 2f);
                        statMgr.ModifyStat(StatType.HeroineFatigue, -10f);
                        ToastUI.Instance?.Show("☕ คุณชงชาร้อนให้นางเอก เธอรู้สึกผ่อนคลายขึ้น (-10% Fatigue)", 2.5f);
                    }
                });
            }

            if (orderPizzaButton != null)
            {
                orderPizzaButton.onClick.RemoveAllListeners();
                orderPizzaButton.onClick.AddListener(() =>
                {
                    var statMgr = StatManager.Instance;
                    if (statMgr != null)
                    {
                        if (statMgr.Money >= 50)
                        {
                            statMgr.ModifyStat(StatType.Money, -50);
                            statMgr.ModifyStat(StatType.PlayerFatigue, -15f);
                            statMgr.ModifyStat(StatType.HeroineFatigue, -15f);
                            statMgr.ModifyStat(StatType.Affection, 3f);
                            ToastUI.Instance?.Show("🍕 สั่งพิซซ่าถาดใหญ่มากินด้วยกัน อร่อยและฟื้นพลังทั้งคู่!", 2.5f);
                        }
                        else
                        {
                            ToastUI.Instance?.Show("❌ เงินไม่พอสั่งพิซซ่า! (ต้องการ $50)", 2.5f, new Color(0.6f, 0.1f, 0.1f, 0.9f));
                        }
                    }
                });
            }

            if (eveningChatButton != null)
            {
                eveningChatButton.onClick.RemoveAllListeners();
                eveningChatButton.onClick.AddListener(() =>
                {
                    CCYarnDialogueUI.Instance?.TryPlayContextualChat(DayPhase.Evening);
                });
            }

            if (toNightPhaseButton != null)
            {
                toNightPhaseButton.onClick.RemoveAllListeners();
                toNightPhaseButton.onClick.AddListener(() =>
                {
                    TimeManager.Instance?.AdvancePhase();
                });
            }

            if (nightTalkButton != null)
            {
                nightTalkButton.onClick.RemoveAllListeners();
                nightTalkButton.onClick.AddListener(() =>
                {
                    CCYarnDialogueUI.Instance?.TryPlayContextualChat(DayPhase.Night);
                });
            }

            if (sleepButton != null)
            {
                sleepButton.onClick.RemoveAllListeners();
                sleepButton.onClick.AddListener(() =>
                {
                    TimeManager.Instance?.AdvancePhase(); // Advance past Night to Morning of next day
                    ToastUI.Instance?.Show("💤 เข้านอนพักผ่อน... กำลังเริ่มวันใหม่", 3.0f);
                });
            }
        }

        private void HandlePhaseChanged(DayPhase phase, int day)
        {
            RefreshVisibility();
        }

        private void HandleClumsyTriggered(string desc, ClumsySeverity severity)
        {
            RefreshVisibility();
        }

        private void HandleCaretakingResolved(string action)
        {
            RefreshVisibility();
        }

        public void RefreshVisibility()
        {
            var timeMgr = TimeManager.Instance;
            if (timeMgr == null || panelRoot == null) return;

            DayPhase phase = timeMgr.CurrentPhase;
            bool isEvening = phase == DayPhase.Evening;
            bool isNight = phase == DayPhase.Night;

            panelRoot.SetActive(isEvening || isNight);

            var heroine = HeroineController.Instance;
            bool hasIncident = isEvening && heroine != null && heroine.HasActiveIncident;

            if (incidentGroup != null)
            {
                incidentGroup.SetActive(hasIncident);
                if (hasIncident && incidentPromptText != null)
                {
                    incidentPromptText.text = $"<color=#ff6666><b>⚠️ {heroine.IncidentPrompt}</b></color>";
                }
            }

            var prog = CC.Systems.SaveLoad.SaveManager.Instance?.Progression;
            bool caretakingUnlocked = timeMgr.CurrentDay >= 2 || (prog != null && prog.GetFlag("unlocked_caretaking") > 0);

            if (normalEveningGroup != null)
            {
                normalEveningGroup.SetActive(isEvening && !hasIncident && caretakingUnlocked);
            }

            if (toNightPhaseButton != null)
            {
                toNightPhaseButton.gameObject.SetActive(isEvening && !hasIncident);
            }

            if (nightGroup != null)
            {
                nightGroup.SetActive(isNight);
            }
        }
    }
}
