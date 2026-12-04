using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using TMPro;
using Yarn.Unity;
using Yarn.Markup;
using CC.Core;
using CC.Utilities;
using CC.Systems.SaveLoad;
using CC.Systems.Events;

namespace CC.UI
{
    /// <summary>
    /// Yarn Spinner-powered Prologue Cutscene Presenter & Director.
    /// Reads all dialogue, pacing ([pause=0.5 /]), and scene cues (&lt;&lt;command&gt;&gt;) from Prologue.yarn.
    /// Transitions smoothly into Gameplay scene upon completion or skip.
    /// </summary>
    public class PrologueController : DialoguePresenterBase
    {
        public static PrologueController Instance { get; private set; }

        [Header("Yarn Spinner")]
        [SerializeField] private DialogueRunner dialogueRunner;
        [SerializeField] private YarnProject prologueYarnProject;
        [SerializeField] private string startNodeName = "Prologue_Start";

        [Header("Scene Backgrounds & Visual Overlays")]
        [SerializeField] private Image backdropImage;
        [SerializeField] private CanvasGroup bedroomOverlayGroup;
        [SerializeField] private RectTransform bedroomEnvelopeRect;
        [SerializeField] private CanvasGroup officeOverlayGroup;
        [SerializeField] private RectTransform officePanoramaRect;
        [SerializeField] private RectTransform officeEnvelopeRect;
        [SerializeField] private CanvasGroup letterOverlayGroup;
        [SerializeField] private CanvasGroup busOverlayGroup;
        [SerializeField] private CanvasGroup studioArrivalOverlayGroup;
        [SerializeField] private CanvasGroup titleCardOverlayGroup;

        [Header("Letter Elements (Scene 3)")]
        [SerializeField] private TextMeshProUGUI letterContentText;

        [Header("Chat Scroll Elements (Scene 4)")]
        [SerializeField] private CanvasGroup busPhoneViewGroup;
        [SerializeField] private CanvasGroup busNavyViewGroup;
        [SerializeField] private TextMeshProUGUI phoneChatHeaderText;
        [SerializeField] private Transform chatMessageContainer;
        [SerializeField] private GameObject chatBubbleDevPrefab;
        [SerializeField] private GameObject chatBubbleNavyPrefab;

        [Header("Studio Arrival Elements (Scene 5)")]
        [SerializeField] private Image studioBgImage;
        [SerializeField] private Sprite studioDoorSprite;
        [SerializeField] private Sprite studioInteriorSprite;
        [SerializeField] private Image heroineImage;

        [Header("Dialogue Box UI")]
        [SerializeField] private CanvasGroup dialogueBoxCanvasGroup;
        [SerializeField] private Image speakerNamePillImage;
        [SerializeField] private TextMeshProUGUI speakerNameText;
        [SerializeField] private TextMeshProUGUI dialogueContentText;
        [SerializeField] private TextMeshProUGUI clickToAdvanceText;
        [SerializeField] private Button screenAdvanceButton;

        [Header("Bottom Utility Bar (Auto / Skip / Log / Save / Load / Setting)")]
        [SerializeField] private CanvasGroup utilityBarCanvasGroup;
        [SerializeField] private Button autoPlayButton;
        [SerializeField] private Image autoPlayButtonImage;
        [SerializeField] private TextMeshProUGUI autoPlayButtonText;
        [SerializeField] private Button skipPrologueButton;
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
        [SerializeField] private CanvasGroup noticeToastGroup;
        [SerializeField] private TextMeshProUGUI noticeToastText;

        [Header("Curtain Transition")]
        [SerializeField] private Image fadeCurtain;

        [Header("Typewriter & Pacing Settings")]
        [SerializeField] private float typingSpeed = 0.028f;
        [SerializeField] private float autoPlayDelay = 1.6f;
        [SerializeField] private float letterTypingSpeed = 0.01f;
        [SerializeField] private float ellipsisPauseSeconds = 0.22f;
        [SerializeField] private float punctuationPauseSeconds = 0.14f;
        [SerializeField] private float newlinePauseSeconds = 0.18f;

        private static readonly Vector2 HandEnvelopePosition = new Vector2(15f, -200f);
        private static readonly Vector3 HandEnvelopeScale = new Vector3(0.7f, 0.7f, 1f);
        private static readonly Vector3 HandEnvelopeRotation = new Vector3(0f, 0f, -12f);

        private static readonly Vector2 PlayerEnvelopePosition = new Vector2(0f, 110f);
        private static readonly Vector3 PlayerEnvelopeScale = new Vector3(2.2f, 2.2f, 1f);
        private static readonly Vector3 PlayerEnvelopeRotation = Vector3.zero;

        // Scene & Visual State
        private int activeSceneNumber = 0;
        private bool isLetterMode = false;
        private bool isChatMode = false;
        private string busViewMode = "phone"; // "studio", "phone", "navy"
        private bool showHeroinePortrait = true;
        private bool isTitleCardMode = false;
        private bool showDialogueOverTitleCard = false;
        private string accumulatedLetterText = "";

        // Scene 1 Envelope
        private Coroutine activeEnvelopeRoutine;
        private bool isEnvelopeAtPlayer = false;
        private bool hasMovedEnvelope = false;

        // Scene 2 Panorama & Drawer Envelope
        private float targetPanX = 960f;
        private float panVelocity = 0f;
        private Coroutine activeOfficeEnvelopeRoutine;
        private bool hasPoppedOfficeEnvelope = false;
        private bool isOfficeEnvelopeFloating = false;

