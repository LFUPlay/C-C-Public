using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using Yarn.Unity;
using Yarn.Markup;
using CC.Core;
using CC.Utilities;
using CC.Systems.Character;
using CC.Systems.Events;
using CC.Systems.SaveLoad;

namespace CC.UI
{
    /// <summary>
    /// Pure Yarn Spinner 3 Dialogue UI for Main Game (Gameplay).
    /// Matches Prologue Option C design with fullscreen ScreenAdvanceButton lock,
    /// per-speaker pill tinting, Auto-Play, and gender-aware CG overlay support.
    /// </summary>
    public class CCYarnDialogueUI : DialoguePresenterBase
    {
        public static CCYarnDialogueUI Instance { get; private set; }

        [Header("Yarn Spinner")]
        [SerializeField] private DialogueRunner dialogueRunner;
        [SerializeField] private YarnProject yarnProject;

        [Header("Dialogue Box UI (Option C)")]
        [SerializeField] private CanvasGroup dialogueRootCanvasGroup;
        [SerializeField] private Image speakerNamePillImage;
        [SerializeField] private TextMeshProUGUI speakerNameText;
        [SerializeField] private TextMeshProUGUI dialogueContentText;
        [SerializeField] private GameObject chevronIndicator;
        [SerializeField] private Button screenAdvanceButton;

        [Header("Event CG Overlay")]
        [SerializeField] private GameObject illustrationOverlayRoot;
        [SerializeField] private Image illustrationImage;

        [Serializable]
        public struct StoryCGEntry
        {
            public string cgId;
            public Sprite maleSprite;
            public Sprite femaleSprite;
        }

        [Header("Story CG Library (Gender-Aware)")]
        [SerializeField] private List<StoryCGEntry> storyCGs = new List<StoryCGEntry>();

        [Header("Bottom Utility Bar (Matches Prologue: Auto / Skip / Log / Save / Load / Setting)")]
        [SerializeField] private Button autoPlayButton;
        [SerializeField] private Image autoPlayButtonImage;
        [SerializeField] private TextMeshProUGUI autoPlayButtonText;
        [SerializeField] private Button skipDialogueButton;
        [SerializeField] private Button logButton;
        [SerializeField] private Button saveButton;
        [SerializeField] private Button loadButton;
        [SerializeField] private Button settingButton;

        [Header("Log & Setting Modals")]
        [SerializeField] private GameObject logModalRoot;
        [SerializeField] private TextMeshProUGUI logContentText;
        [SerializeField] private ScrollRect logScrollRect;
        [SerializeField] private Button logCloseButton;
        [SerializeField] private GameObject settingModalRoot;
        [SerializeField] private Slider typingSpeedSlider;
        [SerializeField] private TextMeshProUGUI typingSpeedValueText;
        [SerializeField] private Slider autoDelaySlider;
        [SerializeField] private TextMeshProUGUI autoDelayValueText;
        [SerializeField] private Button settingCloseButton;

        [Header("Typing & Auto Settings")]
        [SerializeField] private float typingSpeed = 0.022f;
        [SerializeField] private float autoPlayDelay = 1.6f;

        public bool IsOpen { get; private set; }

        private Action onCompleteCallback;
        private bool isTyping = false;
        private bool rushTypingRequested = false;
        private bool isAutoPlay = false;
        private bool commandsRegistered = false;
        private bool suppressNextAction = false;
        private int runVersion = 0;
        private int lastAdvanceFrame = -1;
        private string activeNodeName;
        private readonly List<string> dialogueHistory = new List<string>();

        private bool IsAnySubModalOpen =>
            (logModalRoot != null && logModalRoot.activeSelf) ||
            (settingModalRoot != null && settingModalRoot.activeSelf) ||
            (UIManager.Instance != null && UIManager.Instance.SaveLoad != null && UIManager.Instance.SaveLoad.gameObject.activeInHierarchy);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            ReloadSettings();

            if (screenAdvanceButton != null)
            {
                screenAdvanceButton.navigation = new Navigation { mode = Navigation.Mode.None };
                screenAdvanceButton.onClick.RemoveAllListeners();
                screenAdvanceButton.onClick.AddListener(OnAdvanceClicked);
            }

