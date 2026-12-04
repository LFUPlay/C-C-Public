using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using CC.Core;

namespace CC.UI
{
    /// <summary>
    /// Fullscreen 16:9 Day 5 Shoulder Massage Minigame.
    /// - 3-second countdown before starting
    /// - Player holds Mouse Left / Spacebar to lift the Yellow Pointer into the wandering 2-color Target Bar:
    ///   - Outside target bar -> CG3Shy
    ///   - Inside green zone  -> CG3Sur (+progress)
    ///   - Inside pink center -> CG3Relax (+bonus progress)
    /// - Hides dialogue box and HUD chrome while active, restoring them on completion (~1-1.5 min).
    /// </summary>
    public class MassageMinigameUI : MonoBehaviour
    {
        public static MassageMinigameUI Instance { get; private set; }

        [Header("UI References")]
        [SerializeField] private GameObject modalRoot;
        [SerializeField] private Image cgDisplayImage;
        [SerializeField] private Image faceReactionImage;
        [SerializeField] private RectTransform trackRect;
        [SerializeField] private RectTransform targetZoneRect;
        [SerializeField] private RectTransform playerPointerRect;
        [SerializeField] private Slider progressSlider;
        [SerializeField] private TextMeshProUGUI reactionText;
        [SerializeField] private TextMeshProUGUI hintText;
        [SerializeField] private TextMeshProUGUI countdownText;

        [Header("CG3 Sprites")]
        [SerializeField] private Sprite baseBackSprite;
        [SerializeField] private Sprite relaxSprite;
        [SerializeField] private Sprite shySprite;
        [SerializeField] private Sprite surSprite;

        [Header("Gameplay Tuning (~1-1.5 min)")]
        [SerializeField] private float targetZoneHeightNorm = 0.32f;
        [SerializeField] private float centerHalfWidthNorm = 0.07f;
        [SerializeField] private float pointerLiftAccel = 2.5f;
        [SerializeField] private float pointerGravityAccel = 1.85f;
        [SerializeField] private float maxPointerSpeed = 1.25f;
        [SerializeField] private float targetZoneSpeed = 0.12f;
        [SerializeField] private float greenProgressPerSec = 0.0156f;
        [SerializeField] private float centerProgressPerSec = 0.0264f;
        [SerializeField] private float missDecayPerSec = 0.002f;

        private enum HitZone { Miss, Green, Pink }

        // Target 2-color bar wanders gently
        private float targetBottom = 0.36f;
        private float targetDestBottom = 0.55f;
        private float targetWaitTimer = 0f;

        // Player-controlled yellow pointer
        private float pointerPos = 0.50f;
        private float pointerVelocity = 0f;

        private float progress = 0.05f;
        private HitZone currentZone = HitZone.Miss;

        private bool isCountingDown = false;
        private bool isRunning = false;
        private bool isFinishing = false;
        private Action<bool> onCompleteCallback;

        // Cached HUD elements to hide during fullscreen minigame
        private GameObject topBarCache;
        private GameObject drawerCache;
        private CanvasGroup dialogueGroupCache;
        private bool topBarWasActive;
        private bool drawerWasActive;
        private float dialoguePrevAlpha;
        private bool dialoguePrevBlocks;

        private Coroutine countdownRoutine;

