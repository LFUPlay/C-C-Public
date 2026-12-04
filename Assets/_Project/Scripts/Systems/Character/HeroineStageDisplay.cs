using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using CC.Core;
using CC.Systems.Actions;
using CC.Systems.Time;
using CC.Systems.Stats;
using CC.Systems.Events;
using CC.Systems.Project;

namespace CC.Systems.Character
{
    /// <summary>
    /// Manages switching between Sofa/Desk/Living/Bed poses and Event standing expression sprites.
    /// Handles click interaction: squash-and-stretch bounce, emotion reaction, and opening action menu.
    /// </summary>
    public class HeroineStageDisplay : MonoBehaviour
    {
        public static HeroineStageDisplay Instance { get; private set; }

        [Header("Pose Root GameObjects")]
        [SerializeField] private GameObject sofaPoseRoot;
        [SerializeField] private GameObject bedPoseRoot;
        [SerializeField] private GameObject deskPoseRoot;
        [SerializeField] private GameObject livingPoseRoot;

        [Header("Expression Sprites")]
        [SerializeField] private Sprite normalSprite;
        [SerializeField] private Sprite happySprite;
        [SerializeField] private Sprite shySprite;
        [SerializeField] private Sprite tiredSprite;
        [SerializeField] private Sprite sickSprite;
        [SerializeField] private Sprite sadSprite;
        [SerializeField] private Sprite surpriseSprite;

        [Header("Runtime State")]
        [SerializeField] private bool isAtSofa = true;
        private bool isEventMode = false;
        private bool isDialogueFraming = false;
        private Coroutine clickBounceRoutine;
        private Vector3 sofaBaseScale = Vector3.one;
        private Vector2 sofaBaseAnchorMin;
        private Vector2 sofaBaseAnchorMax;
        private Vector2 sofaBasePivot;
        private Vector2 sofaBaseOffsetMin;
        private Vector2 sofaBaseOffsetMax;
        private bool hasCachedSofaRect = false;
        private Image sofaImage;

        public bool IsAtSofa => isAtSofa;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (sofaPoseRoot != null)
            {
                sofaImage = sofaPoseRoot.GetComponent<Image>();
                CacheSofaBaseRect();
            }
        }

