using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using CC.Core;
using CC.Systems.Time;

namespace CC.Systems.Environment
{
    /// <summary>
    /// Controls dynamic ambient room lighting and mood tints according to DayPhase / Hour.
    /// Smoothly transitions between Morning, Afternoon, Evening, and Night.
    /// </summary>
    public class DayNightAtmosphereController : MonoBehaviour
    {
        public static DayNightAtmosphereController Instance { get; private set; }

        [Header("Overlay Image")]
        [SerializeField] private Image atmosphereOverlay;
        [SerializeField] private Image sunbeamOverlay;

        [Header("Phase Ambient Colors")]
        [SerializeField] private Color morningColor   = new Color(1.00f, 0.90f, 0.68f, 0.20f); // Warm morning sun
        [SerializeField] private Color afternoonColor = new Color(0.88f, 0.95f, 1.00f, 0.16f); // Clear daylight
        [SerializeField] private Color eveningColor   = new Color(1.00f, 0.52f, 0.28f, 0.30f); // Sunset golden amber
        [SerializeField] private Color nightColor     = new Color(0.10f, 0.06f, 0.25f, 0.42f); // Deep cozy night

        [Header("Phase Sunbeam Strengths")]
        [SerializeField] private float morningSunbeam = 0.25f;
        [SerializeField] private float afternoonSunbeam = 0.18f;
        [SerializeField] private float eveningSunbeam = 0.35f;
        [SerializeField] private float nightSunbeam = 0.00f;

        [Header("Transition Settings")]
        [SerializeField] private float transitionDuration = 1.4f;

        private Coroutine activeTransitionCoroutine;
        private DayPhase currentPhase = DayPhase.Morning;

        public DayPhase CurrentPhase => currentPhase;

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
            EventBus.OnHourChanged += HandleHourChanged;
            EventBus.OnPhaseChanged += HandlePhaseChanged;
        }

        private void OnDisable()
        {
            EventBus.OnHourChanged -= HandleHourChanged;
            EventBus.OnPhaseChanged -= HandlePhaseChanged;
        }

        private void Start()
        {
            var timeMgr = TimeManager.Instance;
            currentPhase = timeMgr != null ? timeMgr.CurrentPhase : DayPhase.Morning;
            ApplyPhaseImmediate(currentPhase);
        }

        private void HandleHourChanged(int hour, DayPhase phase)
        {
            if (phase != currentPhase)
            {
                TransitionToPhase(phase);
            }
        }

        private void HandlePhaseChanged(DayPhase newPhase, int day)
        {
            TransitionToPhase(newPhase);
        }

        public void TransitionToPhase(DayPhase newPhase)
        {
            currentPhase = newPhase;
            if (activeTransitionCoroutine != null) StopCoroutine(activeTransitionCoroutine);
            activeTransitionCoroutine = StartCoroutine(AnimatePhaseTransition(newPhase));
        }

        public void ApplyPhaseImmediate(DayPhase phase)
        {
            currentPhase = phase;
            if (activeTransitionCoroutine != null) StopCoroutine(activeTransitionCoroutine);

            Color targetColor = GetColorForPhase(phase);
            float targetBeam = GetSunbeamForPhase(phase);

            if (atmosphereOverlay != null)
            {
                atmosphereOverlay.color = targetColor;
                atmosphereOverlay.gameObject.SetActive(true);
            }

            if (sunbeamOverlay != null)
            {
                var beamCol = sunbeamOverlay.color;
                beamCol.a = targetBeam;
                sunbeamOverlay.color = beamCol;
                sunbeamOverlay.gameObject.SetActive(targetBeam > 0.01f);
            }
        }

        private IEnumerator AnimatePhaseTransition(DayPhase targetPhase)
        {
            Color startColor = atmosphereOverlay != null ? atmosphereOverlay.color : Color.clear;
            Color endColor = GetColorForPhase(targetPhase);

            float startBeam = sunbeamOverlay != null ? sunbeamOverlay.color.a : 0f;
            float endBeam = GetSunbeamForPhase(targetPhase);

            if (sunbeamOverlay != null && (startBeam > 0.01f || endBeam > 0.01f))
            {
                sunbeamOverlay.gameObject.SetActive(true);
            }

            float elapsed = 0f;
            while (elapsed < transitionDuration)
            {
                elapsed += UnityEngine.Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / transitionDuration);
                float smoothT = Mathf.SmoothStep(0f, 1f, t);

                if (atmosphereOverlay != null)
                {
                    atmosphereOverlay.color = Color.Lerp(startColor, endColor, smoothT);
                }

                if (sunbeamOverlay != null)
                {
                    var beamCol = sunbeamOverlay.color;
                    beamCol.a = Mathf.Lerp(startBeam, endBeam, smoothT);
                    sunbeamOverlay.color = beamCol;
                }

                yield return null;
            }

            if (atmosphereOverlay != null) atmosphereOverlay.color = endColor;
            if (sunbeamOverlay != null)
            {
                var beamCol = sunbeamOverlay.color;
                beamCol.a = endBeam;
                sunbeamOverlay.color = beamCol;
                sunbeamOverlay.gameObject.SetActive(endBeam > 0.01f);
            }

            activeTransitionCoroutine = null;
        }

        private Color GetColorForPhase(DayPhase phase)
        {
            switch (phase)
            {
                case DayPhase.Morning: return morningColor;
                case DayPhase.Work:    return afternoonColor;
                case DayPhase.Evening: return eveningColor;
                case DayPhase.Night:   return nightColor;
                default:               return morningColor;
            }
        }

        private float GetSunbeamForPhase(DayPhase phase)
        {
            switch (phase)
            {
                case DayPhase.Morning: return morningSunbeam;
                case DayPhase.Work:    return afternoonSunbeam;
                case DayPhase.Evening: return eveningSunbeam;
                case DayPhase.Night:   return nightSunbeam;
                default:               return 0f;
            }
        }
    }
}