        public bool IsOpen => modalRoot != null && modalRoot.activeSelf;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (modalRoot != null) modalRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void StartMinigame(Action<bool> onComplete = null)
        {
            onCompleteCallback = onComplete;
            targetBottom = 0.36f;
            targetDestBottom = 0.55f;
            targetWaitTimer = 0.8f;
            pointerPos = 0.50f;
            pointerVelocity = 0f;
            progress = 0.05f;
            currentZone = (HitZone)(-1);

            isRunning = false;
            isFinishing = false;
            isCountingDown = true;

            HideExternalUI();

            if (modalRoot != null) modalRoot.SetActive(true);
            transform.SetAsLastSibling();

            if (cgDisplayImage != null)
            {
                cgDisplayImage.enabled = true;
                cgDisplayImage.color = Color.white;
                if (baseBackSprite != null) cgDisplayImage.sprite = baseBackSprite;
            }
            if (faceReactionImage != null)
            {
                faceReactionImage.enabled = true;
                faceReactionImage.color = Color.white;
                faceReactionImage.sprite = shySprite != null ? shySprite : relaxSprite;
            }
            if (progressSlider != null) progressSlider.value = progress;
            if (reactionText != null) reactionText.text = "\"เตรียมตัวนะบอส... ตรงบ่ามันตึงไปหมดเลย\"";
            if (hintText != null) hintText.text = "คลิกเมาส์ซ้ายค้าง / Spacebar เพื่อเลี้ยงบาร์เหลืองให้อยู่ในแถบสี!";

            UpdateBarAndPointerVisuals();
            if (countdownRoutine != null) StopCoroutine(countdownRoutine);
            countdownRoutine = StartCoroutine(CountdownAndBeginRoutine());
        }

        private IEnumerator CountdownAndBeginRoutine()
        {
            if (countdownText != null) countdownText.gameObject.SetActive(true);

            for (int i = 3; i >= 1; i--)
            {
                if (countdownText != null) countdownText.text = i.ToString();
                AudioManager.Instance?.PlaySFX("click");
                yield return new WaitForSecondsRealtime(1.0f);
            }

            if (countdownText != null) countdownText.text = "เริ่ม!";
            AudioManager.Instance?.PlaySFX("notify");
            yield return new WaitForSecondsRealtime(0.45f);

            if (countdownText != null) countdownText.gameObject.SetActive(false);

            countdownRoutine = null;
            isCountingDown = false;
            isRunning = true;
            EvaluateZoneAndReaction(0f);
        }

        private void Update()
        {
            if (!isRunning || isCountingDown || isFinishing) return;

            float dt = Mathf.Min(UnityEngine.Time.unscaledDeltaTime, 0.05f);
            bool holding = (Mouse.current != null && Mouse.current.leftButton.isPressed)
                || (Keyboard.current != null && Keyboard.current.spaceKey.isPressed);

            // 1. Player controls the Yellow Pointer (Hold = up, Release = down)
            pointerVelocity += (holding ? pointerLiftAccel : -pointerGravityAccel) * dt;
            pointerVelocity = Mathf.Clamp(pointerVelocity, -maxPointerSpeed, maxPointerSpeed);
            pointerPos += pointerVelocity * dt;

            if (pointerPos <= 0.02f)
            {
                pointerPos = 0.02f;
                if (pointerVelocity < 0f) pointerVelocity = -pointerVelocity * 0.25f;
            }
            else if (pointerPos >= 0.98f)
            {
                pointerPos = 0.98f;
                if (pointerVelocity > 0f) pointerVelocity = 0f;
            }

            // 2. Target 2-Color Bar wanders gently up and down
            float maxBottom = 1f - targetZoneHeightNorm;
            if (targetWaitTimer > 0f)
            {
                targetWaitTimer -= dt;
            }
            else
            {
                targetBottom = Mathf.MoveTowards(targetBottom, targetDestBottom, targetZoneSpeed * dt);
                if (Mathf.Approximately(targetBottom, targetDestBottom))
                {
                    float minB = 0.05f;
                    float maxB = Mathf.Max(minB, maxBottom - 0.05f);
                    targetDestBottom = Mathf.Clamp(targetBottom + UnityEngine.Random.Range(-0.25f, 0.25f), minB, maxB);
                    targetWaitTimer = UnityEngine.Random.Range(1.0f, 2.2f);
                }
            }

            UpdateBarAndPointerVisuals();
            EvaluateZoneAndReaction(dt);
        }

        private void UpdateBarAndPointerVisuals()
        {
            if (trackRect == null) return;
            float trackW = trackRect.rect.width;
            if (trackW <= 1f) trackW = 760f;

            if (targetZoneRect != null)
            {
                targetZoneRect.anchoredPosition = new Vector2(targetBottom * trackW, 0f);
                targetZoneRect.sizeDelta = new Vector2(targetZoneHeightNorm * trackW, targetZoneRect.sizeDelta.y);
            }

            if (playerPointerRect != null)
            {
                playerPointerRect.anchoredPosition = new Vector2(pointerPos * trackW, 0f);
            }
        }