        private void CacheSofaBaseRect()
        {
            if (hasCachedSofaRect || sofaPoseRoot == null) return;
            var rt = sofaPoseRoot.GetComponent<RectTransform>();
            if (rt != null)
            {
                sofaBaseAnchorMin = rt.anchorMin;
                sofaBaseAnchorMax = rt.anchorMax;
                sofaBasePivot = rt.pivot;
                sofaBaseOffsetMin = rt.offsetMin;
                sofaBaseOffsetMax = rt.offsetMax;
                sofaBaseScale = rt.localScale;
                hasCachedSofaRect = true;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            if (Instance != this) return;
            EventBus.OnHourChanged += HandleTimeChanged;
            EventBus.OnPhaseChanged += HandlePhaseChanged;
            EventBus.OnHourlyActionExecuted += HandleActionExecuted;
            if (CC.UI.StageBackgroundController.Instance != null)
            {
                CC.UI.StageBackgroundController.Instance.OnAngleChanged += HandleStageAngleChanged;
            }
        }

        private void OnDisable()
        {
            EventBus.OnHourChanged -= HandleTimeChanged;
            EventBus.OnPhaseChanged -= HandlePhaseChanged;
            EventBus.OnHourlyActionExecuted -= HandleActionExecuted;
            if (CC.UI.StageBackgroundController.Instance != null)
            {
                CC.UI.StageBackgroundController.Instance.OnAngleChanged -= HandleStageAngleChanged;
            }
        }

        private void Start()
        {
            if (sofaImage == null && sofaPoseRoot != null)
            {
                sofaImage = sofaPoseRoot.GetComponent<Image>();
                sofaBaseScale = sofaPoseRoot.transform.localScale;
            }

            if (CC.UI.StageBackgroundController.Instance != null)
            {
                CC.UI.StageBackgroundController.Instance.OnAngleChanged -= HandleStageAngleChanged;
                CC.UI.StageBackgroundController.Instance.OnAngleChanged += HandleStageAngleChanged;
            }

            SyncPoseWithTime();
            WirePoseClickButtons();
            if (!isEventMode)
            {
                ResetExpressionToDefault();
            }
        }

        public void SetEventMode(bool eventActive)
        {
            SetDialogueFraming(eventActive);
        }

        /// <summary>
        /// Switches Navy's standing portrait into VN-style centered half-body framing during dialogue,
        /// and cleanly restores her normal room rect/scale when dialogue closes.
        /// </summary>
        public void SetDialogueFraming(bool active)
        {
            isEventMode = active;
            isDialogueFraming = active;
            CacheSofaBaseRect();

            if (clickBounceRoutine != null)
            {
                StopCoroutine(clickBounceRoutine);
                clickBounceRoutine = null;
            }

            if (sofaPoseRoot != null)
            {
                var rt = sofaPoseRoot.GetComponent<RectTransform>();
                if (rt != null)
                {
                    if (active)
                    {
                        rt.anchorMin = new Vector2(0.22f, -0.45f);
                        rt.anchorMax = new Vector2(0.78f, 0.96f);
                        rt.pivot = new Vector2(0.5f, 0.5f);
                        rt.offsetMin = Vector2.zero;
                        rt.offsetMax = Vector2.zero;
                        rt.localScale = Vector3.one;
                    }
                    else if (hasCachedSofaRect)
                    {
                        rt.anchorMin = sofaBaseAnchorMin;
                        rt.anchorMax = sofaBaseAnchorMax;
                        rt.pivot = sofaBasePivot;
                        rt.offsetMin = sofaBaseOffsetMin;
                        rt.offsetMax = sofaBaseOffsetMax;
                        rt.localScale = sofaBaseScale;
                    }
                }
            }

            ApplyPose(isAtSofa, force: true);
        }

        private void HandleStageAngleChanged(CC.UI.CondoAngle angle)
        {
            ApplyPose(isAtSofa, force: true);
        }

        public void SetExpression(EmotionType emotion)
        {
            switch (emotion)
            {
                case EmotionType.Happy:
                case EmotionType.Idea:
                    ApplyExpressionSprite(happySprite);
                    break;
                case EmotionType.Love:
                    ApplyExpressionSprite(shySprite);
                    break;
                case EmotionType.Shocked:
                    ApplyExpressionSprite(surpriseSprite);
                    break;
                case EmotionType.Tired:
                case EmotionType.Sleeping:
                    ApplyExpressionSprite(tiredSprite);
                    break;
                default:
                    ApplyExpressionSprite(normalSprite);
                    break;
            }
        }

        public void SetExpression(string expressionName)
        {
            if (string.IsNullOrEmpty(expressionName))
            {
                ApplyExpressionSprite(normalSprite);
                return;
            }

            switch (expressionName.Trim().ToLowerInvariant())
            {
                case "happy":
                case "smile":
                case "idea":
                    ApplyExpressionSprite(happySprite);
                    break;
                case "shy":
                case "blush":
                case "love":
                    ApplyExpressionSprite(shySprite);
                    break;
                case "tired":
                case "sleeping":
                    ApplyExpressionSprite(tiredSprite);
                    break;
                case "sick":
                case "fever":
                    ApplyExpressionSprite(sickSprite);
                    break;
                case "sad":
                case "worried":
                    ApplyExpressionSprite(sadSprite);
                    break;
                case "surprise":
                case "surprised":
                case "shocked":
                    ApplyExpressionSprite(surpriseSprite);
                    break;
                default:
                    ApplyExpressionSprite(normalSprite);
                    break;
            }
        }

        public void ResetExpressionToDefault()
        {
            var heroine = HeroineController.Instance;
            if (heroine != null && heroine.CurrentState == HeroineState.BurnoutExhausted)
            {
                ApplyExpressionSprite(sickSprite != null ? sickSprite : tiredSprite);
                return;
            }
            var stats = StatManager.Instance;
            if (stats != null && stats.HeroineFatigue >= 80f)
            {
                ApplyExpressionSprite(tiredSprite);
                return;
            }
            ApplyExpressionSprite(normalSprite);
        }

        private void ApplyExpressionSprite(Sprite sprite)
        {
            if (sofaImage == null && sofaPoseRoot != null) sofaImage = sofaPoseRoot.GetComponent<Image>();
            Sprite target = sprite != null ? sprite : normalSprite;
            if (target == null) return;
            if (sofaImage != null) sofaImage.sprite = target;
        }

        private void WirePoseClickButtons()
        {
            WireSinglePoseButton(sofaPoseRoot);
            WireSinglePoseButton(bedPoseRoot);
            WireSinglePoseButton(deskPoseRoot);
            WireSinglePoseButton(livingPoseRoot);
        }

        private void WireSinglePoseButton(GameObject poseRoot)
        {
            if (poseRoot == null) return;
            if (!poseRoot.TryGetComponent<Button>(out var btn))
            {
                btn = poseRoot.AddComponent<Button>();
            }
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(OnHeroineClicked);
        }

        public void OnHeroineClicked()
        {
            if (CC.UI.CCYarnDialogueUI.Instance != null && CC.UI.CCYarnDialogueUI.Instance.IsOpen) return;
            if (EventManager.Instance != null && EventManager.Instance.IsEventRunning) return;

            if (HourlyActionManager.Instance != null && HourlyActionManager.Instance.IsDay1LunchShopPending)
            {
                CC.UI.ShopUI.Instance?.OpenStore(StoreType.ConvenienceStore);
                EventBus.TriggerToast("ออกไปซื้อข้าวเที่ยงที่ร้านสะดวกซื้อก่อนนะ!", 2.5f);
                return;
            }

            // Squash & Stretch bounce using cached base scale so rapid clicking never distorts scale
            if (sofaPoseRoot != null && sofaPoseRoot.activeSelf)
            {
                if (clickBounceRoutine != null)
                {
                    StopCoroutine(clickBounceRoutine);
                    sofaPoseRoot.transform.localScale = sofaBaseScale;
                }
                clickBounceRoutine = StartCoroutine(AnimateClickBounce(sofaPoseRoot.transform, sofaBaseScale));
            }

            CC.UI.HourlyActionUI.Instance?.OpenMenu();
        }

        private IEnumerator AnimateClickBounce(Transform target, Vector3 origScale)
        {
            if (target == null) yield break;
            float duration = 0.22f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += UnityEngine.Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                float curve = Mathf.Sin(t * Mathf.PI * 2f) * (1f - t);
                float scaleX = origScale.x * (1f + curve * 0.12f);
                float scaleY = origScale.y * (1f - curve * 0.12f);

                target.localScale = new Vector3(scaleX, scaleY, origScale.z);
                yield return null;
            }

            target.localScale = origScale;
            clickBounceRoutine = null;
        }

