using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using Yarn.Unity;
using Yarn.Markup;
using CC.Core;
using CC.Systems.Actions;
using CC.Systems.Stats;
using CC.Systems.Time;
using CC.Systems.Character;
using CC.Systems.Events;

namespace CC.UI
{
    /// <summary>
    /// Main Game Yarn Spinner 3 Dialogue Presenter & UI Controller.
    /// Replaces legacy DialogueManager / DialogueNodeSO while preserving the Option C Dialogue Box UI,
    /// CG illustration overlay, branching choices, and single-line action feedback.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class HeroineDialogueUI : DialoguePresenterBase
    {
        public static HeroineDialogueUI Instance { get; private set; }

        [Header("Components")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform rectTransform;
        [SerializeField] private Image panelImage;
        [SerializeField] private Button clickToAdvanceButton;

        [Header("Text Displays")]
        [SerializeField] private TextMeshProUGUI speakerNameText;
        [SerializeField] private TextMeshProUGUI dialogueText;
        [SerializeField] private TextMeshProUGUI clickPromptText;

        [Header("Animation Settings")]
        [SerializeField] private float typingSpeed = 0.022f;
        [SerializeField] private float fadeDuration = 0.16f;

        [Header("Event Illustration / CG Overlay")]
        [SerializeField] private GameObject illustrationOverlayRoot;
        [SerializeField] private Image illustrationImage;
        [SerializeField] private CanvasGroup illustrationCanvasGroup;

        [Header("Yarn Spinner")]
        [SerializeField] private DialogueRunner dialogueRunner;
        [SerializeField] private YarnProject yarnProject;

        public GameObject IllustrationOverlayRoot => illustrationOverlayRoot;
        public string CurrentDialogueText => targetFullText;
        public bool IsVisible => isVisible;

        private Coroutine activeTypingCoroutine;
        private Coroutine activeFadeCoroutine;
        private Coroutine activePromptPulseCoroutine;

        private Action onDialogueSequenceComplete;
        private bool isYarnSequenceActive = false;
        private int yarnRunVersion = 0;
        private bool suppressNextActionDialogue = false;
        private bool commandsRegistered = false;

        private string targetFullText = "";
        private bool isTyping = false;
        private bool isVisible = false;
        private GameObject screenBlockerGO;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();

            if (clickToAdvanceButton != null)
            {
                clickToAdvanceButton.onClick.RemoveAllListeners();
                clickToAdvanceButton.onClick.AddListener(OnDialogueBoxClicked);
            }

            EnsureScreenBlocker();
            EnsureYarnRunner();
            SetImmediateHidden();
        }

        private void Start()
        {
            EnsureYarnRunner();
        }

        private void OnDestroy()
        {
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

        private void Update()
        {
            if (!isVisible) return;

            var kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
            {
                OnDialogueBoxClicked();
            }
        }

        private void EnsureYarnRunner()
        {
            if (dialogueRunner == null)
            {
                dialogueRunner = FindFirstObjectByType<DialogueRunner>();
            }

            if (dialogueRunner == null)
            {
                var yarnGO = new GameObject("MainGameYarnSystem", typeof(DialogueRunner), typeof(InMemoryVariableStorage), typeof(BuiltinLocalisedLineProvider));
                yarnGO.transform.SetParent(transform.parent != null ? transform.parent : transform, false);

                dialogueRunner = yarnGO.GetComponent<DialogueRunner>();
                dialogueRunner.VariableStorage = yarnGO.GetComponent<InMemoryVariableStorage>();
            }

            if (yarnProject == null)
            {
                yarnProject = dialogueRunner.YarnProject;
            }

            if (yarnProject == null)
            {
#if UNITY_EDITOR
                yarnProject = UnityEditor.AssetDatabase.LoadAssetAtPath<YarnProject>("Assets/_Project/Narrative/CC_Narrative.yarnproject");
#endif
            }

            if (yarnProject != null && dialogueRunner.YarnProject != yarnProject)
            {
                dialogueRunner.SetProject(yarnProject);
            }

            // Ensure this presenter is attached to the runner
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
                dialogueRunner.AddCommandHandler("hide_cg", HideIllustration);
                dialogueRunner.AddCommandHandler<string>("emotion", (eName) =>
                {
                    if (Enum.TryParse(eName, true, out EmotionType eType))
                    {
                        FindFirstObjectByType<HeroineController>()?.EmotionBubble?.ShowEmotion(eType, 3.0f);
                    }
                });
            }
        }

        private void EnsureScreenBlocker()
        {
            if (screenBlockerGO != null || transform.parent == null) return;

            screenBlockerGO = new GameObject("DialogueScreenBlocker", typeof(RectTransform), typeof(Image), typeof(Button));
            screenBlockerGO.transform.SetParent(transform.parent, false);

            var rt = screenBlockerGO.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var img = screenBlockerGO.GetComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0.001f);
            img.raycastTarget = true;

            var btn = screenBlockerGO.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(OnDialogueBoxClicked);

            transform.SetAsLastSibling();
            screenBlockerGO.transform.SetSiblingIndex(Mathf.Max(0, transform.GetSiblingIndex()));
            screenBlockerGO.SetActive(false);
        }