        private void EvaluateZoneAndReaction(float dt)
        {
            float zoneTop = targetBottom + targetZoneHeightNorm;
            float zoneCenter = targetBottom + targetZoneHeightNorm * 0.5f;

            HitZone zone;
            if (pointerPos >= targetBottom && pointerPos <= zoneTop)
            {
                zone = Mathf.Abs(pointerPos - zoneCenter) <= centerHalfWidthNorm
                    ? HitZone.Pink
                    : HitZone.Green;
            }
            else
            {
                zone = HitZone.Miss;
            }

            if (dt > 0f)
            {
                float delta = zone switch
                {
                    HitZone.Pink => centerProgressPerSec * dt,
                    HitZone.Green => greenProgressPerSec * dt,
                    _ => -missDecayPerSec * dt
                };
                progress = Mathf.Clamp01(progress + delta);
                if (progressSlider != null) progressSlider.value = progress;
            }

            if (zone != currentZone)
            {
                currentZone = zone;
                ApplyZoneVisual(zone);
            }

            if (progress >= 1.0f)
            {
                AudioManager.Instance?.PlaySFX("notify");
                if (reactionText != null) reactionText.text = "\"ขะ... ขอบใจนะบอส! เบาสบายขึ้นเยอะเลยล่ะ!\"";
                if (hintText != null) hintText.text = "นวดผ่อนคลาย 100% สำเร็จ!";
                StartCoroutine(FinishAfterDelay());
            }
        }

        private void ApplyZoneVisual(HitZone zone)
        {
            if (faceReactionImage != null)
            {
                faceReactionImage.sprite = zone switch
                {
                    HitZone.Pink => relaxSprite,
                    HitZone.Green => surSprite != null ? surSprite : relaxSprite,
                    _ => shySprite != null ? shySprite : relaxSprite
                };
            }

            if (reactionText != null)
            {
                reactionText.text = zone switch
                {
                    HitZone.Pink => "\"อ๊ะ!! ตะ... ตรงนั้นแหละ โดนจุดพอดีเลย!\"",
                    HitZone.Green => "\"อื้อออ~ สบายจัง... แต่ใกล้ไปหน่อยนะบอส\"",
                    _ => "\"อืม... ตรงบ่ายังตึงอยู่เลย กดให้โดนจุดหน่อยสิ~\""
                };
            }
        }

        private void HideExternalUI()
        {
            UIManager.Instance?.CloseAllModals();
            var canvas = transform.parent;
            if (canvas != null)
            {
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
                    drawerCache = dr.gameObject;
                    drawerWasActive = drawerCache.activeSelf;
                    drawerCache.SetActive(false);
                }
            }

            if (CCYarnDialogueUI.Instance != null)
            {
                dialogueGroupCache = CCYarnDialogueUI.Instance.GetComponent<CanvasGroup>();
                if (dialogueGroupCache != null)
                {
                    dialoguePrevAlpha = dialogueGroupCache.alpha;
                    dialoguePrevBlocks = dialogueGroupCache.blocksRaycasts;
                    dialogueGroupCache.alpha = 0f;
                    dialogueGroupCache.blocksRaycasts = false;
                }
            }
        }

        private void RestoreExternalUI()
        {
            if (topBarCache != null) topBarCache.SetActive(topBarWasActive);
            if (drawerCache != null) drawerCache.SetActive(drawerWasActive);
            if (dialogueGroupCache != null)
            {
                dialogueGroupCache.alpha = dialoguePrevAlpha;
                dialogueGroupCache.blocksRaycasts = dialoguePrevBlocks;
            }
        }

        private IEnumerator FinishAfterDelay()
        {
            isFinishing = true;
            yield return new WaitForSecondsRealtime(1.2f);
            isRunning = false;
            if (modalRoot != null) modalRoot.SetActive(false);
            RestoreExternalUI();

            var cb = onCompleteCallback;
            onCompleteCallback = null;
            cb?.Invoke(true);
        }
    }
}
