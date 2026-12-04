using UnityEngine;
using UnityEngine.InputSystem;
using CC.Core;
using CC.Systems.Time;

namespace CC.UI
{
    /// <summary>
    /// Central UI orchestrator managing modals, HUD shortcuts, and phase-driven UI flows.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("UI Panels")]
        [SerializeField] private HUDController hudController;
        [SerializeField] private CodingMinigameUI codingMinigameUI;
        [SerializeField] private ShopUI shopUI;
        [SerializeField] private SaveLoadUI saveLoadUI;
        [SerializeField] private ProfileWardrobeUI profileWardrobeUI;
        [SerializeField] private OutingUI outingUI;
        [SerializeField] private ToastUI toastUI;

        public ShopUI Shop => shopUI;
        public SaveLoadUI SaveLoad => saveLoadUI;
        public ProfileWardrobeUI ProfileWardrobe => profileWardrobeUI;
        public OutingUI Outing => outingUI;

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
            EventBus.OnPhaseChanged += HandlePhaseChanged;
        }

        private void OnDisable()
        {
            EventBus.OnPhaseChanged -= HandlePhaseChanged;
        }

        private void Start()
        {
            CloseAllModals();
        }

        private void HandlePhaseChanged(DayPhase phase, int day)
        {
            CloseAllModals();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;

            if (saveLoadUI != null && saveLoadUI.IsOpen)
            {
                saveLoadUI.Close();
                return;
            }
            if (shopUI != null && shopUI.gameObject.activeSelf && shopUI.IsOpen)
            {
                shopUI.Close();
                return;
            }
            if (outingUI != null && outingUI.IsOpen)
            {
                outingUI.Close();
                return;
            }
            if (profileWardrobeUI != null && profileWardrobeUI.IsOpen)
            {
                profileWardrobeUI.Close();
                return;
            }
            if (CCYarnDialogueUI.Instance != null && CCYarnDialogueUI.Instance.IsOpen)
            {
                CCYarnDialogueUI.Instance.CloseSubModalsIfAny();
                return;
            }
            if (HourlyActionUI.Instance != null && HourlyActionUI.Instance.IsOpen)
            {
                HourlyActionUI.Instance.CloseMenu();
                return;
            }
            HUDController.Instance?.SetStatusDrawerOpen(false);
        }

        public void OpenTaskSelection()
        {
            CloseAllModals(keepHourlyAction: true);
            HourlyActionUI.Instance?.ToggleMenu();
        }

        public void OpenShop()
        {
            bool wasOpen = shopUI != null && shopUI.IsOpen;
            CloseAllModals();
            if (!wasOpen) shopUI?.Open();
        }

        public void OpenSaveLoad()
        {
            bool wasOpen = saveLoadUI != null && saveLoadUI.IsOpen;
            if (CCYarnDialogueUI.Instance == null || !CCYarnDialogueUI.Instance.IsOpen)
            {
                CloseAllModals();
            }
            else
            {
                HUDController.Instance?.SetStatusDrawerOpen(false);
            }
            if (!wasOpen) saveLoadUI?.Open();
            else saveLoadUI?.Close();
        }

        public void OpenProfileWardrobe()
        {
            bool wasOpen = profileWardrobeUI != null && profileWardrobeUI.IsOpen;
            CloseAllModals();
            if (!wasOpen) profileWardrobeUI?.Open();
        }

        public void OpenOutingErrands()
        {
            CloseAllModals();
            outingUI?.OpenErrandsMenu();
        }

        public void OpenAllDayDate()
        {
            CloseAllModals();
            outingUI?.OpenAllDayDateMenu();
        }

        public void AdvancePhase() => TimeManager.Instance?.AdvancePhase();

        public void CloseAllModals(bool keepHourlyAction = false)
        {
            HUDController.Instance?.SetStatusDrawerOpen(false);
            shopUI?.Close();
            saveLoadUI?.Close();
            profileWardrobeUI?.Close();
            outingUI?.Close();
            if (!keepHourlyAction)
            {
                HourlyActionUI.Instance?.CloseMenu();
            }
        }
    }
}