            if (autoPlayButton != null)
            {
                autoPlayButton.onClick.RemoveAllListeners();
                autoPlayButton.onClick.AddListener(OnToggleAutoPlay);
            }

            if (skipDialogueButton != null)
            {
                skipDialogueButton.onClick.RemoveAllListeners();
                skipDialogueButton.onClick.AddListener(OnSkipClicked);
            }

            if (logButton != null)
            {
                logButton.onClick.RemoveAllListeners();
                logButton.onClick.AddListener(OnOpenLogModal);
            }

            if (logCloseButton != null)
            {
                logCloseButton.onClick.RemoveAllListeners();
                logCloseButton.onClick.AddListener(() => { if (logModalRoot != null) logModalRoot.SetActive(false); });
            }

            if (saveButton != null)
            {
                saveButton.onClick.RemoveAllListeners();
                saveButton.onClick.AddListener(OnSaveLoadClicked);
            }

            if (loadButton != null)
            {
                loadButton.onClick.RemoveAllListeners();
                loadButton.onClick.AddListener(OnSaveLoadClicked);
            }

            if (settingButton != null)
            {
                settingButton.onClick.RemoveAllListeners();
                settingButton.onClick.AddListener(OnOpenSettingModal);
            }

            if (settingCloseButton != null)
            {
                settingCloseButton.onClick.RemoveAllListeners();
                settingCloseButton.onClick.AddListener(() =>
                {
                    PlayerPrefs.Save();
                    if (settingModalRoot != null) settingModalRoot.SetActive(false);
                });
            }

            SetupSettingSliders();
            if (logModalRoot != null) logModalRoot.SetActive(false);
            if (settingModalRoot != null) settingModalRoot.SetActive(false);

            SetVisible(false);
            HideIllustration();
            UpdateAutoPlayVisual();
        }

        private void Start()
        {
            EnsureYarnSetup();
        }

        private void OnDestroy()
        {
            runVersion++;
            IsOpen = false;
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            EventBus.OnHourlyActionExecuted += HandleHourlyActionExecuted;
        }

        private void OnDisable()
        {
            EventBus.OnHourlyActionExecuted -= HandleHourlyActionExecuted;
        }

        public void ReloadSettings()
        {
            typingSpeed = Mathf.Max(0.005f, PlayerPrefs.GetFloat("CC_TypingSpeed", typingSpeed));
            autoPlayDelay = Mathf.Max(0.4f, PlayerPrefs.GetFloat("CC_AutoDelay", autoPlayDelay));
        }

        private void Update()
        {
            if (!IsOpen) return;
            // Do not hijack Space/Enter while MassageMinigameUI or sub-modals are open
            if (MassageMinigameUI.Instance != null && MassageMinigameUI.Instance.IsOpen) return;
            if (IsAnySubModalOpen) return;

            var kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
            {
                OnAdvanceClicked();
            }
        }

        private void EnsureYarnSetup()
        {
            if (dialogueRunner == null)
            {
                dialogueRunner = FindAnyObjectByType<DialogueRunner>();
            }

            if (dialogueRunner == null) return;

            if (yarnProject == null) yarnProject = dialogueRunner.YarnProject;
            if (yarnProject != null && dialogueRunner.YarnProject != yarnProject)
            {
                dialogueRunner.SetProject(yarnProject);
            }

            var presenters = new List<DialoguePresenterBase>(dialogueRunner.DialoguePresenters ?? Array.Empty<DialoguePresenterBase>());
            if (!presenters.Contains(this))
            {
                presenters.Add(this);
                dialogueRunner.DialoguePresenters = presenters;
            }

            if (!commandsRegistered)
            {
                commandsRegistered = true;
                CCYarnBridge.RegisterCommonCommands(dialogueRunner);

                // Safely replace any stale handlers from previous scenes & ALWAYS use lambdas (not instance method groups)
                // so Yarn Spinner 3 never expects a GameObject target as parameter #1!
                CCYarnBridge.SafeRegisterCommand(dialogueRunner, "hide_cg", () => HideIllustration());
                CCYarnBridge.SafeRegisterCommand<string>(dialogueRunner, "show_cg", (cgId) => ShowStoryCG(cgId));
                CCYarnBridge.SafeRegisterCommand<string>(dialogueRunner, "bg", (bgName) =>
                {
                    StageBackgroundController.Instance?.SetAngleByName(bgName, true);
                });
                CCYarnBridge.SafeRegisterCommand<string>(dialogueRunner, "sfx", (sfxName) =>
                {
                    AudioManager.Instance?.PlaySFX(sfxName);
                });
                CCYarnBridge.SafeRegisterCommand<string>(dialogueRunner, "bgm", (bgmName) =>
                {
                    AudioManager.Instance?.PlayBGMByName(bgmName);
                });
                CCYarnBridge.SafeRegisterCommand(dialogueRunner, "start_massage_minigame", () => StartMassageMinigameAsync());
                CCYarnBridge.SafeRegisterCommand<string>(dialogueRunner, "emotion", (eName) =>
                {
                    HeroineStageDisplay.Instance?.SetEventMode(true);
                    HeroineStageDisplay.Instance?.SetExpression(eName);
                    if (Enum.TryParse(eName, true, out EmotionType eType))
                    {
                        HeroineController.Instance?.EmotionBubble?.ShowEmotion(eType, 3.0f);
                    }
                });
            }
        }