        private void HandleTimeChanged(int hour, DayPhase phase) => SyncPoseWithTime();
        private void HandlePhaseChanged(DayPhase phase, int day) => SyncPoseWithTime();

        private void HandleActionExecuted(HourlyActionType type, string feedback)
        {
            if (type == HourlyActionType.DevelopGame || type == HourlyActionType.Freelance || type == HourlyActionType.RestAndTea || type == HourlyActionType.Chat)
            {
                SetPose(true);
            }
            else if (type == HourlyActionType.SpecialNight)
            {
                SetPose(false);
            }
        }

        public void SyncPoseWithTime()
        {
            var timeMgr = TimeManager.Instance;
            bool shouldBeSofa = timeMgr == null || timeMgr.CurrentPhase != DayPhase.Night;
            SetPose(shouldBeSofa);
        }

        public void SetPose(bool toSofa, bool force = false)
        {
            ApplyPose(toSofa, force);
        }

        private void ApplyPose(bool toSofa, bool force = false)
        {
            var bgCtrl = CC.UI.StageBackgroundController.Instance;
            bool showDesk = !isEventMode && deskPoseRoot != null && bgCtrl != null && bgCtrl.CurrentAngle == CC.UI.CondoAngle.FromDesk;
            bool showLiving = !isEventMode && !showDesk && livingPoseRoot != null && bgCtrl != null && bgCtrl.CurrentAngle == CC.UI.CondoAngle.Living;
            // Fixed off-by-one: evaluate against incoming `toSofa` instead of stale `isAtSofa`
            bool showBed = !isEventMode && !showDesk && !showLiving && bedPoseRoot != null && ((bgCtrl != null && bgCtrl.CurrentAngle == CC.UI.CondoAngle.Bedroom) || !toSofa);
            bool hasInScenePose = showDesk || showLiving || showBed;

            if (!force && !hasInScenePose && isAtSofa == toSofa && sofaPoseRoot != null && sofaPoseRoot.activeSelf == (isEventMode || toSofa)
                && (deskPoseRoot == null || !deskPoseRoot.activeSelf)
                && (livingPoseRoot == null || !livingPoseRoot.activeSelf)
                && (bedPoseRoot == null || !bedPoseRoot.activeSelf))
            {
                return;
            }

            isAtSofa = toSofa;

            if (deskPoseRoot != null) deskPoseRoot.SetActive(showDesk);
            if (livingPoseRoot != null) livingPoseRoot.SetActive(showLiving);
            if (bedPoseRoot != null) bedPoseRoot.SetActive(showBed);
            if (sofaPoseRoot != null) sofaPoseRoot.SetActive(!hasInScenePose && (isEventMode || isAtSofa));
        }

        private void OnValidate()
        {
            if (Application.isPlaying) return;
            if (sofaPoseRoot != null) sofaPoseRoot.SetActive(isAtSofa);
            if (bedPoseRoot != null) bedPoseRoot.SetActive(!isAtSofa);
        }
    }
}