        private void SetImmediateHidden()
        {
            isVisible = false;
            isTyping = false;

            if (screenBlockerGO != null)
            {
                screenBlockerGO.SetActive(false);
            }

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
            }
            if (clickPromptText != null)
            {
                clickPromptText.gameObject.SetActive(false);
            }
            if (activePromptPulseCoroutine != null)
            {
                StopCoroutine(activePromptPulseCoroutine);
                activePromptPulseCoroutine = null;
            }
            HideIllustration();
        }

        private void HideIllustration()
        {
            if (illustrationOverlayRoot != null)
            {
                illustrationOverlayRoot.SetActive(false);
            }
        }

        private void ShowIllustration(Sprite illustration)
        {
            if (illustration == null || illustrationImage == null)
            {
                HideIllustration();
                return;
            }

            illustrationImage.sprite = illustration;
            if (illustrationOverlayRoot != null)
            {
                illustrationOverlayRoot.SetActive(true);
                if (illustrationCanvasGroup != null)
                {
                    illustrationCanvasGroup.alpha = 1f;
                }
            }
        }

        // ==========================================
        // Public API: Yarn Playback & Action Feedback
        // ==========================================

        public bool HasYarnNode(string nodeName)
        {
            EnsureYarnRunner();
            return !string.IsNullOrEmpty(nodeName)
                && dialogueRunner != null
                && dialogueRunner.YarnProject != null
                && dialogueRunner.YarnProject.Program != null
                && dialogueRunner.YarnProject.Program.Nodes.ContainsKey(nodeName);
        }

        public void PlayYarnNode(string nodeName, Action onComplete = null, Sprite illustration = null)
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            EnsureYarnRunner();
            if (!HasYarnNode(nodeName))
            {
                Debug.LogWarning($"[HeroineDialogueUI] Yarn node '{nodeName}' not found in CC_Narrative. Skipping.");
                onComplete?.Invoke();
                return;
            }

            if (dialogueRunner.IsDialogueRunning)
            {
                dialogueRunner.Stop();
            }

            onDialogueSequenceComplete = onComplete;
            isYarnSequenceActive = true;
            ShowIllustration(illustration);

            CCYarnBridge.PopulateStoryVariables(dialogueRunner.VariableStorage);
            RunYarnDialogueAsync(nodeName);
        }

        private async void RunYarnDialogueAsync(string nodeName)
        {
            int myVersion = ++yarnRunVersion;
            isYarnSequenceActive = true;

            while (dialogueRunner != null && dialogueRunner.IsDialogueRunning)
            {
                await YarnTask.Yield();
                if (myVersion != yarnRunVersion) return;
            }

            FadeBox(1f);

            await dialogueRunner.RunDialogue(nodeName);

            if (myVersion != yarnRunVersion) return;

            isYarnSequenceActive = false;
            HideIllustration();
            Dismiss();
        }

        public void SuppressNextActionDialogue()
        {
            suppressNextActionDialogue = true;
        }

        public void TryTriggerContextualDialogue(DayPhase phase)
        {
            if (suppressNextActionDialogue)
            {
                suppressNextActionDialogue = false;
                return;
            }
            string nodeName = $"Chat_{phase}";
            if (HasYarnNode(nodeName))
            {
                PlayYarnNode(nodeName);
            }
        }

        private void HandleHourlyActionExecuted(HourlyActionType type, string feedback)
        {
            if (suppressNextActionDialogue)
            {
                suppressNextActionDialogue = false;
                return;
            }
            if (isYarnSequenceActive) return;
            ShowActionDialogue(type);
        }

        public void ShowActionDialogue(HourlyActionType actionType)
        {
            string nodeName = $"Action_{actionType}";
            if (HasYarnNode(nodeName))
            {
                PlayYarnNode(nodeName);
            }
            else
            {
                Debug.LogWarning($"[HeroineDialogueUI] Missing Yarn node '{nodeName}' for action feedback.");
            }
        }

        public void ShowDialogue(string speaker, string dialogue, Action onComplete = null)
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (isYarnSequenceActive)
            {
                Debug.LogWarning("[HeroineDialogueUI] Single-line dialogue ignored while a Yarn sequence is running.");
                return;
            }

            onDialogueSequenceComplete = onComplete;
            ShowBoxImmediateOrFade(speaker, CC.Utilities.TextFormatter.Format(dialogue), typingSpeed);
        }

        // ==========================================
        // Yarn DialoguePresenterBase Implementation
        // ==========================================

        public override async YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
        {
            string speaker = string.IsNullOrEmpty(line.CharacterName) ? "เนวี่ (Navy)" : line.CharacterName;
            string text = line.TextWithoutCharacterName.Text ?? string.Empty;

            ShowBoxImmediateOrFade(speaker, text, typingSpeed);

            while (isTyping && !token.IsNextContentRequested)
            {
                await YarnTask.Yield();
            }

            if (isTyping && dialogueText != null)
            {
                isTyping = false;
                dialogueText.maxVisibleCharacters = int.MaxValue;
                dialogueText.text = targetFullText;
                if (activeTypingCoroutine != null)
                {
                    StopCoroutine(activeTypingCoroutine);
                    activeTypingCoroutine = null;
                }
            }

            if (clickPromptText != null)
            {
                clickPromptText.gameObject.SetActive(true);
                if (activePromptPulseCoroutine == null)
                    activePromptPulseCoroutine = StartCoroutine(PromptPulseRoutine());
            }

            while (!token.IsNextContentRequested)
            {
                await YarnTask.Yield();
            }
        }

        // ==========================================
        // Box Display & Typewriter Helpers
        // ==========================================

        private void ShowBoxImmediateOrFade(string speaker, string formattedText, float speed)
        {
            if (activeFadeCoroutine != null) StopCoroutine(activeFadeCoroutine);
            if (activeTypingCoroutine != null) StopCoroutine(activeTypingCoroutine);
            if (activePromptPulseCoroutine != null)
            {
                StopCoroutine(activePromptPulseCoroutine);
                activePromptPulseCoroutine = null;
            }

            if (clickPromptText != null)
            {
                clickPromptText.gameObject.SetActive(false);
            }

            if (speakerNameText != null)
            {
                speakerNameText.text = speaker;
            }

            targetFullText = formattedText;
            isVisible = true;
            isTyping = true;

            FadeBox(1f);
            activeTypingCoroutine = StartCoroutine(AnimateTypewriter(targetFullText, speed));
        }

        private void FadeBox(float targetAlpha)
        {
            EnsureScreenBlocker();
            if (screenBlockerGO != null)
            {
                bool showBlocker = targetAlpha > 0.5f;
                if (showBlocker)
                {
                    transform.SetAsLastSibling();
                    screenBlockerGO.transform.SetSiblingIndex(Mathf.Max(0, transform.GetSiblingIndex()));
                }
                screenBlockerGO.SetActive(showBlocker);
            }

            if (canvasGroup == null) return;
            if (activeFadeCoroutine != null) StopCoroutine(activeFadeCoroutine);
            activeFadeCoroutine = StartCoroutine(FadeCanvasGroupRoutine(targetAlpha));
        }

        private IEnumerator FadeCanvasGroupRoutine(float targetAlpha)
        {
            if (canvasGroup == null) yield break;

            bool showing = targetAlpha > 0.5f;
            canvasGroup.blocksRaycasts = showing;
            canvasGroup.interactable = showing;

            float startAlpha = canvasGroup.alpha;
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / fadeDuration);
                yield return null;
            }
            canvasGroup.alpha = targetAlpha;
            activeFadeCoroutine = null;
        }

        private IEnumerator AnimateTypewriter(string fullText, float speed)
        {
            if (dialogueText == null)
            {
                isTyping = false;
                yield break;
            }

            dialogueText.text = fullText;
            dialogueText.maxVisibleCharacters = 0;
            dialogueText.ForceMeshUpdate();

            int totalVisible = dialogueText.textInfo.characterCount;
            if (totalVisible == 0) totalVisible = fullText.Length;

            float charDelay = Mathf.Max(0.005f, speed);
            for (int i = 1; i <= totalVisible; i++)
            {
                if (!isTyping) break;
                dialogueText.maxVisibleCharacters = i;
                yield return new WaitForSecondsRealtime(charDelay);
            }

            dialogueText.maxVisibleCharacters = int.MaxValue;
            isTyping = false;
            activeTypingCoroutine = null;

            if (clickPromptText != null)
            {
                clickPromptText.gameObject.SetActive(true);
                activePromptPulseCoroutine = StartCoroutine(PromptPulseRoutine());
            }
        }

        private IEnumerator PromptPulseRoutine()
        {
            if (clickPromptText == null) yield break;

            var origColor = clickPromptText.color;
            float time = 0f;
            while (isVisible && !isTyping)
            {
                time += Time.unscaledDeltaTime * 4.5f;
                float alpha = Mathf.Lerp(0.35f, 1f, (Mathf.Sin(time) + 1f) * 0.5f);
                clickPromptText.color = new Color(origColor.r, origColor.g, origColor.b, alpha);
                yield return null;
            }
            clickPromptText.color = origColor;
        }

        public void OnDialogueBoxClicked()
        {
            if (!isVisible) return;

            if (isTyping)
            {
                isTyping = false;
                if (dialogueText != null)
                {
                    dialogueText.maxVisibleCharacters = int.MaxValue;
                    dialogueText.text = targetFullText;
                }
                if (clickPromptText != null)
                {
                    clickPromptText.gameObject.SetActive(true);
                    if (activePromptPulseCoroutine == null)
                        activePromptPulseCoroutine = StartCoroutine(PromptPulseRoutine());
                }
            }
            else if (isYarnSequenceActive && dialogueRunner != null && dialogueRunner.IsDialogueRunning)
            {
                dialogueRunner.RequestNextContent();
            }
            else
            {
                Dismiss();
            }
        }

        public void Dismiss()
        {
            if (!isVisible && !isYarnSequenceActive) return;

            isVisible = false;
            isTyping = false;

            if (activeTypingCoroutine != null) { StopCoroutine(activeTypingCoroutine); activeTypingCoroutine = null; }
            if (activePromptPulseCoroutine != null) { StopCoroutine(activePromptPulseCoroutine); activePromptPulseCoroutine = null; }
            if (clickPromptText != null) clickPromptText.gameObject.SetActive(false);

            FadeBox(0f);

            var cb = onDialogueSequenceComplete;
            onDialogueSequenceComplete = null;
            cb?.Invoke();
        }
    }
}
