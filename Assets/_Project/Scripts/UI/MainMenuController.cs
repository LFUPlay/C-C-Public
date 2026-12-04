using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using CC.Core;
using CC.Systems.SaveLoad;

namespace CC.UI
{
    /// <summary>
    /// Controls the Main Menu scene:
    /// - New Game (Character Creation), Continue (latest save), Load Game modal, Settings modal, Quit.
    /// - Delegates save file I/O to SaveStorage and session context to GameSessionContext.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        public static MainMenuController Instance { get; private set; }

        [Header("Menu Buttons")]
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private TextMeshProUGUI continueButtonText;
        [SerializeField] private Button loadGameButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button testMassageButton;
        [SerializeField] private Button exitButton;

        [Header("Modals")]
        [SerializeField] private GameObject characterCreationModal;
        [SerializeField] private TMP_InputField playerNameInput;
        [SerializeField] private TMP_InputField studioNameInput;
        [SerializeField] private Button maleGenderButton;
        [SerializeField] private Button femaleGenderButton;
        [SerializeField] private Image maleCardHighlight;
        [SerializeField] private Image femaleCardHighlight;
        [SerializeField] private Button confirmCharacterButton;
        [SerializeField] private Button closeCharacterModalButton;

        [SerializeField] private GameObject loadGameModal;
        [SerializeField] private Button closeLoadModalButton;
        [SerializeField] private Button[] slotButtons;
        [SerializeField] private TextMeshProUGUI[] slotInfoLabels;

        [SerializeField] private GameObject settingsModal;
        [SerializeField] private Button closeSettingsButton;
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private Toggle fullscreenToggle;
        [SerializeField] private TMP_Dropdown languageDropdown;

        [Header("Juice & Atmosphere")]
        [SerializeField] private CanvasGroup curtainCanvasGroup;
        [SerializeField] private Image curtainOverlay;
        [SerializeField] private RectTransform heroineVisualRoot;
        [SerializeField] private float fadeDuration = 0.35f;

        private Coroutine activeFadeRoutine;
        private bool isTransitioning = false;
        private int latestSaveSlot = -1;
        private PlayerGender selectedGender = PlayerGender.Male;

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
            if (characterCreationModal != null) characterCreationModal.SetActive(false);
            if (loadGameModal != null) loadGameModal.SetActive(false);
            if (settingsModal != null) settingsModal.SetActive(false);

            RefreshSavesAndContinueButton();
            InitSettings();

            if (curtainOverlay != null)
            {
                curtainOverlay.gameObject.SetActive(true);
                StartCoroutine(FadeCurtainRoutine(1f, 0f, fadeDuration));
            }