        public bool HasNode(string nodeName)
        {
            EnsureYarnSetup();
            return !string.IsNullOrEmpty(nodeName)
                && dialogueRunner != null
                && dialogueRunner.YarnProject != null
                && dialogueRunner.YarnProject.Program != null
                && dialogueRunner.YarnProject.Program.Nodes.ContainsKey(nodeName);
        }

        public void SetSuppressActionDialogue(bool suppress)
        {
            suppressNextAction = suppress;
        }

        public void ForceStopDialogue()
        {
            runVersion++;
            onCompleteCallback = null;
            activeNodeName = null;
            if (dialogueRunner != null && dialogueRunner.IsDialogueRunning)
            {
                dialogueRunner.Stop();
            }
            IsOpen = false;
            isTyping = false;
            rushTypingRequested = false;
            SetVisible(false);
            HideIllustration();
            HeroineStageDisplay.Instance?.SetDialogueFraming(false);
            HeroineStageDisplay.Instance?.ResetExpressionToDefault();
            StageBackgroundController.Instance?.ReleaseDialogueLock();
        }

        public void CloseSubModalsIfAny()
        {
            if (logModalRoot != null && logModalRoot.activeSelf) logModalRoot.SetActive(false);
            if (settingModalRoot != null && settingModalRoot.activeSelf) settingModalRoot.SetActive(false);
        }

        public void PlayNode(string nodeName, Action onComplete = null, Sprite illustration = null)
        {
            EnsureYarnSetup();
            if (!HasNode(nodeName))
            {
                Debug.LogWarning($"[CCYarnDialogueUI] Yarn node '{nodeName}' not found in CC_Narrative.");
                onComplete?.Invoke();
                return;
            }

            // Invalidate any in-flight RunNodeAsync BEFORE stopping/flushing so callbacks cannot race
            int nextVersion = ++runVersion;

            if (dialogueRunner.IsDialogueRunning)
            {
                dialogueRunner.Stop();
            }

            var prevCb = onCompleteCallback;
            onCompleteCallback = onComplete;

            // Safely flush interrupted callback only if it does not recursively supersede this node
            if (prevCb != null)
            {
                try
                {
                    prevCb.Invoke();
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }

                if (runVersion != nextVersion)
                {
                    return;
                }
            }

            ShowIllustration(illustration);
            HeroineStageDisplay.Instance?.SetDialogueFraming(true);
            CCYarnBridge.PopulateStoryVariables(dialogueRunner.VariableStorage);
            RunNodeAsync(nodeName, nextVersion);
        }

        public void TryPlayContextualChat(DayPhase phase)
        {
            if (suppressNextAction) return;

            string nodeName = $"Chat_{phase}";
            if (HasNode(nodeName))
            {
                PlayNode(nodeName);
            }
        }

        private void HandleHourlyActionExecuted(HourlyActionType type, string feedback)
        {
            if (suppressNextAction || IsOpen) return;

            string nodeName = $"Action_{type}";
            if (HasNode(nodeName))
            {
                PlayNode(nodeName);
            }
        }

