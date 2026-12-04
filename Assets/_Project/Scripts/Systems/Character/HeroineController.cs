using System.Collections.Generic;
using UnityEngine;
using CC.Core;
using CC.Systems.Room;
using CC.Systems.Stats;
using CC.Systems.SaveLoad;

namespace CC.Systems.Character
{
    public class HeroineController : MonoBehaviour
    {
        public static HeroineController Instance { get; private set; }

        [Header("State")]
        [SerializeField] private HeroineState currentState = HeroineState.Idle;
        [SerializeField] private string currentActivityDescription = "กำลังยืนพักผ่อน";

        [Header("Clumsy Incident Info")]
        [SerializeField] private bool hasActiveIncident = false;
        [SerializeField] private ClumsyIncidentType activeIncidentType;
        [SerializeField] private string incidentPrompt = string.Empty;

        [Header("Visual References & Outfits")]
        [SerializeField] private MeshRenderer bodyRenderer;
        [SerializeField] private EmotionBubbleController emotionBubble;
        [SerializeField] private HeroineOutfitSO currentOutfit;
        [SerializeField] private List<HeroineOutfitSO> availableOutfits = new List<HeroineOutfitSO>();

        private MaterialPropertyBlock bodyPropBlock;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");

        public HeroineState CurrentState => currentState;
        public string CurrentActivityDescription => currentActivityDescription;
        public bool HasActiveIncident => hasActiveIncident;
        public string IncidentPrompt => incidentPrompt;
        public ClumsyIncidentType ActiveIncidentType => activeIncidentType;
        public HeroineOutfitSO CurrentOutfit => currentOutfit;
        public EmotionBubbleController EmotionBubble => emotionBubble;
        public IReadOnlyList<HeroineOutfitSO> AvailableOutfits => availableOutfits;

        public bool IsSick => StatManager.Instance != null
            ? StatManager.Instance.HeroineFatigue >= StatManager.BurnoutThreshold
            : currentState == HeroineState.BurnoutExhausted;
        public bool IsSleeping => currentState == HeroineState.SleepingInBed;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            ReloadAllOutfits();
            if (currentOutfit == null)
            {
                EquipOutfitById("outfit_casual");
            }

            if (emotionBubble == null)
            {
                emotionBubble = GetComponentInChildren<EmotionBubbleController>();
            }
        }

        public void ResetForNewGame()
        {
            hasActiveIncident = false;
            incidentPrompt = string.Empty;
            currentState = HeroineState.Idle;
            currentActivityDescription = "เตรียมตัวเริ่มวันใหม่";
            emotionBubble?.HideEmotion();
            EquipOutfitById("outfit_casual");
        }