        private bool isTyping = false;
        private bool isAutoPlay = false;
        private bool isTransitioning = false;
        private bool commandsRegistered = false;
        private int lastAdvanceFrame = -1;
        private readonly List<string> dialogueHistory = new List<string>();
        private Coroutine noticeToastRoutine;

        private bool IsAnyModalOpen =>
            (logModalRoot != null && logModalRoot.activeSelf) ||
            (settingModalRoot != null && settingModalRoot.activeSelf);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            // Ensure curtain is opaque black on frame 0 before Start() to prevent any 1-frame flash
            if (fadeCurtain != null)
            {
                fadeCurtain.gameObject.SetActive(true);
                fadeCurtain.color = Color.black;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            LoadSettingsFromPrefs();

            if (screenAdvanceButton != null)
            {
                screenAdvanceButton.navigation = new Navigation { mode = Navigation.Mode.None };
                screenAdvanceButton.onClick.RemoveAllListeners();
                screenAdvanceButton.onClick.AddListener(OnScreenClicked);
            }

            if (skipPrologueButton != null)
            {
                skipPrologueButton.onClick.RemoveAllListeners();
                skipPrologueButton.onClick.AddListener(OnSkipClicked);
            }

            if (autoPlayButton != null)
            {
                autoPlayButton.onClick.RemoveAllListeners();
                autoPlayButton.onClick.AddListener(OnToggleAutoPlay);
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
                saveButton.onClick.AddListener(OnSaveClicked);
            }

            if (loadButton != null)
            {
                loadButton.onClick.RemoveAllListeners();
                loadButton.onClick.AddListener(OnLoadClicked);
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
            UpdateAutoPlayVisual();

            if (logModalRoot != null) logModalRoot.SetActive(false);
            if (settingModalRoot != null) settingModalRoot.SetActive(false);
            if (noticeToastGroup != null) noticeToastGroup.alpha = 0f;

            StartCoroutine(StartPrologueSequence());
        }

        private IEnumerator StartPrologueSequence()
        {
            if (fadeCurtain != null)
            {
                fadeCurtain.gameObject.SetActive(true);
                fadeCurtain.color = Color.black;
            }

            // Hide all overlays initially
            SetGroupAlpha(bedroomOverlayGroup, 0f);
            SetGroupAlpha(officeOverlayGroup, 0f);
            SetGroupAlpha(letterOverlayGroup, 0f);
            SetGroupAlpha(busOverlayGroup, 0f);
            SetGroupAlpha(busPhoneViewGroup, 0f);
            SetGroupAlpha(busNavyViewGroup, 0f);
            SetGroupAlpha(studioArrivalOverlayGroup, 0f);
            SetGroupAlpha(titleCardOverlayGroup, 0f);
            SetGroupAlpha(dialogueBoxCanvasGroup, 0f);
            SetUtilityBarVisible(false);
            dialogueHistory.Clear();

            activeSceneNumber = 0;
            isLetterMode = false;
            isChatMode = false;
            busViewMode = "phone";
            showHeroinePortrait = true;
            isTitleCardMode = false;
            accumulatedLetterText = "";
            if (letterContentText != null) letterContentText.text = "";

            ResetBedroomEnvelope();
            ResetOfficeScene();
            ResetBusChat();

            yield return new WaitForSecondsRealtime(0.25f);

            // Start Prologue BGM cleanly
            AudioManager.Instance?.PlayBGMByName("day");

            // Fade in from black smoothly
            yield return StartCoroutine(FadeCurtainRoutine(1f, 0f, 0.85f));

            // Initialize & start Yarn DialogueRunner
            if (dialogueRunner != null)
            {
                if (prologueYarnProject != null && dialogueRunner.YarnProject != prologueYarnProject)
                {
                    dialogueRunner.SetProject(prologueYarnProject);
                }

                RegisterYarnCommands();
                CCYarnBridge.RegisterCommonCommands(dialogueRunner);
                CCYarnBridge.PopulateStoryVariables(dialogueRunner.VariableStorage);

                RunPrologueDialogueAsync();
            }
            else
            {
                Debug.LogError("[PrologueController] Missing DialogueRunner reference!");
            }
        }

        private async void RunPrologueDialogueAsync()
        {
            try
            {
                await dialogueRunner.RunDialogue(startNodeName);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }

            if (this != null)
            {
                OnYarnDialogueComplete();
            }
        }

        private void RegisterYarnCommands()
        {
            if (commandsRegistered || dialogueRunner == null) return;
            commandsRegistered = true;

            // Safely replace any stale handlers from previous scenes before registering
            CCYarnBridge.SafeRegisterCommand<int, string>(dialogueRunner, "scene", (int n, string h) => StartCoroutine(CmdSwitchScene(n, h)));
            CCYarnBridge.SafeRegisterCommand(dialogueRunner, "move_envelope", () => CmdMoveBedroomEnvelope());
            CCYarnBridge.SafeRegisterCommand<float>(dialogueRunner, "office_pan", (x) => CmdOfficePan(x));
            CCYarnBridge.SafeRegisterCommand(dialogueRunner, "office_envelope", () => CmdOfficeEnvelope());
            CCYarnBridge.SafeRegisterCommand<bool>(dialogueRunner, "letter_mode", (b) => CmdLetterMode(b));
            CCYarnBridge.SafeRegisterCommand<bool>(dialogueRunner, "chat_mode", (b) => CmdChatMode(b));
            CCYarnBridge.SafeRegisterCommand<string>(dialogueRunner, "bus_view", (m) => CmdBusView(m));
            CCYarnBridge.SafeRegisterCommand<string>(dialogueRunner, "studio_bg", (m) => CmdStudioBg(m));
            CCYarnBridge.SafeRegisterCommand<bool>(dialogueRunner, "heroine", (b) => CmdHeroineVisible(b));
            CCYarnBridge.SafeRegisterCommand<bool>(dialogueRunner, "title_card", (b) => StartCoroutine(CmdTitleCardRoutine(b)));
            CCYarnBridge.SafeRegisterCommand(dialogueRunner, "title_card_dialogue", () => CmdTitleCardDialogue());
        }

        // ==========================================
        // Yarn Command Handlers
        // ==========================================

        private IEnumerator CmdSwitchScene(int sceneNum, string header)
        {
            if (activeSceneNumber > 0 && activeSceneNumber != sceneNum)
            {
                yield return StartCoroutine(FadeCurtainRoutine(0f, 1f, 0.50f));

                if (dialogueContentText != null) dialogueContentText.text = "";
                if (speakerNameText != null) speakerNameText.text = "";

                activeSceneNumber = sceneNum;
                isTitleCardMode = false;
                showDialogueOverTitleCard = false;
                if (sceneNum == 4) busViewMode = "studio";
                // Pre-configure Scene 5 defaults BEFORE fading in so interior+heroine never flashes!
                if (sceneNum == 5)
                {
                    showHeroinePortrait = false;
                    if (studioBgImage != null && studioDoorSprite != null)
                    {
                        studioBgImage.sprite = studioDoorSprite;
                    }
                }
                else if (sceneNum == 6)
                {
                    showHeroinePortrait = false;
                    if (studioBgImage != null && studioInteriorSprite != null)
                    {
                        studioBgImage.sprite = studioInteriorSprite;
                    }
                }
                RefreshVisualOverlays();
                SetGroupAlpha(dialogueBoxCanvasGroup, 0f);

                yield return new WaitForSecondsRealtime(0.18f);
                yield return StartCoroutine(FadeCurtainRoutine(1f, 0f, 0.60f));
            }
            else
            {
                if (dialogueContentText != null) dialogueContentText.text = "";
                if (speakerNameText != null) speakerNameText.text = "";
                activeSceneNumber = sceneNum;
                isTitleCardMode = false;
                showDialogueOverTitleCard = false;
                RefreshVisualOverlays();
            }
        }

        private void CmdMoveBedroomEnvelope()
        {
            if (bedroomEnvelopeRect == null || hasMovedEnvelope) return;
            hasMovedEnvelope = true;
            if (activeEnvelopeRoutine != null) StopCoroutine(activeEnvelopeRoutine);
            activeEnvelopeRoutine = StartCoroutine(AnimateEnvelopeToPlayerRoutine());
        }

        private void CmdOfficePan(float targetX)
        {
            targetPanX = targetX;
        }

        private void CmdOfficeEnvelope()
        {
            if (officeEnvelopeRect == null || hasPoppedOfficeEnvelope) return;
            hasPoppedOfficeEnvelope = true;
            if (activeOfficeEnvelopeRoutine != null) StopCoroutine(activeOfficeEnvelopeRoutine);
            activeOfficeEnvelopeRoutine = StartCoroutine(AnimateOfficeEnvelopeRoutine());
        }

        private void CmdLetterMode(bool enabled)
        {
            isLetterMode = enabled;
            if (enabled)
            {
                accumulatedLetterText = "";
                if (letterContentText != null) letterContentText.text = "";
            }
            RefreshVisualOverlays();
        }

        private void CmdChatMode(bool enabled)
        {
            isChatMode = enabled;
            if (enabled)
            {
                busViewMode = "phone";
                if (phoneChatHeaderText != null)
                {
                    phoneChatHeaderText.text = TextFormatter.Format("{PlayerName}");
                }
            }
            RefreshVisualOverlays();
        }

        private void CmdBusView(string mode)
        {
            busViewMode = string.IsNullOrEmpty(mode) ? "phone" : mode.ToLowerInvariant();
            RefreshVisualOverlays();
        }

        private void CmdStudioBg(string mode)
        {
            if (studioBgImage == null) return;
            bool useInterior = string.Equals(mode, "interior", StringComparison.OrdinalIgnoreCase);
            Sprite target = useInterior ? studioInteriorSprite : studioDoorSprite;
            if (target != null) studioBgImage.sprite = target;
        }

        private void CmdHeroineVisible(bool visible)
        {
            showHeroinePortrait = visible;
            if (heroineImage != null) heroineImage.gameObject.SetActive(visible);
        }

        private IEnumerator CmdTitleCardRoutine(bool enabled)
        {
            if (enabled)
            {
                isTitleCardMode = true;
                showDialogueOverTitleCard = false;
                SetGroupAlpha(dialogueBoxCanvasGroup, 0f);
                SetUtilityBarVisible(false);

                // 1. Fade smoothly to black over the studio scene
                yield return StartCoroutine(FadeCurtainRoutine(0f, 1f, 0.55f));

                // 2. Prepare TitleCard with black backdrop, hide studio behind it, then reveal black backdrop
                SetGroupAlpha(studioArrivalOverlayGroup, 0f);
                RectTransform cardRT = titleCardOverlayGroup != null
                    ? titleCardOverlayGroup.transform.Find("TitleCard") as RectTransform
                    : null;

                CanvasGroup cardCG = null;
                if (cardRT != null)
                {
                    if (!cardRT.TryGetComponent(out cardCG))
                    {
                        cardCG = cardRT.gameObject.AddComponent<CanvasGroup>();
                    }
                    cardCG.alpha = 0f;
                    cardRT.anchoredPosition = new Vector2(0f, -75f);
                }

                SetGroupAlpha(titleCardOverlayGroup, 1f);

                // Hide fadeCurtain immediately (seamless because TitleBlackBackdrop is solid black!)
                if (fadeCurtain != null)
                {
                    var fc = fadeCurtain.color;
                    fc.a = 0f;
                    fadeCurtain.color = fc;
                    fadeCurtain.gameObject.SetActive(false);
                }

                yield return new WaitForSecondsRealtime(0.25f);

                // 3. Smoothly slide Logo up from bottom while fading in
                if (cardRT != null && cardCG != null)
                {
                    float elapsed = 0f;
                    float duration = 0.85f;
                    while (elapsed < duration)
                    {
                        elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                        float t = Mathf.Clamp01(elapsed / duration);
                        float ease = 1f - Mathf.Pow(1f - t, 3f);
                        cardCG.alpha = ease;
                        cardRT.anchoredPosition = new Vector2(0f, Mathf.Lerp(-75f, 30f, ease));
                        yield return null;
                    }
                    cardCG.alpha = 1f;
                    cardRT.anchoredPosition = new Vector2(0f, 30f);
                }

                // 4. Hold logo briefly before the comedic interruption line pops up
                yield return new WaitForSecondsRealtime(1.2f);
            }
            else
            {
                showDialogueOverTitleCard = false;
                SetGroupAlpha(dialogueBoxCanvasGroup, 0f);
                if (titleCardOverlayGroup != null && titleCardOverlayGroup.alpha > 0f)
                {
                    RectTransform cardRT = titleCardOverlayGroup.transform.Find("TitleCard") as RectTransform;
                    CanvasGroup cardCG = cardRT != null ? cardRT.GetComponent<CanvasGroup>() : null;
                    float elapsed = 0f;
                    float duration = 0.45f;
                    while (elapsed < duration)
                    {
                        elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                        float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                        if (cardCG != null) cardCG.alpha = 1f - t;
                        else SetGroupAlpha(titleCardOverlayGroup, 1f - t);
                        yield return null;
                    }
                    if (cardCG != null) cardCG.alpha = 0f;
                }
                isTitleCardMode = false;
            }
        }

        private void CmdTitleCardDialogue()
        {
            // Keep the game logo visible while showing the final punchline dialogue box on top!
            showDialogueOverTitleCard = true;
            SetGroupAlpha(dialogueBoxCanvasGroup, 1f);
        }

        private void RefreshVisualOverlays()
        {
            SetGroupAlpha(bedroomOverlayGroup, activeSceneNumber == 1 ? 1f : 0f);
            SetGroupAlpha(officeOverlayGroup, activeSceneNumber == 2 ? 1f : 0f);
            SetGroupAlpha(letterOverlayGroup, (activeSceneNumber == 3 && isLetterMode) ? 1f : 0f);

            bool showBusStudio = activeSceneNumber == 4 && busViewMode == "studio";
            SetGroupAlpha(busOverlayGroup, (activeSceneNumber == 4 && !showBusStudio) ? 1f : 0f);
            SetGroupAlpha(busPhoneViewGroup, (activeSceneNumber == 4 && busViewMode == "phone") ? 1f : 0f);
            SetGroupAlpha(busNavyViewGroup, (activeSceneNumber == 4 && busViewMode == "navy") ? 1f : 0f);

            bool showStudioOverlay = ((activeSceneNumber == 5 || activeSceneNumber == 6) && !isTitleCardMode) || showBusStudio;
            SetGroupAlpha(studioArrivalOverlayGroup, showStudioOverlay ? 1f : 0f);
            if (heroineImage != null)
            {
                heroineImage.gameObject.SetActive(showHeroinePortrait && !showBusStudio);
            }
            if (showBusStudio && studioBgImage != null && studioInteriorSprite != null)
            {
                studioBgImage.sprite = studioInteriorSprite;
            }

            SetGroupAlpha(titleCardOverlayGroup, isTitleCardMode ? 1f : 0f);

            bool hideDialogueBox = (isTitleCardMode && !showDialogueOverTitleCard) || (activeSceneNumber == 3 && isLetterMode) || (activeSceneNumber == 4 && isChatMode);
            SetGroupAlpha(dialogueBoxCanvasGroup, hideDialogueBox ? 0f : 1f);
            SetUtilityBarVisible(!isTitleCardMode && activeSceneNumber > 0);

            if (backdropImage != null)
            {
                switch (activeSceneNumber)
                {
                    case 1: backdropImage.color = new Color(0.12f, 0.08f, 0.06f, 1f); break;
                    case 2: backdropImage.color = new Color(0.08f, 0.1f, 0.14f, 1f); break;
                    case 3: backdropImage.color = new Color(0.15f, 0.12f, 0.08f, 1f); break;
                    case 4: backdropImage.color = new Color(0.07f, 0.12f, 0.18f, 1f); break;
                    case 5: backdropImage.color = new Color(0.1f, 0.08f, 0.15f, 1f); break;
                    case 6: backdropImage.color = new Color(0.16f, 0.14f, 0.1f, 1f); break;
                }
            }
        }

        // ==========================================
        // Yarn DialoguePresenterBase Implementation
        // ==========================================

        public override async YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
        {
            if (isTransitioning) return;

            string speaker = line.CharacterName ?? string.Empty;
            MarkupParseResult markup = line.TextWithoutCharacterName;

            bool isNarration = string.IsNullOrWhiteSpace(speaker) || string.Equals(speaker.Trim(), "บรรยาย", StringComparison.Ordinal);
            RecordDialogueHistory(isNarration ? string.Empty : speaker, markup.Text);

            if (speakerNamePillImage != null)
            {
                speakerNamePillImage.gameObject.SetActive(!isNarration);
                if (!isNarration)
                {
                    speakerNamePillImage.color = GetSpeakerColor(speaker);
                }
            }
            if (speakerNameText != null)
            {
                speakerNameText.text = isNarration ? string.Empty : speaker;
                speakerNameText.color = Color.white;
            }

            // Scene 4 Phone Chat: thoughts ("ความคิดในใจ") use bottom dialogue box; chat messages spawn bubbles
            if (activeSceneNumber == 4 && isChatMode)
            {
                bool isThought = speaker.Contains("ความคิดในใจ");
                if (!isThought)
                {
                    SetGroupAlpha(dialogueBoxCanvasGroup, 0f);
                    isTyping = false;
                    SpawnPhoneChatBubble(speaker, markup.Text);
                    await WaitForAdvanceOrAutoAsync(token);
                    return;
                }
                else
                {
                    SetGroupAlpha(dialogueBoxCanvasGroup, 1f);
                }
            }

            // Scene 3 Letter Mode: letter paragraphs append onto parchment; protagonist side-comments show in bottom box
            if (activeSceneNumber == 3 && isLetterMode)
            {
                bool isLetterParagraph = speaker.Contains("จดหมาย");
                if (isLetterParagraph && letterContentText != null)
                {
                    SetGroupAlpha(dialogueBoxCanvasGroup, 0f);
                    string prefix = string.IsNullOrEmpty(accumulatedLetterText) ? "" : accumulatedLetterText + "<br><br>";
                    await TypeLineAsync(letterContentText, markup, letterTypingSpeed, token, prefix);
                    accumulatedLetterText = prefix + markup.Text;
                    await WaitForAdvanceOrAutoAsync(token);
                    return;
                }
                else
                {
                    SetGroupAlpha(dialogueBoxCanvasGroup, 1f);
                }
            }

            if (!isTitleCardMode || showDialogueOverTitleCard)
            {
                SetGroupAlpha(dialogueBoxCanvasGroup, 1f);
            }

            if (dialogueContentText != null)
            {
                await TypeLineAsync(dialogueContentText, markup, typingSpeed, token);
            }

            // Wait for user click / Space / Enter or Auto-Play timer
            await WaitForAdvanceOrAutoAsync(token);
        }

        private void OnYarnDialogueComplete()
        {
            if (this == null || !gameObject.activeInHierarchy || isTransitioning) return;
            StartCoroutine(FinishPrologueAndLoadGame());
        }

        private async YarnTask TypeLineAsync(TextMeshProUGUI label, MarkupParseResult markup, float baseSpeed, LineCancellationToken token, string prefixText = "")
        {
            isTyping = true;
            if (clickToAdvanceText != null) clickToAdvanceText.gameObject.SetActive(false);

            string fullText = TextFormatter.PreventTimeLineBreak(markup.Text ?? string.Empty);
            var pausesMs = ExtractPauseAttributes(markup);

            // Calculate how many visible characters belong to prefixText (e.g. previous letter paragraphs)
            int prefixVisibleChars = 0;
            if (!string.IsNullOrEmpty(prefixText))
            {
                label.text = prefixText;
                label.maxVisibleCharacters = int.MaxValue;
                label.ForceMeshUpdate();
                prefixVisibleChars = label.textInfo.characterCount;
            }

            // Set full text once and reveal via maxVisibleCharacters (zero per-character string allocations)
            label.text = prefixText + fullText;
            label.maxVisibleCharacters = prefixVisibleChars;
            label.ForceMeshUpdate();

            int totalVisibleChars = label.textInfo.characterCount;
            int newVisibleCount = Mathf.Max(0, totalVisibleChars - prefixVisibleChars);

            // Build visible-char index -> raw fullText index mapping (skipping TMP rich-text tags)
            int rawIdx = 0;
            int rawLen = fullText.Length;

            for (int v = 0; v < newVisibleCount && this != null; v++)
            {
                if (token.IsHurryUpRequested || token.IsNextContentRequested)
                {
                    break;
                }

                // Skip zero-width spaces inserted by ThaiTextNurse without advancing rawIdx or delaying
                int charInfoIdx = prefixVisibleChars + v;
                if (charInfoIdx < label.textInfo.characterInfo.Length && label.textInfo.characterInfo[charInfoIdx].character == '\u200B')
                {
                    label.maxVisibleCharacters = prefixVisibleChars + v + 1;
                    continue;
                }

                // Advance rawIdx past any rich-text tags (<...>) and trigger any [pause=... /] encountered
                while (rawIdx < rawLen && fullText[rawIdx] == '<')
                {
                    if (pausesMs.TryGetValue(rawIdx, out float tagPauseMs) && tagPauseMs > 0f)
                    {
                        await YarnTask.Delay(TimeSpan.FromMilliseconds(tagPauseMs), token.HurryUpToken).SuppressCancellationThrow();
                        if (token.IsHurryUpRequested || token.IsNextContentRequested) break;
                    }
                    int closeTag = fullText.IndexOf('>', rawIdx);
                    if (closeTag == -1) break;
                    rawIdx = closeTag + 1;
                }

                if (token.IsHurryUpRequested || token.IsNextContentRequested) break;

                if (pausesMs.TryGetValue(rawIdx, out float pauseMs) && pauseMs > 0f)
                {
                    await YarnTask.Delay(TimeSpan.FromMilliseconds(pauseMs), token.HurryUpToken).SuppressCancellationThrow();
                    if (token.IsHurryUpRequested || token.IsNextContentRequested) break;
                }

                char printedChar = rawIdx < rawLen ? fullText[rawIdx] : '\0';
                rawIdx++;
                if (rawIdx < rawLen && char.IsHighSurrogate(printedChar))
                {
                    rawIdx++;
                }

                label.maxVisibleCharacters = prefixVisibleChars + v + 1;

                float delay = baseSpeed;
                if (printedChar == '\n')
                {
                    delay += newlinePauseSeconds;
                }
                else if (printedChar == '?' || printedChar == '!')
                {
                    delay += punctuationPauseSeconds;
                }
                else if (printedChar == '.' && rawIdx >= 3 && rawIdx <= rawLen && fullText[rawIdx - 2] == '.' && fullText[rawIdx - 3] == '.')
                {
                    delay += ellipsisPauseSeconds;
                }

                await YarnTask.Delay(TimeSpan.FromSeconds(delay), token.HurryUpToken).SuppressCancellationThrow();
            }

            if (label != null)
            {
                label.maxVisibleCharacters = int.MaxValue;
            }
            isTyping = false;
            if (clickToAdvanceText != null) clickToAdvanceText.gameObject.SetActive(true);
        }

        private static Dictionary<int, float> ExtractPauseAttributes(MarkupParseResult markup)
        {
            var pauses = new Dictionary<int, float>();
            if (markup.Attributes == null) return pauses;

            foreach (var attribute in markup.Attributes)
            {
                if (attribute.Name != "pause") continue;

                float ms = 500f;
                if (attribute.Properties.TryGetValue("pause", out MarkupValue value))
                {
                    switch (value.Type)
                    {
                        case MarkupValueType.Integer:
                            ms = value.IntegerValue;
                            break;
                        case MarkupValueType.Float:
                            ms = value.FloatValue * 1000f;
                            break;
                    }
                }

                pauses[attribute.Position] = ms;
            }
            return pauses;
        }

        private static Color GetSpeakerColor(string speaker)
        {
            // Option C floating nameplate pill colors (dark, high-contrast for white bold text)
            if (string.IsNullOrEmpty(speaker)) return new Color(0.14f, 0.22f, 0.39f, 0.98f);
            if (speaker.Contains("คุณย่า") || speaker.Contains("จดหมาย")) return new Color(0.54f, 0.34f, 0.14f, 0.98f);
            string playerName = TextFormatter.GetActivePlayerName();
            if (speaker.Contains("ตัวเอก") || string.Equals(speaker.Trim(), playerName, StringComparison.OrdinalIgnoreCase))
                return new Color(0.14f, 0.39f, 0.46f, 0.98f);
            if (speaker.Contains("JAVA CORP") || speaker.Contains("เสียงแจ้งเตือน") || speaker.Contains("เช้าวันถัดมา")) return new Color(0.20f, 0.25f, 0.34f, 0.98f);
            if (speaker.Contains("ความคิดในใจ")) return new Color(0.28f, 0.26f, 0.44f, 0.98f);
            if (speaker.Contains("เนวี่")) return new Color(0.84f, 0.31f, 0.54f, 0.98f);
            if (speaker.Contains("C&C")) return new Color(0.45f, 0.32f, 0.12f, 0.98f);
            return new Color(0.14f, 0.22f, 0.39f, 0.98f);
        }

        // ==========================================
        // Input & Scene Transitions
        // ==========================================

        private void OnScreenClicked()
        {
            if (isTransitioning || IsAnyModalOpen || dialogueRunner == null || !dialogueRunner.IsDialogueRunning) return;
            if (lastAdvanceFrame == Time.frameCount) return;
            lastAdvanceFrame = Time.frameCount;

            if (isTyping)
            {
                dialogueRunner.RequestHurryUpContent();
            }
            else
            {
                dialogueRunner.RequestNextContent();
            }
        }

        private async YarnTask WaitForAdvanceOrAutoAsync(LineCancellationToken token)
        {
            float autoElapsed = 0f;
            while (!token.IsNextContentRequested)
            {
                if (isAutoPlay && !IsAnyModalOpen && !isTransitioning && !isTitleCardMode)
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

        private void RecordDialogueHistory(string speaker, string rawText)
        {
            if (string.IsNullOrEmpty(rawText)) return;
            string clean = rawText.Replace("<br>", "\n");
            string entry = string.IsNullOrEmpty(speaker)
                ? clean
                : $"<b><color=#1D3557>[{speaker}]</color></b>\n{clean}";
            dialogueHistory.Add(entry);
        }

        private void OnToggleAutoPlay()
        {
            isAutoPlay = !isAutoPlay;
            UpdateAutoPlayVisual();
            ShowNoticeToast(isAutoPlay ? "เปิดโหมดอ่านอัตโนมัติ (AUTO ON)" : "ปิดโหมดอ่านอัตโนมัติ (AUTO OFF)");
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

        private void OnSaveClicked()
        {
            ShowNoticeToast("ฉากนำ (Prologue) จะบันทึกอัตโนมัติเมื่อเข้าสู่วันที่ 1");
        }

        private void OnLoadClicked()
        {
            ShowNoticeToast("กรุณาโหลดไฟล์เซฟจากหน้าเมนูหลัก (Main Menu)");
        }

        private void OnOpenSettingModal()
        {
            if (settingModalRoot == null) return;
            if (logModalRoot != null) logModalRoot.SetActive(false);
            settingModalRoot.SetActive(true);
        }

        private void LoadSettingsFromPrefs()
        {
            typingSpeed = PlayerPrefs.GetFloat("CC_TypingSpeed", typingSpeed);
            autoPlayDelay = PlayerPrefs.GetFloat("CC_AutoDelay", autoPlayDelay);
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

        private void ShowNoticeToast(string message)
        {
            if (noticeToastGroup == null || noticeToastText == null) return;
            noticeToastText.text = message;
            if (noticeToastRoutine != null) StopCoroutine(noticeToastRoutine);
            noticeToastRoutine = StartCoroutine(NoticeToastRoutine());
        }

        private IEnumerator NoticeToastRoutine()
        {
            noticeToastGroup.alpha = 1f;
            yield return new WaitForSecondsRealtime(1.8f);
            float elapsed = 0f;
            while (elapsed < 0.4f)
            {
                elapsed += Time.unscaledDeltaTime;
                noticeToastGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / 0.4f);
                yield return null;
            }
            noticeToastGroup.alpha = 0f;
            noticeToastRoutine = null;
        }

        private void SetUtilityBarVisible(bool visible)
        {
            if (utilityBarCanvasGroup == null) return;
            utilityBarCanvasGroup.alpha = visible ? 1f : 0f;
            utilityBarCanvasGroup.blocksRaycasts = visible;
            utilityBarCanvasGroup.interactable = visible;
        }

        private void OnSkipClicked()
        {
            if (isTransitioning) return;
            if (dialogueRunner != null && dialogueRunner.IsDialogueRunning)
            {
                dialogueRunner.Stop();
            }
            StartCoroutine(FinishPrologueAndLoadGame());
        }

        private IEnumerator FinishPrologueAndLoadGame()
        {
            if (isTransitioning) yield break;
            isTransitioning = true;

            GameSessionContext.PrologueCompleted = true;
            var saveMgr = SaveManager.Instance;
            if (saveMgr != null)
            {
                saveMgr.Progression.SetFlag("prologue_completed", 1);
            }

            // Close logo smoothly if it was kept open for the final punchline
            if (titleCardOverlayGroup != null && titleCardOverlayGroup.alpha > 0f)
            {
                yield return StartCoroutine(CmdTitleCardRoutine(false));
            }

            yield return StartCoroutine(FadeCurtainRoutine(0f, 1f, 0.70f));
            yield return new WaitForSecondsRealtime(0.2f);

            SceneManager.LoadScene(SceneNames.Gameplay);
        }

        private IEnumerator FadeCurtainRoutine(float fromAlpha, float toAlpha, float duration)
        {
            if (fadeCurtain == null) yield break;
            fadeCurtain.gameObject.SetActive(true);

            float elapsed = 0f;
            Color c = fadeCurtain.color;
            c.a = fromAlpha;
            fadeCurtain.color = c;

            while (elapsed < duration)
            {
                // Clamp deltaTime so scene-load frame spikes never skip the fade
                elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                float t = Mathf.Clamp01(elapsed / duration);
                float smoothT = t * t * (3f - 2f * t);
                c.a = Mathf.Lerp(fromAlpha, toAlpha, smoothT);
                fadeCurtain.color = c;
                yield return null;
            }

            c.a = toAlpha;
            fadeCurtain.color = c;
            if (toAlpha <= 0f) fadeCurtain.gameObject.SetActive(false);
        }

        // ==========================================
        // Visual Animations (Scenes 1, 2, 4)
        // ==========================================

        private void ResetBedroomEnvelope()
        {
            if (activeEnvelopeRoutine != null)
            {
                StopCoroutine(activeEnvelopeRoutine);
                activeEnvelopeRoutine = null;
            }
            isEnvelopeAtPlayer = false;
            hasMovedEnvelope = false;

            if (bedroomEnvelopeRect != null)
            {
                bedroomEnvelopeRect.anchoredPosition = HandEnvelopePosition;
                bedroomEnvelopeRect.localScale = HandEnvelopeScale;
                bedroomEnvelopeRect.localEulerAngles = HandEnvelopeRotation;
            }
        }

        private IEnumerator AnimateEnvelopeToPlayerRoutine()
        {
            Vector2 startPos = HandEnvelopePosition;
            Vector3 startScale = HandEnvelopeScale;
            Vector3 startRot = HandEnvelopeRotation;

            Vector2 targetPos = PlayerEnvelopePosition;
            Vector3 targetScale = PlayerEnvelopeScale;
            Vector3 targetRot = PlayerEnvelopeRotation;

            float duration = 0.85f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                float c1 = 1.70158f;
                float c3 = c1 + 1f;
                float ease = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);

                bedroomEnvelopeRect.anchoredPosition = Vector2.LerpUnclamped(startPos, targetPos, ease);
                bedroomEnvelopeRect.localScale = Vector3.LerpUnclamped(startScale, targetScale, ease);
                bedroomEnvelopeRect.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(startRot.z, targetRot.z, t));

                yield return null;
            }

            bedroomEnvelopeRect.anchoredPosition = targetPos;
            bedroomEnvelopeRect.localScale = targetScale;
            bedroomEnvelopeRect.localEulerAngles = targetRot;

            isEnvelopeAtPlayer = true;
            activeEnvelopeRoutine = null;
        }

        private void UpdateEnvelopeHover()
        {
            if (!isEnvelopeAtPlayer || bedroomEnvelopeRect == null || activeSceneNumber != 1) return;

            float bob = Mathf.Sin(Time.unscaledTime * 3.2f) * 7f;
            bedroomEnvelopeRect.anchoredPosition = new Vector2(PlayerEnvelopePosition.x, PlayerEnvelopePosition.y + bob);

            float tilt = Mathf.Sin(Time.unscaledTime * 2.1f) * 1.5f;
            bedroomEnvelopeRect.localEulerAngles = new Vector3(0f, 0f, tilt);
        }

        private void ResetOfficeScene()
        {
            targetPanX = 960f;
            panVelocity = 0f;
            hasPoppedOfficeEnvelope = false;
            isOfficeEnvelopeFloating = false;
            if (activeOfficeEnvelopeRoutine != null)
            {
                StopCoroutine(activeOfficeEnvelopeRoutine);
                activeOfficeEnvelopeRoutine = null;
            }
            if (officePanoramaRect != null)
            {
                officePanoramaRect.anchoredPosition = new Vector2(960f, 0f);
            }
            if (officeEnvelopeRect != null)
            {
                officeEnvelopeRect.gameObject.SetActive(false);
            }
        }

        private IEnumerator AnimateOfficeEnvelopeRoutine()
        {
            if (officeEnvelopeRect == null) yield break;

            officeEnvelopeRect.gameObject.SetActive(true);
            Vector2 startPos = new Vector2(300f, -450f);
            Vector3 startScale = new Vector3(0.4f, 0.4f, 1f);
            Vector3 startRot = new Vector3(0f, 0f, 25f);

            Vector2 targetPos = new Vector2(0f, 110f);
            Vector3 targetScale = new Vector3(2.2f, 2.2f, 1f);
            Vector3 targetRot = Vector3.zero;

            float duration = 0.85f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                float c1 = 1.70158f;
                float c3 = c1 + 1f;
                float ease = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);

                officeEnvelopeRect.anchoredPosition = Vector2.LerpUnclamped(startPos, targetPos, ease);
                officeEnvelopeRect.localScale = Vector3.LerpUnclamped(startScale, targetScale, ease);
                officeEnvelopeRect.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(startRot.z, targetRot.z, t));