        private async void RunNodeAsync(string nodeName, int version)
        {
            activeNodeName = nodeName;
            IsOpen = true;
            SetVisible(true);
            CCYarnBridge.BeginNodeTracking();

            try
            {
                while (this != null && dialogueRunner != null && dialogueRunner.IsDialogueRunning)
                {
                    await YarnTask.Yield();
                    if (this == null || version != runVersion) return;
                }

                // Wait one extra frame after Stop() so DialogueRunner finishes async cleanup
                await YarnTask.Yield();
                if (this == null || version != runVersion || dialogueRunner == null) return;

                await dialogueRunner.RunDialogue(nodeName);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
            finally
            {
                if (this != null && version == runVersion)
                {
                    activeNodeName = null;
                    IsOpen = false;
                    isTyping = false;
                    rushTypingRequested = false;
                    SetVisible(false);
                    HideIllustration();
                    HeroineStageDisplay.Instance?.SetDialogueFraming(false);
                    HeroineStageDisplay.Instance?.ResetExpressionToDefault();
                    StageBackgroundController.Instance?.ReleaseDialogueLock();

                    var cb = onCompleteCallback;
                    onCompleteCallback = null;
                    cb?.Invoke();

                    SaveManager.Instance?.TriggerDeferredAutoSaveIfPending();
                }
            }
        }

        // ==========================================
        // Yarn DialoguePresenterBase
        // ==========================================

        public override async YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
        {
            string speaker = line.CharacterName ?? string.Empty;
            bool isNarration = string.IsNullOrWhiteSpace(speaker) || string.Equals(speaker.Trim(), "บรรยาย", StringComparison.Ordinal);
            RecordDialogueHistory(isNarration ? string.Empty : speaker, line.TextWithoutCharacterName.Text);

            if (speakerNamePillImage != null)
            {
                speakerNamePillImage.gameObject.SetActive(!isNarration);
                if (!isNarration)
                {
                    speakerNamePillImage.color = GetSpeakerColor(speaker);
                }
            }
            if (speakerNameText != null) speakerNameText.text = isNarration ? string.Empty : speaker;
            if (chevronIndicator != null) chevronIndicator.SetActive(false);

            await TypeLineAsync(line.TextWithoutCharacterName, token);

            if (this == null) return;
            if (chevronIndicator != null) chevronIndicator.SetActive(true);

            float autoElapsed = 0f;
            while (!token.IsNextContentRequested && this != null)
            {
                bool massageOpen = MassageMinigameUI.Instance != null && MassageMinigameUI.Instance.IsOpen;
                if (isAutoPlay && !massageOpen && !IsAnySubModalOpen)
                {
                    autoElapsed += Time.unscaledDeltaTime;
                    if (autoElapsed >= autoPlayDelay)
                    {
                        if (dialogueRunner != null && dialogueRunner.IsDialogueRunning)
                        {
                            dialogueRunner.RequestNextContent();
                        }
                        break;
                    }
                }
                else
                {
                    autoElapsed = 0f;
                }
                await YarnTask.Yield();
            }
        }

        private async YarnTask TypeLineAsync(MarkupParseResult markup, LineCancellationToken token)
        {
            if (dialogueContentText == null) return;

            isTyping = true;
            rushTypingRequested = false;

            string fullText = TextFormatter.PreventTimeLineBreak(markup.Text ?? string.Empty);
            dialogueContentText.text = fullText;
            dialogueContentText.maxVisibleCharacters = 0;
            dialogueContentText.ForceMeshUpdate();

            int totalChars = dialogueContentText.textInfo.characterCount;
            if (totalChars == 0) totalChars = fullText.Length;

            float delay = Mathf.Max(0.005f, typingSpeed);
            float elapsed = 0f;
            int visible = 0;

            while (visible < totalChars && this != null)
            {
                if (token.IsHurryUpRequested || token.IsNextContentRequested || rushTypingRequested)
                {
                    dialogueContentText.maxVisibleCharacters = int.MaxValue;
                    break;
                }

                elapsed += Time.unscaledDeltaTime;
                while (elapsed >= delay && visible < totalChars)
                {
                    elapsed -= delay;
                    visible++;
                    dialogueContentText.maxVisibleCharacters = visible;
                }

                await YarnTask.Yield();
            }

            if (dialogueContentText != null)
            {
                dialogueContentText.maxVisibleCharacters = int.MaxValue;
            }
            isTyping = false;
            rushTypingRequested = false;
        }

        public void OnAdvanceClicked()
        {
            if (!IsOpen) return;
            if (MassageMinigameUI.Instance != null && MassageMinigameUI.Instance.IsOpen) return;
            if (IsAnySubModalOpen) return;
            if (lastAdvanceFrame == Time.frameCount) return;
            lastAdvanceFrame = Time.frameCount;

            if (isTyping)
            {
                rushTypingRequested = true;
            }
            else if (dialogueRunner != null && dialogueRunner.IsDialogueRunning)
            {
                dialogueRunner.RequestNextContent();
            }
        }

        private void RecordDialogueHistory(string speaker, string rawText)
        {
            if (string.IsNullOrEmpty(rawText)) return;
            string clean = rawText.Replace("<br>", "\n");
            string entry = string.IsNullOrEmpty(speaker)
                ? clean
                : $"<b><color=#1D3557>[{speaker}]</color></b>\n{clean}";
            dialogueHistory.Add(entry);
            if (dialogueHistory.Count > 150)
            {
                dialogueHistory.RemoveAt(0);
            }
        }

        private void OnToggleAutoPlay()
        {
            isAutoPlay = !isAutoPlay;
            UpdateAutoPlayVisual();
            EventBus.TriggerToast(isAutoPlay ? "เปิดโหมดอ่านอัตโนมัติ (AUTO ON)" : "ปิดโหมดอ่านอัตโนมัติ (AUTO OFF)", 1.8f);
        }

        private void OnSkipClicked()
        {
            if (!IsOpen || IsAnySubModalOpen) return;
            if (MassageMinigameUI.Instance != null && MassageMinigameUI.Instance.IsOpen) return;

            CCYarnBridge.EnsureNodeOutcomesOnSkip(activeNodeName);

            if (dialogueRunner != null && dialogueRunner.IsDialogueRunning)
            {
                dialogueRunner.Stop();
            }
        }

        private void OnOpenLogModal()
        {
            if (logModalRoot == null) return;
            if (settingModalRoot != null) settingModalRoot.SetActive(false);

            if (logContentText != null)
            {
                logContentText.text = dialogueHistory.Count > 0
                    ? string.Join("\n\n", dialogueHistory)
                    : "ยังไม่มีประวัติบทสนทนา";
            }

            logModalRoot.SetActive(true);
            if (logContentText != null)
            {
                logContentText.ForceMeshUpdate();
            }
            if (logScrollRect != null)
            {
                if (logScrollRect.content != null)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(logScrollRect.content);
                }
                Canvas.ForceUpdateCanvases();
                logScrollRect.verticalNormalizedPosition = 0f;
            }
        }

