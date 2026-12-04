using System.Collections.Generic;
using UnityEngine;
using CC.Systems.Time;

namespace CC.Core
{
    /// <summary>
    /// Central AudioManager for BGM (looping by phase/event) and SFX (UI, notifications, story cues).
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Sources")]
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("BGM Clips")]
        [SerializeField] private AudioClip bgmDayWork;
        [SerializeField] private AudioClip bgmNightChill;

        [Header("SFX Clips")]
        [SerializeField] private AudioClip sfxUiClick;
        [SerializeField] private AudioClip sfxNotify;
        [SerializeField] private AudioClip sfxPhoneVibrate;
        [SerializeField] private AudioClip sfxBugGlitch;
        [SerializeField] private AudioClip sfxCoin;

        [Header("Volumes")]
        [Range(0f, 1f)] [SerializeField] private float bgmVolume = 0.35f;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.70f;

        private Dictionary<string, AudioClip> sfxMap;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            // Ensure saved master / channel volumes apply even when launching gameplay scene directly
            AudioListener.volume = PlayerPrefs.GetFloat("MasterVolume", 1f);
            bgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("BgmVolume", bgmVolume));
            sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("SfxVolume", sfxVolume));

            if (bgmSource == null)
            {
                bgmSource = gameObject.AddComponent<AudioSource>();
            }
            bgmSource.loop = true;
            bgmSource.playOnAwake = false;

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
            }
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;

            bgmSource.volume = bgmVolume;
            // Keep sfxSource at 1.0f so PlayOneShot(clip, sfxVolume) does not double-attenuate volume
            sfxSource.volume = 1f;

            sfxMap = new Dictionary<string, AudioClip>(System.StringComparer.OrdinalIgnoreCase)
            {
                { "click", sfxUiClick },
                { "ui_click", sfxUiClick },
                { "notify", sfxNotify },
                { "phone_vibrate", sfxPhoneVibrate },
                { "vibrate", sfxPhoneVibrate },
                { "bug", sfxBugGlitch },
                { "glitch", sfxBugGlitch },
                { "coin", sfxCoin }
            };
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            if (Instance != this) return;
            EventBus.OnPhaseChanged += HandlePhaseChanged;
            EventBus.OnHourlyActionExecuted += HandleActionExecuted;
        }

        private void OnDisable()
        {
            EventBus.OnPhaseChanged -= HandlePhaseChanged;
            EventBus.OnHourlyActionExecuted -= HandleActionExecuted;
        }

        private void Start()
        {
            if (bgmSource != null && bgmSource.isPlaying) return;
            var phase = TimeManager.Instance != null ? TimeManager.Instance.CurrentPhase : DayPhase.Morning;
            SyncBgmWithPhase(phase);
        }

        private void HandlePhaseChanged(DayPhase phase, int day)
        {
            SyncBgmWithPhase(phase);
        }

        private void HandleActionExecuted(HourlyActionType action, string feedback)
        {
            PlaySFX("notify");
        }

        public void SetBgmVolume(float volume)
        {
            bgmVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat("BgmVolume", bgmVolume);
            PlayerPrefs.Save();
            if (bgmSource != null) bgmSource.volume = bgmVolume;
        }

        public void SetSfxVolume(float volume)
        {
            sfxVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat("SfxVolume", sfxVolume);
            PlayerPrefs.Save();
        }

        public void SyncBgmWithPhase(DayPhase phase)
        {
            AudioClip target = (phase == DayPhase.Evening || phase == DayPhase.Night)
                ? (bgmNightChill != null ? bgmNightChill : bgmDayWork)
                : bgmDayWork;
            PlayBGM(target);
        }

        public void PlayBGM(AudioClip clip)
        {
            if (bgmSource == null || clip == null) return;
            if (bgmSource.clip == clip && bgmSource.isPlaying) return;
            bgmSource.clip = clip;
            bgmSource.volume = bgmVolume;
            bgmSource.Play();
        }

        public void PlayBGMByName(string bgmName)
        {
            if (string.IsNullOrEmpty(bgmName)) return;
            string k = bgmName.Trim().ToLowerInvariant();
            if (k == "night" || k == "chill" || k == "evening") PlayBGM(bgmNightChill != null ? bgmNightChill : bgmDayWork);
            else if (k == "day" || k == "work" || k == "morning") PlayBGM(bgmDayWork);
            else if (k == "stop") bgmSource?.Stop();
        }

        public void PlaySFX(string sfxName)
        {
            if (sfxSource == null || string.IsNullOrEmpty(sfxName) || sfxMap == null) return;
            if (sfxMap.TryGetValue(sfxName.Trim(), out var clip) && clip != null)
            {
                sfxSource.PlayOneShot(clip, sfxVolume);
            }
        }
    }
}