                yield return null;
            }

            officeEnvelopeRect.anchoredPosition = targetPos;
            officeEnvelopeRect.localScale = targetScale;
            officeEnvelopeRect.localEulerAngles = targetRot;

            isOfficeEnvelopeFloating = true;
            activeOfficeEnvelopeRoutine = null;
        }

        private void UpdateOfficePan()
        {
            if (officePanoramaRect == null || activeSceneNumber != 2) return;

            float currentX = officePanoramaRect.anchoredPosition.x;
            float newX = Mathf.SmoothDamp(currentX, targetPanX, ref panVelocity, 1.0f, 2500f, Time.unscaledDeltaTime);
            officePanoramaRect.anchoredPosition = new Vector2(newX, officePanoramaRect.anchoredPosition.y);

            if (isOfficeEnvelopeFloating && officeEnvelopeRect != null)
            {
                float bob = Mathf.Sin(Time.unscaledTime * 3.2f) * 7f;
                officeEnvelopeRect.anchoredPosition = new Vector2(0f, 110f + bob);

                float tilt = Mathf.Sin(Time.unscaledTime * 2.1f) * 1.5f;
                officeEnvelopeRect.localEulerAngles = new Vector3(0f, 0f, tilt);
            }
        }

        private void ResetBusChat()
        {
            if (chatMessageContainer == null) return;
            for (int i = chatMessageContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(chatMessageContainer.GetChild(i).gameObject);
            }
        }

        private void SpawnPhoneChatBubble(string speaker, string formattedContent)
        {
            if (chatMessageContainer == null) return;

            bool isNavy = !string.IsNullOrEmpty(speaker) && speaker.Contains("เนวี่");
            GameObject template = isNavy ? chatBubbleNavyPrefab : chatBubbleDevPrefab;
            if (template == null) return;

            GameObject bubble = Instantiate(template, chatMessageContainer);
            bubble.SetActive(true);

            var label = bubble.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null)
            {
                label.text = formattedContent;
            }

            if (chatMessageContainer is RectTransform containerRect)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(containerRect);
            }

            StartCoroutine(PopChatBubbleRoutine(bubble.transform));
        }

        private IEnumerator PopChatBubbleRoutine(Transform target)
        {
            if (target == null) yield break;
            float duration = 0.2f;
            float elapsed = 0f;
            target.localScale = new Vector3(0.75f, 0.75f, 1f);

            while (elapsed < duration && target != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float c1 = 1.70158f;
                float c3 = c1 + 1f;
                float ease = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
                float s = Mathf.LerpUnclamped(0.75f, 1f, ease);
                target.localScale = new Vector3(s, s, 1f);
                yield return null;
            }

            if (target != null) target.localScale = Vector3.one;
        }

        private void Update()
        {
            if (isTransitioning) return;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                {
                    OnScreenClicked();
                }
            }
#else
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                OnScreenClicked();
            }
#endif

            UpdateEnvelopeHover();
            UpdateOfficePan();
        }

        private void SetGroupAlpha(CanvasGroup cg, float alpha)
        {
            if (cg == null) return;
            cg.alpha = alpha;
            cg.blocksRaycasts = false;
            cg.interactable = false;
        }
    }
}