        private void OnSaveLoadClicked()
        {
            if (logModalRoot != null) logModalRoot.SetActive(false);
            if (settingModalRoot != null) settingModalRoot.SetActive(false);
            UIManager.Instance?.OpenSaveLoad();
        }

        private void OnOpenSettingModal()
        {
            if (settingModalRoot == null) return;
            if (logModalRoot != null) logModalRoot.SetActive(false);
            settingModalRoot.SetActive(true);
        }

        private void SetupSettingSliders()
        {
            if (typingSpeedSlider != null)
            {
                typingSpeedSlider.minValue = 0.005f;
                typingSpeedSlider.maxValue = 0.06f;
                typingSpeedSlider.value = typingSpeed;
                typingSpeedSlider.onValueChanged.RemoveAllListeners();
                typingSpeedSlider.onValueChanged.AddListener(v =>
                {
                    typingSpeed = v;
                    PlayerPrefs.SetFloat("CC_TypingSpeed", v);
                    UpdateSettingLabels();
                });
            }

            if (autoDelaySlider != null)
            {
                autoDelaySlider.minValue = 0.6f;
                autoDelaySlider.maxValue = 4.0f;
                autoDelaySlider.value = autoPlayDelay;
                autoDelaySlider.onValueChanged.RemoveAllListeners();
                autoDelaySlider.onValueChanged.AddListener(v =>
                {
                    autoPlayDelay = v;
                    PlayerPrefs.SetFloat("CC_AutoDelay", v);
                    UpdateSettingLabels();
                });
            }

            UpdateSettingLabels();
        }

