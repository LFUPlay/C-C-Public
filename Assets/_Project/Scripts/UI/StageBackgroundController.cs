using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CC.Core;
using CC.Systems.Time;
using CC.Systems.Actions;

namespace CC.UI
{
    public enum CondoAngle
    {
        MainInterior,
        FromDesk,
        Living,
        Bedroom,
        Balcony,
        TowardsExit,
        Corridor,
        Bathroom
    }

    [Serializable]
    public struct CondoAngleSprites
    {
        public CondoAngle angle;
        public Sprite morning;
        public Sprite day;
        public Sprite evening;
        public Sprite night;

        public Sprite GetForPhase(DayPhase phase)
        {
            return phase switch
            {
                DayPhase.Morning => morning != null ? morning : day,
                DayPhase.Work => day != null ? day : morning,
                DayPhase.Evening => evening != null ? evening : day,
                DayPhase.Night => night != null ? night : evening,
                _ => morning != null ? morning : day
            };
        }
    }

    /// <summary>
    /// Controls the StageBackground image across 8 Condo camera angles x 4 time-of-day lighting variants.
    /// Automatically follows DayPhase and HourlyActions, and supports temporary overrides via Yarn &lt;&lt;bg&gt;&gt;.
    /// </summary>
    public class StageBackgroundController : MonoBehaviour
    {
        public static StageBackgroundController Instance { get; private set; }

        [Header("Target Image")]
        [SerializeField] private Image targetImage;
        [SerializeField] private Image fadeOverlay;
        [SerializeField] private float fadeHalfDuration = 0.22f;

        [Header("Condo Angle Sets (8 Angles x 4 Phases)")]
        [SerializeField] private List<CondoAngleSprites> angleSets = new List<CondoAngleSprites>();

        [Header("Runtime State")]
        [SerializeField] private CondoAngle currentAngle = CondoAngle.MainInterior;
        private bool isLockedByDialogue = false;
        private bool isLightsOff = false;
        private Coroutine fadeRoutine;

        private bool hasAppliedOnce = false;
        private CondoAngle lastAppliedAngle;
        private DayPhase lastAppliedPhase;
        private bool lastAppliedLightsOff;

        public CondoAngle CurrentAngle => currentAngle;
        public event Action<CondoAngle> OnAngleChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            if (targetImage == null)
            {
                targetImage = GetComponent<Image>();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            if (Instance != this) return;
            EventBus.OnPhaseChanged += HandlePhaseChanged;
            EventBus.OnHourChanged += HandleHourChanged;
            EventBus.OnDayChanged += HandleDayChanged;
            EventBus.OnHourlyActionExecuted += HandleActionExecuted;
        }

        private void OnDisable()
        {
            EventBus.OnPhaseChanged -= HandlePhaseChanged;
            EventBus.OnHourChanged -= HandleHourChanged;
            EventBus.OnDayChanged -= HandleDayChanged;
            EventBus.OnHourlyActionExecuted -= HandleActionExecuted;
        }

        private void Start()
        {
            if (!isLockedByDialogue)
            {
                SyncWithPhase(GetCurrentPhase(), force: true);
            }
        }

        private void HandleDayChanged(int day, int daysRemaining)
        {
            isLightsOff = false;
            if (!isLockedByDialogue)
            {
                SyncWithPhase(GetCurrentPhase());
            }
        }

        private void HandlePhaseChanged(DayPhase phase, int day)
        {
            if (phase != DayPhase.Night) isLightsOff = false;
            if (!isLockedByDialogue)
            {
                SyncWithPhase(phase);
            }
        }

        private void HandleHourChanged(int hour, DayPhase phase)
        {
            if (!isLockedByDialogue)
            {
                SyncWithPhase(phase);
            }
        }

        private void HandleActionExecuted(HourlyActionType action, string feedback)
        {
            if (isLockedByDialogue)
            {
                PlayTransitionFade(null);
                return;
            }

            isLightsOff = false;
            CondoAngle nextAngle = action switch
            {
                HourlyActionType.DevelopGame => CondoAngle.FromDesk,
                HourlyActionType.Freelance => CondoAngle.FromDesk,
                HourlyActionType.RestAndTea => CondoAngle.Living,
                HourlyActionType.Chat => currentAngle,
                HourlyActionType.Skinship => CondoAngle.Bedroom,
                HourlyActionType.SpecialNight => CondoAngle.Bedroom,
                _ => currentAngle
            };
            PlayTransitionFade(() =>
            {
                if (!isLockedByDialogue)
                {
                    SetAngle(nextAngle, lockForDialogue: false);
                }
            });
        }

