using UnityEngine;
using CC.Core;
using CC.Systems.Project;

namespace CC.Systems.Stats
{
    public class StatManager : MonoBehaviour
    {
        public static StatManager Instance { get; private set; }

        [Header("Starting Stats")]
        [SerializeField] private int startingMoney = 500;
        [SerializeField] private float startingAffection = 10f;
        [SerializeField] private float startingTrust = 10f;
        [SerializeField] private float startingHouseworkSkill = 0f;

        [Header("Runtime Stats (Inspector View)")]
        [SerializeField] private int currentMoney;
        [SerializeField] private float playerFatigue;   // 0 = Fresh, 100 = Burnout/Exhausted
        [SerializeField] private float heroineFatigue;  // 0 = Fresh, 100 = Burnout/Exhausted
        [SerializeField] private float affection;       // 0 - 100
        [SerializeField] private float trust;           // 0 - 100
        [SerializeField] private float houseworkSkill;  // 0 - 100

        public const float MaxFatigue = 100f;
        public const float MaxAffection = 100f;
        public const float MaxTrust = 100f;
        public const float MaxHouseworkSkill = 100f;
        public const float BurnoutThreshold = 95f;

        public int Money => currentMoney;
        public float PlayerFatigue => playerFatigue;
        public float HeroineFatigue => heroineFatigue;
        public float Affection => affection;
        public float Trust => trust;
        public float HouseworkSkill => houseworkSkill;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            InitializeStats(broadcast: false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void InitializeStats(bool broadcast = false)
        {
            currentMoney = startingMoney;
            playerFatigue = 0f;
            heroineFatigue = 0f;
            affection = startingAffection;
            trust = startingTrust;
            houseworkSkill = startingHouseworkSkill;

            if (broadcast)
            {
                BroadcastAllStats();
            }
        }

        /// <summary>
        /// Restores all stats atomically from save data and broadcasts all values so UI always syncs,
        /// without triggering mid-load burnout events.
        /// </summary>
        public void LoadStats(int money, float pFatigue, float hFatigue, float savedAffection, float savedTrust, float savedHousework)
        {
            currentMoney = Mathf.Max(0, money);
            playerFatigue = Mathf.Clamp(pFatigue, 0f, MaxFatigue);
            heroineFatigue = Mathf.Clamp(hFatigue, 0f, MaxFatigue);
            affection = Mathf.Clamp(savedAffection, 0f, MaxAffection);
            trust = Mathf.Clamp(savedTrust, 0f, MaxTrust);
            houseworkSkill = Mathf.Clamp(savedHousework, 0f, MaxHouseworkSkill);

            BroadcastAllStats();
        }

        private void BroadcastAllStats()
        {
            EventBus.TriggerStatChanged(StatType.Money, currentMoney, currentMoney);
            EventBus.TriggerStatChanged(StatType.PlayerFatigue, playerFatigue, playerFatigue);
            EventBus.TriggerStatChanged(StatType.HeroineFatigue, heroineFatigue, heroineFatigue);
            EventBus.TriggerStatChanged(StatType.Affection, affection, affection);
            EventBus.TriggerStatChanged(StatType.Trust, trust, trust);
            EventBus.TriggerStatChanged(StatType.HouseworkSkill, houseworkSkill, houseworkSkill);
        }

        public float GetStat(StatType type)
        {
            return type switch
            {
                StatType.Money => currentMoney,
                StatType.PlayerFatigue => playerFatigue,
                StatType.HeroineFatigue => heroineFatigue,
                StatType.Affection => affection,
                StatType.Trust => trust,
                StatType.HouseworkSkill => houseworkSkill,
                StatType.ProjectProgress => ProjectManager.Instance != null ? ProjectManager.Instance.CurrentProgress : 0f,
                _ => 0f
            };
        }

        public void ModifyStat(StatType type, float delta)
        {
            if (type == StatType.ProjectProgress)
            {
                ProjectManager.Instance?.AddProgress(delta);
                return;
            }

            float oldValue = GetStat(type);
            float newValue = oldValue;
            bool crossedIntoBurnout = false;

            switch (type)
            {
                case StatType.Money:
                    currentMoney = Mathf.Max(0, currentMoney + Mathf.RoundToInt(delta));
                    newValue = currentMoney;
                    break;

                case StatType.PlayerFatigue:
                    playerFatigue = Mathf.Clamp(playerFatigue + delta, 0f, MaxFatigue);
                    newValue = playerFatigue;
                    crossedIntoBurnout = oldValue < BurnoutThreshold && newValue >= BurnoutThreshold;
                    break;

                case StatType.HeroineFatigue:
                    heroineFatigue = Mathf.Clamp(heroineFatigue + delta, 0f, MaxFatigue);
                    newValue = heroineFatigue;
                    crossedIntoBurnout = oldValue < BurnoutThreshold && newValue >= BurnoutThreshold;
                    break;

                case StatType.Affection:
                    affection = Mathf.Clamp(affection + delta, 0f, MaxAffection);
                    newValue = affection;
                    break;

                case StatType.Trust:
                    trust = Mathf.Clamp(trust + delta, 0f, MaxTrust);
                    newValue = trust;
                    break;

                case StatType.HouseworkSkill:
                    houseworkSkill = Mathf.Clamp(houseworkSkill + delta, 0f, MaxHouseworkSkill);
                    newValue = houseworkSkill;
                    break;
            }

            if (!Mathf.Approximately(oldValue, newValue))
            {
                EventBus.TriggerStatChanged(type, oldValue, newValue);
                if (crossedIntoBurnout)
                {
                    EventBus.TriggerStatBurnout(type);
                }
            }
        }

        public bool IsBurnout(TaskTarget target)
        {
            return target switch
            {
                TaskTarget.Dev => playerFatigue >= BurnoutThreshold,
                TaskTarget.Artist => heroineFatigue >= BurnoutThreshold,
                TaskTarget.Both => playerFatigue >= BurnoutThreshold || heroineFatigue >= BurnoutThreshold,
                _ => false
            };
        }

        /// <summary>
        /// Night rest recovery calculation
        /// </summary>
        public void ApplyNightRest(float devRecovery = 50f, float artistRecovery = 50f)
        {
            ModifyStat(StatType.PlayerFatigue, -devRecovery);
            ModifyStat(StatType.HeroineFatigue, -artistRecovery);
        }
    }
}