        private void UpdateSettingLabels()
        {
            if (typingSpeedValueText != null) typingSpeedValueText.text = $"{typingSpeed:0.000}s / ตัว";
            if (autoDelayValueText != null) autoDelayValueText.text = $"{autoPlayDelay:0.0}s";
        }

        private void UpdateAutoPlayVisual()
        {
            if (autoPlayButtonImage != null)
            {
                autoPlayButtonImage.color = isAutoPlay
                    ? new Color(0.16f, 0.55f, 0.48f, 0.98f)
                    : new Color(0.16f, 0.24f, 0.38f, 0.92f);
            }
            if (autoPlayButtonText != null)
            {
                autoPlayButtonText.text = isAutoPlay ? "AUTO: ON" : "AUTO";
            }
        }

        private void SetVisible(bool visible)
        {
            if (dialogueRootCanvasGroup == null) return;
            dialogueRootCanvasGroup.alpha = visible ? 1f : 0f;
            dialogueRootCanvasGroup.blocksRaycasts = visible;
            dialogueRootCanvasGroup.interactable = visible;
            if (!visible)
            {
                if (logModalRoot != null) logModalRoot.SetActive(false);
                if (settingModalRoot != null) settingModalRoot.SetActive(false);
            }
        }

        private async YarnTask StartMassageMinigameAsync()
        {
            if (MassageMinigameUI.Instance == null) return;

            bool finished = false;
            int capturedVersion = runVersion;
            MassageMinigameUI.Instance.StartMinigame(_ => finished = true);
            while (!finished && this != null && capturedVersion == runVersion && dialogueRunner != null && dialogueRunner.IsDialogueRunning)
            {
                await YarnTask.Yield();
            }
        }

        private void ShowStoryCG(string cgId)
        {
            if (string.IsNullOrWhiteSpace(cgId)) return;
            string cleanId = cgId.Trim().Trim('"', '\'');

            var saveMgr = SaveManager.Instance;
            PlayerGender gender = (saveMgr != null && saveMgr.Profile != null && !string.IsNullOrEmpty(saveMgr.Profile.playerName))
                ? saveMgr.Profile.playerGender
                : GameSessionContext.PendingPlayerGender;

            for (int i = 0; i < storyCGs.Count; i++)
            {
                if (string.Equals(storyCGs[i].cgId, cleanId, StringComparison.OrdinalIgnoreCase))
                {
                    Sprite target = gender == PlayerGender.Female
                        ? (storyCGs[i].femaleSprite != null ? storyCGs[i].femaleSprite : storyCGs[i].maleSprite)
                        : (storyCGs[i].maleSprite != null ? storyCGs[i].maleSprite : storyCGs[i].femaleSprite);
                    ShowIllustration(target);
                    return;
                }
            }
            Debug.LogWarning($"[CCYarnDialogueUI] Story CG '{cleanId}' not found in storyCGs.");
        }

        private void ShowIllustration(Sprite sprite)
        {
            if (illustrationOverlayRoot == null || illustrationImage == null) return;
            if (sprite == null)
            {
                illustrationOverlayRoot.SetActive(false);
                return;
            }
            illustrationImage.sprite = sprite;
            illustrationImage.color = Color.white;
            illustrationImage.enabled = true;
            illustrationOverlayRoot.SetActive(true);
        }

        private void HideIllustration()
        {
            if (illustrationOverlayRoot != null)
            {
                illustrationOverlayRoot.SetActive(false);
            }
        }

        private Color GetSpeakerColor(string speaker)
        {
            if (string.IsNullOrEmpty(speaker)) return new Color(0.14f, 0.22f, 0.39f, 0.98f);
            if (speaker.Contains("เนวี่") || speaker.Contains("Navy"))
                return new Color(0.84f, 0.31f, 0.54f, 0.98f);
            string playerName = TextFormatter.GetActivePlayerName();
            if (speaker.Contains("ตัวเอก") || string.Equals(speaker.Trim(), playerName, StringComparison.OrdinalIgnoreCase))
                return new Color(0.14f, 0.39f, 0.46f, 0.98f);
            if (speaker.Contains("ความคิดในใจ"))
                return new Color(0.28f, 0.26f, 0.44f, 0.98f);
            return new Color(0.14f, 0.22f, 0.39f, 0.98f);
        }
    }
}