        public void PlayTransitionFade(Action onMidFade)
        {
            if (fadeRoutine != null)
            {
                StopCoroutine(fadeRoutine);
                fadeRoutine = null;
            }
            if (fadeOverlay != null)
            {
                fadeOverlay.color = new Color(0f, 0f, 0f, 0f);
                fadeOverlay.gameObject.SetActive(false);
            }
            onMidFade?.Invoke();
        }

        private IEnumerator FadeRoutine(Action onMidFade)
        {
            fadeOverlay.gameObject.SetActive(true);
            float t = 0f;
            while (t < fadeHalfDuration)
            {
                t += UnityEngine.Time.unscaledDeltaTime;
                float a = Mathf.Clamp01(t / fadeHalfDuration);
                fadeOverlay.color = new Color(0f, 0f, 0f, a);
                yield return null;
            }
            fadeOverlay.color = Color.black;

            onMidFade?.Invoke();

            t = 0f;
            float outDur = fadeHalfDuration * 1.3f;
            while (t < outDur)
            {
                t += UnityEngine.Time.unscaledDeltaTime;
                float a = 1f - Mathf.Clamp01(t / outDur);
                fadeOverlay.color = new Color(0f, 0f, 0f, a);
                yield return null;
            }
            fadeOverlay.color = new Color(0f, 0f, 0f, 0f);
            fadeOverlay.gameObject.SetActive(false);
            fadeRoutine = null;
        }

        public void SyncWithPhase(DayPhase phase, bool force = false)
        {
            int hour = TimeManager.Instance != null ? TimeManager.Instance.CurrentHour : 8;
            if (hour < 10)
            {
                currentAngle = CondoAngle.Living;
            }
            else if (hour < 16)
            {
                currentAngle = CondoAngle.FromDesk;
            }
            else if (hour < 20)
            {
                currentAngle = CondoAngle.Living;
            }
            else
            {
                currentAngle = CondoAngle.Bedroom;
            }
            ApplyVisual(phase, force);
        }

        public void SetAngle(CondoAngle angle, bool lockForDialogue = false)
        {
            currentAngle = angle;
            if (lockForDialogue) isLockedByDialogue = true;
            ApplyVisual(GetCurrentPhase(), force: true);
        }

        public void SetAngleByName(string angleName, bool lockForDialogue = true)
        {
            if (string.IsNullOrWhiteSpace(angleName)) return;

            string key = angleName.Trim().ToLowerInvariant();
            if (key == "auto" || key == "reset")
            {
                ReleaseDialogueLock();
                return;
            }

            if (key == "dark" || key == "lightsoff")
            {
                isLightsOff = true;
                if (lockForDialogue) isLockedByDialogue = true;
                ApplyVisual(GetCurrentPhase(), force: true);
                return;
            }

            isLightsOff = false;
            CondoAngle parsed = key switch
            {
                "main" or "maininterior" or "studio" => CondoAngle.MainInterior,
                "desk" or "fromdesk" => CondoAngle.FromDesk,
                "living" or "sofa" => CondoAngle.Living,
                "bed" or "bedroom" => CondoAngle.Bedroom,
                "balcony" => CondoAngle.Balcony,
                "exit" or "towardsexit" or "door" => CondoAngle.TowardsExit,
                "corridor" or "hallway" => CondoAngle.Corridor,
                "bath" or "bathroom" => CondoAngle.Bathroom,
                _ => currentAngle
            };
            SetAngle(parsed, lockForDialogue);
        }

        public void ReleaseDialogueLock()
        {
            isLockedByDialogue = false;
            isLightsOff = false;
            SyncWithPhase(GetCurrentPhase(), force: true);
        }

        private DayPhase GetCurrentPhase()
        {
            return TimeManager.Instance != null ? TimeManager.Instance.CurrentPhase : DayPhase.Morning;
        }

        private void ApplyVisual(DayPhase phase, bool force = false)
        {
            if (targetImage == null) return;

            if (!force && hasAppliedOnce &&
                lastAppliedAngle == currentAngle &&
                lastAppliedPhase == phase &&
                lastAppliedLightsOff == isLightsOff)
            {
                return;
            }

            hasAppliedOnce = true;
            lastAppliedAngle = currentAngle;
            lastAppliedPhase = phase;
            lastAppliedLightsOff = isLightsOff;

            for (int i = 0; i < angleSets.Count; i++)
            {
                if (angleSets[i].angle == currentAngle)
                {
                    Sprite sp = angleSets[i].GetForPhase(phase);
                    if (sp != null)
                    {
                        targetImage.sprite = sp;
                    }
                    break;
                }
            }

            targetImage.color = isLightsOff
                ? new Color(0.45f, 0.48f, 0.62f, 1f)
                : Color.white;

            OnAngleChanged?.Invoke(currentAngle);
        }
    }
}
