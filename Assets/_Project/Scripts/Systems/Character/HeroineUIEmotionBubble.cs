using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CC.Core;
using CC.Systems.Actions;

namespace CC.Systems.Character
{
    /// <summary>
    /// Displays cute floating emote reactions above the heroine's head.
    /// Supports both timed reactions (duration > 0) and persistent reactions (duration <= 0).
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class HeroineUIEmotionBubble : MonoBehaviour
    {
        public static HeroineUIEmotionBubble Instance { get; private set; }

        [Header("Components")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform rectTransform;
        [SerializeField] private Image bubbleBackground;
        [SerializeField] private TextMeshProUGUI emojiLabel;

        [Header("Anchor Positions per Pose")]
        [SerializeField] private Vector2 sofaAnchorPos = new Vector2(530f, 210f);
        [SerializeField] private Vector2 bedAnchorPos  = new Vector2(230f, 230f);

        [Header("Animation Settings")]
        [SerializeField] private float bobbingSpeed = 5.0f;
        [SerializeField] private float bobbingAmplitude = 7.0f;
        [SerializeField] private float floatUpDistance = 25.0f;

        private Coroutine activeAnimCoroutine;
        private Vector2 basePos;
        private bool isShowing = false;
        private Color defaultBgColor = Color.white;

        public bool IsShowing => isShowing;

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
            if (bubbleBackground != null) defaultBgColor = bubbleBackground.color;

            SetImmediateHidden();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            EventBus.OnHourlyActionExecuted += HandleActionExecuted;
        }

        private void OnDisable()
        {
            EventBus.OnHourlyActionExecuted -= HandleActionExecuted;
        }

        private void SetImmediateHidden()
        {
            isShowing = false;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }
            if (rectTransform != null)
            {
                rectTransform.localScale = Vector3.zero;
            }
        }

        private void HandleActionExecuted(HourlyActionType type, string feedback)
        {
            // Floating emote bubble disabled
            HideImmediate();
        }

        public void ShowEmotion(EmotionType emotion, float duration = 2.5f)
        {
            // Floating emote bubble disabled
            HideImmediate();
        }

        public void HideEmotion() => HideImmediate();

        public void ShowReaction(string emoji, float duration = 2.8f, Color? glowColor = null)
        {
            // Floating emote bubble disabled
            HideImmediate();
        }

        private IEnumerator AnimateBubble(float duration)
        {
            isShowing = true;
            bool persistent = duration <= 0f;

            // 1. Pop-in Punch Scale
            float popDuration = 0.22f;
            float elapsed = 0f;
            while (elapsed < popDuration)
            {
                elapsed += UnityEngine.Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / popDuration);
                float scale = Mathf.Sin(t * Mathf.PI * 0.7f) * 1.25f;
                if (rectTransform != null) rectTransform.localScale = Vector3.one * scale;
                if (canvasGroup != null) canvasGroup.alpha = Mathf.Clamp01(t * 2f);
                yield return null;
            }

            if (rectTransform != null) rectTransform.localScale = Vector3.one;
            if (canvasGroup != null) canvasGroup.alpha = 1f;

            // 2. Persistent mode (duration <= 0): bob gently until HideEmotion() is called
            if (persistent)
            {
                while (true)
                {
                    float bobOffset = Mathf.Sin(UnityEngine.Time.unscaledTime * bobbingSpeed) * bobbingAmplitude;
                    if (rectTransform != null)
                    {
                        rectTransform.anchoredPosition = new Vector2(basePos.x, basePos.y + bobOffset);
                    }
                    yield return null;
                }
            }

            // 3. Timed stay & float upward (clamped > 0 to prevent NaN division by zero)
            float fadeOutDuration = 0.25f;
            float stayDuration = Mathf.Max(0.05f, duration - popDuration - fadeOutDuration);
            float stayElapsed = 0f;
            while (stayElapsed < stayDuration)
            {
                stayElapsed += UnityEngine.Time.unscaledDeltaTime;
                float floatOffset = Mathf.Clamp01(stayElapsed / stayDuration) * floatUpDistance;
                float bobOffset = Mathf.Sin(UnityEngine.Time.unscaledTime * bobbingSpeed) * bobbingAmplitude;

                if (rectTransform != null)
                {
                    rectTransform.anchoredPosition = new Vector2(basePos.x, basePos.y + floatOffset + bobOffset);
                }

                yield return null;
            }

            // 4. Fade out
            float fadeElapsed = 0f;
            Vector3 finalScale = rectTransform != null ? rectTransform.localScale : Vector3.one;
            while (fadeElapsed < fadeOutDuration)
            {
                fadeElapsed += UnityEngine.Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(fadeElapsed / fadeOutDuration);
                if (canvasGroup != null) canvasGroup.alpha = 1f - t;
                if (rectTransform != null) rectTransform.localScale = Vector3.Lerp(finalScale, Vector3.zero, t);
                yield return null;
            }

            SetImmediateHidden();
            activeAnimCoroutine = null;
        }

        public void HideImmediate()
        {
            if (activeAnimCoroutine != null)
            {
                StopCoroutine(activeAnimCoroutine);
                activeAnimCoroutine = null;
            }
            SetImmediateHidden();
        }
    }
}