            if (heroineVisualRoot != null)
            {
                StartCoroutine(HeroineIdleBreathRoutine());
            }
        }

        private void WireButtons()
        {
            if (newGameButton != null)
            {
                newGameButton.onClick.RemoveAllListeners();
                newGameButton.onClick.AddListener(OnNewGameClicked);
            }

            if (continueButton != null)
            {
                continueButton.onClick.RemoveAllListeners();
                continueButton.onClick.AddListener(OnContinueClicked);
            }

            if (loadGameButton != null)
            {
                loadGameButton.onClick.RemoveAllListeners();
                loadGameButton.onClick.AddListener(OnLoadGameClicked);
            }

            if (settingsButton != null)
            {
                settingsButton.onClick.RemoveAllListeners();
                settingsButton.onClick.AddListener(OnSettingsClicked);
            }

            if (testMassageButton != null)
            {
                testMassageButton.onClick.RemoveAllListeners();
                testMassageButton.onClick.AddListener(OnTestMassageClicked);
            }

            if (exitButton != null)
            {
                exitButton.onClick.RemoveAllListeners();
                exitButton.onClick.AddListener(OnExitClicked);
            }

            if (closeLoadModalButton != null)
            {
                closeLoadModalButton.onClick.RemoveAllListeners();
                closeLoadModalButton.onClick.AddListener(() =>
                {
                    if (loadGameModal != null) loadGameModal.SetActive(false);
                });
            }

            if (closeSettingsButton != null)
            {
                closeSettingsButton.onClick.RemoveAllListeners();
                closeSettingsButton.onClick.AddListener(() =>
                {
                    PlayerPrefs.Save();
                    if (settingsModal != null) settingsModal.SetActive(false);
                });
            }

            if (maleGenderButton != null)
            {
                maleGenderButton.onClick.RemoveAllListeners();
                maleGenderButton.onClick.AddListener(() => SelectGender(PlayerGender.Male));
            }

            if (femaleGenderButton != null)
            {
                femaleGenderButton.onClick.RemoveAllListeners();
                femaleGenderButton.onClick.AddListener(() => SelectGender(PlayerGender.Female));
            }

            if (confirmCharacterButton != null)
            {
                confirmCharacterButton.onClick.RemoveAllListeners();
                confirmCharacterButton.onClick.AddListener(OnConfirmCharacterCreation);
            }

            if (closeCharacterModalButton != null)
            {
                closeCharacterModalButton.onClick.RemoveAllListeners();
                closeCharacterModalButton.onClick.AddListener(() =>
                {
                    if (characterCreationModal != null) characterCreationModal.SetActive(false);
                });
            }

            if (slotButtons != null)
            {
                for (int i = 0; i < slotButtons.Length; i++)
                {
                    int slotIndex = i;
                    if (slotButtons[i] == null) continue;
                    slotButtons[i].onClick.RemoveAllListeners();
                    slotButtons[i].onClick.AddListener(() => OnSlotSelected(slotIndex));
                }
            }

            if (masterVolumeSlider != null)
            {
                masterVolumeSlider.onValueChanged.RemoveAllListeners();
                masterVolumeSlider.onValueChanged.AddListener(OnVolumeChanged);
            }

            if (fullscreenToggle != null)
            {
                fullscreenToggle.onValueChanged.RemoveAllListeners();
                fullscreenToggle.onValueChanged.AddListener(OnFullscreenToggled);
            }
        }

        public void RefreshSavesAndContinueButton()
        {
            latestSaveSlot = SaveStorage.FindMostRecentSlot();
            bool hasSave = latestSaveSlot >= 0;

            if (continueButton != null)
            {
                continueButton.interactable = hasSave;
                var cg = continueButton.GetComponent<CanvasGroup>();
                if (cg != null) cg.alpha = hasSave ? 1f : 0.45f;
            }

            if (continueButtonText != null)
            {
                if (hasSave)
                {
                    var meta = SaveStorage.ReadMeta(latestSaveSlot);
                    string tag = (meta != null && meta.currentDay > 0)
                        ? $" <size=13><color=#79c0ff>(Day {meta.currentDay})</color></size>"
                        : "";
                    continueButtonText.text = $"▶ เล่นต่อ (Continue){tag}";
                }
                else
                {
                    continueButtonText.text = "▶ เล่นต่อ (ไม่มีเซฟ)";
                }
            }
        }

        public void OnNewGameClicked()
        {
            if (isTransitioning) return;

            if (characterCreationModal != null)
            {
                if (settingsModal != null) settingsModal.SetActive(false);
                if (loadGameModal != null) loadGameModal.SetActive(false);

                if (playerNameInput != null) playerNameInput.text = "เร็น";
                if (studioNameInput != null) studioNameInput.text = "C&C Studio";
                SelectGender(PlayerGender.Male);

                characterCreationModal.SetActive(true);
            }
            else
            {
                GameSessionContext.PrepareNewGame("Dev", PlayerGender.Male, "C&C Studio");
                TransitionToScene(SceneNames.Prologue);
            }
        }

        public void SelectGender(PlayerGender gender)
        {
            selectedGender = gender;

            // Swap default placeholder name smoothly if user hasn't typed a custom name
            if (playerNameInput != null)
            {
                string current = playerNameInput.text.Trim();
                if (string.IsNullOrEmpty(current) || current == "เร็น" || current == "ริน")
                {
                    playerNameInput.text = gender == PlayerGender.Male ? "เร็น" : "ริน";
                }
            }

            if (maleCardHighlight != null)
            {
                maleCardHighlight.color = (gender == PlayerGender.Male)
                    ? new Color(0.18f, 0.72f, 1f, 1f)
                    : new Color(0.2f, 0.25f, 0.35f, 0.35f);
            }
            if (femaleCardHighlight != null)
            {
                femaleCardHighlight.color = (gender == PlayerGender.Female)
                    ? new Color(0.98f, 0.45f, 0.82f, 1f)
                    : new Color(0.2f, 0.25f, 0.35f, 0.35f);
            }
        }

        public void OnConfirmCharacterCreation()
        {
            if (isTransitioning) return;

            string pName = playerNameInput != null ? playerNameInput.text.Trim() : "";
            if (string.IsNullOrEmpty(pName)) pName = (selectedGender == PlayerGender.Male ? "เร็น" : "ริน");

            string sName = studioNameInput != null ? studioNameInput.text.Trim() : "";
            if (string.IsNullOrEmpty(sName)) sName = "C&C Studio";

            GameSessionContext.PrepareNewGame(pName, selectedGender, sName);

            if (characterCreationModal != null) characterCreationModal.SetActive(false);
            TransitionToScene(SceneNames.Prologue);
        }

        public void OnContinueClicked()
        {
            if (isTransitioning || latestSaveSlot < 0) return;

            GameSessionContext.PrepareLoadSlot(latestSaveSlot);
            TransitionToScene(SceneNames.Gameplay);
        }

        public void OnLoadGameClicked()
        {
            if (settingsModal != null) settingsModal.SetActive(false);
            if (characterCreationModal != null) characterCreationModal.SetActive(false);
            if (loadGameModal == null) return;
            RefreshLoadModalSlots();
            loadGameModal.SetActive(true);
        }

        public void OnSettingsClicked()
        {
            if (loadGameModal != null) loadGameModal.SetActive(false);
            if (characterCreationModal != null) characterCreationModal.SetActive(false);
            if (settingsModal == null) return;
            settingsModal.SetActive(true);
        }

        public void OnTestMassageClicked()
        {
            if (isTransitioning) return;

            GameSessionContext.PrepareTestMassageMinigame();
            TransitionToScene(SceneNames.Gameplay);
        }

        public void OnExitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnSlotSelected(int slotIndex)
        {
            if (isTransitioning || !SaveStorage.HasSave(slotIndex)) return;

            GameSessionContext.PrepareLoadSlot(slotIndex);
            if (loadGameModal != null) loadGameModal.SetActive(false);
            TransitionToScene(SceneNames.Gameplay);
        }

        private void RefreshLoadModalSlots()
        {
            if (slotButtons == null) return;

            for (int i = 0; i < slotButtons.Length; i++)
            {
                int slotIndex = i;
                bool exists = SaveStorage.HasSave(slotIndex);
                if (slotButtons[i] != null) slotButtons[i].interactable = exists;

                if (slotInfoLabels != null && i < slotInfoLabels.Length && slotInfoLabels[i] != null)
                {
                    string slotName = slotIndex == SaveStorage.AutoSaveSlot ? "[Auto-Save อัตโนมัติ]" : $"[ช่องเซฟ {slotIndex}]";
                    if (exists)
                    {
                        var meta = SaveStorage.ReadMeta(slotIndex);
                        if (meta != null)
                        {
                            string genderLabel = meta.playerGender == PlayerGender.Female ? "หญิง" : "ชาย";
                            string pName = !string.IsNullOrEmpty(meta.playerName) ? $" | <color=#90e0ef>{meta.playerName} ({genderLabel})</color>" : "";
                            slotInfoLabels[i].text = $"<b>{slotName}</b>\n" +
                                                     $"<color=#66ffff>วันที่ {meta.currentDay}</color>{pName} | " +
                                                     $"<color=#ffdd77>เกมคืบหน้า {meta.projectProgress:F0}%</color>\n" +
                                                     $"<size=12><color=#a0a8b8>{meta.timestamp}</color></size>";
                        }
                        else
                        {
                            slotInfoLabels[i].text = $"<b>{slotName}</b>\n<color=#66ff88>มีข้อมูลเซฟ</color>";
                        }
                    }
                    else
                    {
                        slotInfoLabels[i].text = $"<b>{slotName}</b>\n<color=#6c757d>-- ว่างเปล่า (ไม่มีข้อมูล) --</color>";
                    }
                }
            }
        }

        private void InitSettings()
        {
            float vol = PlayerPrefs.GetFloat("MasterVolume", 1f);
            if (masterVolumeSlider != null) masterVolumeSlider.value = vol;
            AudioListener.volume = vol;

            bool fs = PlayerPrefs.GetInt("Fullscreen", Screen.fullScreen ? 1 : 0) == 1;
            if (fullscreenToggle != null) fullscreenToggle.isOn = fs;
            Screen.fullScreen = fs;

            if (languageDropdown != null)
            {
                languageDropdown.onValueChanged.RemoveListener(OnLanguageChanged);
                languageDropdown.ClearOptions();
                languageDropdown.AddOptions(new System.Collections.Generic.List<string> { "ไทย", "English" });
                string savedLocale = PlayerPrefs.GetString("SelectedLocale", "th");
                languageDropdown.value = savedLocale.StartsWith("en", System.StringComparison.OrdinalIgnoreCase) ? 1 : 0;
                languageDropdown.RefreshShownValue();
                languageDropdown.onValueChanged.AddListener(OnLanguageChanged);
            }
        }

        private void OnLanguageChanged(int index)
        {
            string code = index == 1 ? "en" : "th";
            PlayerPrefs.SetString("SelectedLocale", code);
            PlayerPrefs.Save();
        }

        private void OnVolumeChanged(float val)
        {
            AudioListener.volume = val;
            PlayerPrefs.SetFloat("MasterVolume", val);
        }

        private void OnFullscreenToggled(bool fs)
        {
            Screen.fullScreen = fs;
            PlayerPrefs.SetInt("Fullscreen", fs ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void TransitionToScene(string sceneName)
        {
            if (isTransitioning) return;
            isTransitioning = true;
            if (activeFadeRoutine != null) StopCoroutine(activeFadeRoutine);
            activeFadeRoutine = StartCoroutine(FadeAndLoadRoutine(sceneName));
        }

        private IEnumerator FadeAndLoadRoutine(string sceneName)
        {
            if (curtainOverlay != null)
            {
                curtainOverlay.gameObject.SetActive(true);
                yield return StartCoroutine(FadeCurtainRoutine(0f, 1f, fadeDuration));
            }
            else
            {
                yield return new WaitForSecondsRealtime(0.2f);
            }

            SceneManager.LoadScene(sceneName);
        }

        private IEnumerator FadeCurtainRoutine(float fromAlpha, float toAlpha, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float smoothT = Mathf.SmoothStep(0f, 1f, t);
                float alpha = Mathf.Lerp(fromAlpha, toAlpha, smoothT);

                if (curtainCanvasGroup != null)
                {
                    curtainCanvasGroup.alpha = alpha;
                }
                else if (curtainOverlay != null)
                {
                    var c = curtainOverlay.color;
                    c.a = alpha;
                    curtainOverlay.color = c;
                }
                yield return null;
            }

            if (curtainCanvasGroup != null)
            {
                curtainCanvasGroup.alpha = toAlpha;
            }
            else if (curtainOverlay != null)
            {
                var c = curtainOverlay.color;
                c.a = toAlpha;
                curtainOverlay.color = c;
            }
            if (toAlpha <= 0.01f && curtainOverlay != null)
            {
                curtainOverlay.gameObject.SetActive(false);
            }
        }

        private IEnumerator HeroineIdleBreathRoutine()
        {
            Vector3 baseScale = heroineVisualRoot.localScale;
            float time = 0f;
            while (heroineVisualRoot != null)
            {
                time += Time.unscaledDeltaTime * 1.8f;
                float breath = Mathf.Sin(time) * 0.025f;
                heroineVisualRoot.localScale = new Vector3(baseScale.x * (1f - breath * 0.5f), baseScale.y * (1f + breath), baseScale.z);
                yield return null;
            }
        }
    }
}
