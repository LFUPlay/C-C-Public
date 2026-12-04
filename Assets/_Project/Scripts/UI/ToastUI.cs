using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CC.Core;

namespace CC.UI
{
    /// <summary>
    /// Displays floating toast notifications for player feedback (stat gains, saves, errors, etc.).
    /// Subscribes to EventBus.OnToastRequested so gameplay systems never need direct UI dependencies.
    /// </summary>
    public class ToastUI : MonoBehaviour
    {
        public static ToastUI Instance { get; private set; }

        [SerializeField] private GameObject toastRoot;
        [SerializeField] private TextMeshProUGUI toastText;
        [SerializeField] private Image toastBackground;

        private Color defaultBgColor = new Color(0.10f, 0.14f, 0.24f, 0.92f);
        private CanvasGroup toastCanvasGroup;
        private Coroutine activeRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (toastBackground != null)
                defaultBgColor = toastBackground.color;

            if (toastText != null)
                toastText.text = string.Empty;

            if (toastRoot != null && toastRoot != gameObject)
            {
                toastRoot.SetActive(false);
            }
            else
            {
                if (!TryGetComponent(out toastCanvasGroup))
                {
                    toastCanvasGroup = gameObject.AddComponent<CanvasGroup>();
                }
                toastCanvasGroup.alpha = 0f;
                toastCanvasGroup.blocksRaycasts = false;
                toastCanvasGroup.interactable = false;
            }
            gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            if (Instance != this) return;
            EventBus.OnToastRequested += HandleToastRequested;
        }

        private void OnDisable()
        {
            EventBus.OnToastRequested -= HandleToastRequested;
        }

        private void HandleToastRequested(string message, float duration, Color? bgColor)
        {
            Show(message, duration, bgColor);
        }

        public void Show(string message, float duration = 2.5f, Color? bgColor = null)
        {
            // Toast bar disabled per UI cleanup request.
            return;
        }

        private IEnumerator ToastRoutine(float duration)
        {
            SetToastVisible(true);
            yield return new WaitForSecondsRealtime(Mathf.Max(0.2f, duration));
            SetToastVisible(false);
            activeRoutine = null;
        }

        private void SetToastVisible(bool visible)
        {
            if (toastRoot != null && toastRoot != gameObject)
            {
                toastRoot.SetActive(visible);
            }
            else if (toastCanvasGroup != null)
            {
                toastCanvasGroup.alpha = visible ? 1f : 0f;
            }
        }
    }
}