        public void ClearIncidentOnLoad()
        {
            hasActiveIncident = false;
            incidentPrompt = string.Empty;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ReloadAllOutfits()
        {
            availableOutfits = ResourceDatabase.LoadAll<HeroineOutfitSO>("Outfits");
        }

        public bool EquipOutfitById(string outfitId)
        {
            if (string.IsNullOrEmpty(outfitId)) return false;
            if (availableOutfits.Count == 0) ReloadAllOutfits();

            var found = availableOutfits.Find(o => o != null && string.Equals(o.outfitId, outfitId, System.StringComparison.OrdinalIgnoreCase));
            if (found != null)
            {
                EquipOutfit(found);
                return true;
            }
            return false;
        }

        public void EquipOutfit(HeroineOutfitSO outfit)
        {
            if (outfit == null) return;
            currentOutfit = outfit;

            if (bodyRenderer != null)
            {
                bodyPropBlock ??= new MaterialPropertyBlock();
                bodyRenderer.GetPropertyBlock(bodyPropBlock);
                bodyPropBlock.SetColor(BaseColorId, outfit.clothesColor);
                bodyPropBlock.SetColor(LegacyColorId, outfit.clothesColor);
                bodyRenderer.SetPropertyBlock(bodyPropBlock);
            }

            var saveMgr = SaveManager.Instance;
            if (saveMgr != null && saveMgr.CurrentData != null && saveMgr.CurrentData.progression != null)
            {
                saveMgr.CurrentData.progression.currentOutfitId = outfit.outfitId;
            }

            Debug.Log($"[HeroineController] นางเอกเปลี่ยนชุดเป็น: {outfit.outfitName}");
        }

        private void OnEnable()
        {
            if (Instance != this) return;
            EventBus.OnPhaseChanged += HandlePhaseChanged;
            EventBus.OnStatBurnout += HandleStatBurnout;
            EventBus.OnStatChanged += HandleStatChanged;
        }

        private void OnDisable()
        {
            EventBus.OnPhaseChanged -= HandlePhaseChanged;
            EventBus.OnStatBurnout -= HandleStatBurnout;
            EventBus.OnStatChanged -= HandleStatChanged;
        }

        private void HandleStatChanged(StatType type, float oldVal, float newVal)
        {
            if (type == StatType.HeroineFatigue && currentState == HeroineState.BurnoutExhausted && newVal < StatManager.BurnoutThreshold)
            {
                SetState(HeroineState.RelaxingOnSofa);
                HeroineStageDisplay.Instance?.ResetExpressionToDefault();
            }
        }

        public void MoveToSpot(RoomSpotType spotType, HeroineState nextState, string activityDesc)
        {
            currentState = nextState;
            currentActivityDescription = activityDesc;

            bool shouldBeAtSofa = (spotType != RoomSpotType.BedroomBed && nextState != HeroineState.SleepingInBed);
            HeroineStageDisplay.Instance?.SetPose(shouldBeAtSofa);
        }

        public void SetState(HeroineState newState)
        {
            currentState = newState;

            switch (newState)
            {
                case HeroineState.WorkingAtDesk:
                    currentActivityDescription = "กำลังตั้งใจวาดสไปรต์ตัวละครหน้าจอ";
                    break;
                case HeroineState.Cooking:
                    currentActivityDescription = "กำลังพยายามทำอาหารเย็นในครัว";
                    break;
                case HeroineState.Cleaning:
                    currentActivityDescription = "กำลังช่วยกวาดถูทำความสะอาดบ้าน";
                    break;
                case HeroineState.RelaxingOnSofa:
                    currentActivityDescription = "นั่งพักผ่อนสบายๆ บนโซฟา";
                    break;
                case HeroineState.SleepingInBed:
                    currentActivityDescription = "นอนหลับพักผ่อนอย่างอบอุ่นบนเตียง";
                    break;
                case HeroineState.BurnoutExhausted:
                    currentActivityDescription = "หมดแรง... เหนื่อยล้าสะสมจนฟุบหลับไป";
                    break;
                case HeroineState.ClumsyIncident:
                    currentActivityDescription = "เกิดอุบัติเหตุซุ่มซ่าม! กำลังทำตัวไม่ถูก";
                    break;
                case HeroineState.Idle:
                    currentActivityDescription = "กำลังยืนมองรอบๆ ห้อง";
                    break;
            }
        }

        private void HandlePhaseChanged(DayPhase newPhase, int currentDay)
        {
            if (hasActiveIncident)
            {
                hasActiveIncident = false;
            }

            bool isLoading = SaveManager.Instance != null && SaveManager.Instance.IsLoading;
            var statMgr = StatManager.Instance;
            bool isBurntOut = statMgr != null && statMgr.IsBurnout(TaskTarget.Artist);

            if (isBurntOut)
            {
                MoveToSpot(RoomSpotType.LivingSofa, HeroineState.BurnoutExhausted, "หมดแรง เหนื่อยสะสม");
                return;
            }

            switch (newPhase)
            {
                case DayPhase.Morning:
                    emotionBubble?.HideEmotion();
                    if (!isLoading)
                    {
                        EquipOutfitById("outfit_casual");
                    }
                    MoveToSpot(RoomSpotType.LivingSofa, HeroineState.Idle, "เตรียมตัวเริ่มวันใหม่");
                    break;

                case DayPhase.Work:
                    emotionBubble?.HideEmotion();
                    MoveToSpot(RoomSpotType.ArtistDesk, HeroineState.WorkingAtDesk, "นั่งทำงานกราฟิก");
                    break;

                case DayPhase.Evening:
                    emotionBubble?.HideEmotion();
                    bool returnedFromDateToday = CC.Systems.Project.OutingManager.Instance != null
                        && CC.Systems.Time.TimeManager.Instance != null
                        && CC.Systems.Project.OutingManager.Instance.LastDateDay == CC.Systems.Time.TimeManager.Instance.CurrentDay;
                    if (isLoading || returnedFromDateToday)
                    {
                        MoveToSpot(RoomSpotType.LivingSofa, HeroineState.RelaxingOnSofa, "พักผ่อนช่วงเย็น");
                    }
                    else
                    {
                        EvaluateEveningHousework();
                    }
                    break;

                case DayPhase.Night:
                    if (!isLoading)
                    {
                        TryAutoEquipOutfit(o => o.autoEquipAtNight);
                    }
                    MoveToSpot(RoomSpotType.BedroomBed, HeroineState.SleepingInBed, "เข้านอนพักผ่อน");
                    emotionBubble?.ShowEmotion(EmotionType.Sleeping, 0f);
                    break;
            }
        }

        private void TryAutoEquipOutfit(System.Predicate<HeroineOutfitSO> predicate)
        {
            if (availableOutfits == null || availableOutfits.Count == 0) return;
            var target = availableOutfits.Find(o => o != null && predicate(o));
            if (target != null && target != currentOutfit)
            {
                EquipOutfit(target);
            }
        }

        private void EvaluateEveningHousework()
        {
            var statMgr = StatManager.Instance;
            float houseworkSkill = statMgr != null ? statMgr.HouseworkSkill : 0f;
            float outfitBonusPct = currentOutfit != null ? currentOutfit.houseworkSuccessBonus * 100f : 0f;

            // Clumsy chance: starts at 60%, decreases with HouseworkSkill & outfit bonus (min 10%)
            float clumsyChance = Mathf.Clamp(60f - (houseworkSkill * 0.5f) - outfitBonusPct, 10f, 60f);
            bool willFail = Random.Range(0f, 100f) < clumsyChance;

            if (willFail)
            {
                hasActiveIncident = true;
                int incidentCount = System.Enum.GetValues(typeof(ClumsyIncidentType)).Length;
                activeIncidentType = (ClumsyIncidentType)Random.Range(0, incidentCount);

                RoomSpotType targetSpot = activeIncidentType switch
                {
                    ClumsyIncidentType.SpilledDrink => RoomSpotType.LivingSofa,
                    ClumsyIncidentType.DroppedDishes => RoomSpotType.KitchenStove,
                    ClumsyIncidentType.BurntFood => RoomSpotType.KitchenStove,
                    _ => RoomSpotType.ArtistDesk
                };

                incidentPrompt = activeIncidentType switch
                {
                    ClumsyIncidentType.SpilledDrink => "ทำเครื่องดื่มหกใส่พื้นและเสื้อผ้าจนเปียกโชก!",
                    ClumsyIncidentType.DroppedDishes => "ทำจานหลุดมือตกกระทบพื้น เกือบโดนเศษจานบาด!",
                    ClumsyIncidentType.BurntFood => "เผลอเปิดไฟแรงจนอาหารในกระทะไหม้ ควันโขมง!",
                    _ => "สะดุดสายไฟแท็บเล็ตจนล้มลงกับพื้น!"
                };

                MoveToSpot(targetSpot, HeroineState.ClumsyIncident, incidentPrompt);
                emotionBubble?.ShowEmotion(EmotionType.Shocked, 0f);
                EventBus.TriggerClumsyIncident(incidentPrompt, ClumsySeverity.Minor);
            }
            else
            {
                MoveToSpot(RoomSpotType.KitchenStove, HeroineState.Cooking, "ทำอาหารเย็นอย่างราบรื่น");
                emotionBubble?.ShowEmotion(EmotionType.Happy, 2.5f);
            }
        }

        private void HandleStatBurnout(StatType type)
        {
            if (type == StatType.HeroineFatigue)
            {
                MoveToSpot(RoomSpotType.LivingSofa, HeroineState.BurnoutExhausted, "หมดแรงจนฟุบลงไป");
                emotionBubble?.ShowEmotion(EmotionType.Tired, 0f);
            }
        }

        public void ResolveIncidentHelpClean()
        {
            if (!hasActiveIncident) return;

            hasActiveIncident = false;
            var statMgr = StatManager.Instance;
            if (statMgr != null)
            {
                statMgr.ModifyStat(StatType.Affection, 3f);
                statMgr.ModifyStat(StatType.Trust, 2f);
                statMgr.ModifyStat(StatType.HouseworkSkill, 2f);
            }

            SetState(HeroineState.Idle);
            currentActivityDescription = "ช่วยกันเก็บกวาดเรียบร้อย เธอรู้สึกซาบซึ้งใจมาก";
            emotionBubble?.ShowEmotion(EmotionType.Happy, 3.0f);
            EventBus.TriggerCaretakingActionResolved("ช่วยเก็บกวาดและแก้ปัญหา");
        }

        public void ResolveIncidentComfort()
        {
            if (!hasActiveIncident) return;

            hasActiveIncident = false;
            var statMgr = StatManager.Instance;
            if (statMgr != null)
            {
                statMgr.ModifyStat(StatType.Affection, 4f);
                statMgr.ModifyStat(StatType.Trust, 3f);
                statMgr.ModifyStat(StatType.HeroineFatigue, -5f);
            }

            SetState(HeroineState.RelaxingOnSofa);
            currentActivityDescription = "คุณลูบหัวและปลอบโยนเธอจนเริ่มยิ้มออก";
            emotionBubble?.ShowEmotion(EmotionType.Love, 3.5f);
            EventBus.TriggerCaretakingActionResolved("ปลอบโยนและให้กำลังใจ");
        }
    }
}
