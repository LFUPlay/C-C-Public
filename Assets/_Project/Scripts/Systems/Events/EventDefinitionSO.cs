using System;
using UnityEngine;
using CC.Core;

namespace CC.Systems.Events
{
    public enum FlagCompareType
    {
        Equal,
        GreaterThanOrEqual,
        LessThanOrEqual
    }

    [Serializable]
    public struct FlagCondition
    {
        public string flagKey;
        public FlagCompareType comparison;
        public int expectedValue;
    }

    [Serializable]
    public struct FlagResult
    {
        public string flagKey;
        public int valueToSet;
    }

    public enum EventRewardType
    {
        Stat = 0,               // ปรับค่าสเตตัส (Affection, PlayerFatigue, HeroineFatigue, Money, Trust, Housework)
        ProjectProgress = 1,    // เพิ่ม % ความคืบหน้าเกม
        GrantItem = 2,          // มอบไอเทม (ItemDefinitionSO - อัปเกรดถาวร หรือ Consumable หรือของขวัญ)
        StoryFlag = 3           // บันทึก Story Flag ในเซฟ
    }

    [Serializable]
    public struct EventRewardEntry
    {
        public EventRewardType rewardType;

        // For Stat
        public StatType targetStat;
        public float statAmount;

        // For GrantItem
        public CC.Systems.Project.ItemDefinitionSO targetItem;

        // For StoryFlag
        public string flagKey;
        public int flagValue;

        public EventRewardEntry(StatType stat, float amount)
        {
            this.rewardType = EventRewardType.Stat;
            this.targetStat = stat;
            this.statAmount = amount;
            this.targetItem = null;
            this.flagKey = "";
            this.flagValue = 0;
        }

        public EventRewardEntry(CC.Systems.Project.ItemDefinitionSO item)
        {
            this.rewardType = EventRewardType.GrantItem;
            this.targetStat = StatType.Affection;
            this.statAmount = 0f;
            this.targetItem = item;
            this.flagKey = "";
            this.flagValue = 0;
        }

        public EventRewardEntry(string flagKey, int flagValue)
        {
            this.rewardType = EventRewardType.StoryFlag;
            this.targetStat = StatType.Affection;
            this.statAmount = 0f;
            this.targetItem = null;
            this.flagKey = flagKey;
            this.flagValue = flagValue;
        }
    }

    [CreateAssetMenu(fileName = "NewEvent", menuName = "C&C/Data/Game Event Definition", order = 50)]
    public class EventDefinitionSO : ScriptableObject
    {
        [Header("Event Identity & Priority")]
        public string eventId;
        public string title;
        [TextArea(2, 3)]
        public string description;

        [Tooltip("Higher number = Higher evaluation priority (e.g., 100 for Emergency/Sick, 50 for Story, 10 for Daily)")]
        [Range(0, 100)]
        public int priority = 10;

        [Tooltip("If false, this event triggers only once per playthrough")]
        public bool isRepeatable = false;

        [Tooltip("If repeatable, minimum in-game days to wait before it can trigger again")]
        public int repeatCooldownDays = 2;

        [Header("Time & Phase Conditions")]
        public bool anyPhase = false;
        public DayPhase triggerPhase = DayPhase.Evening;
        public int minDay = 1;
        public int maxDay = 999;
        [Tooltip("Optional hour bounds (0 = ignore, or 8..24)")]
        public int minHour = 0;
        public int maxHour = 24;

        [Header("Progress & Stat Conditions")]
        public float minProjectProgress = 0f;
        public float maxProjectProgress = 100f;
        public float minAffection = 0f;
        public float minTrust = 0f;
        public float minHouseworkSkill = 0f;
        public float minHeroineFatigue = 0f;
        public float maxHeroineFatigue = 100f;
        public float minPlayerFatigue = 0f;
        public float maxPlayerFatigue = 100f;
        public int minMoney = int.MinValue;
        public int maxMoney = int.MaxValue;
        [Tooltip("Probability of triggering when conditions match (1.0 = 100%)")]
        [Range(0.01f, 1f)]
        public float triggerChance = 1.0f;

        [Header("Work & Activity Conditions")]
        [Tooltip("Minimum hours worked during the morning phase of the current day")]
        public int minMorningWorkHours = 0;

        [Header("Deadline Conditions (From Save Data)")]
        [Tooltip("Minimum days remaining until deadline (0 = don't check)")]
        public int minDaysRemaining = 0;
        [Tooltip("Maximum days remaining until deadline (999 = don't check, e.g. <= 5 for final rush)")]
        public int maxDaysRemaining = 999;

        [Header("Player Profile Conditions (From Save Data)")]
        public bool checkPlayerGender = false;
        public PlayerGender requiredPlayerGender = PlayerGender.Male;

        [Header("Outfit & Room Conditions (From Save Data)")]
        public CC.Systems.Character.HeroineOutfitSO requiredOutfit;
        public CC.Systems.Room.RoomDefinitionSO requiredRoom;

        [Header("Required Owned Items (From Save Data)")]
        public System.Collections.Generic.List<CC.Systems.Project.ItemDefinitionSO> requiredOwnedItems = new System.Collections.Generic.List<CC.Systems.Project.ItemDefinitionSO>();

        [Header("Prerequisite Events (Dropdown)")]
        public System.Collections.Generic.List<EventDefinitionSO> prerequisiteEvents = new System.Collections.Generic.List<EventDefinitionSO>();

        [Header("Visual Presentation (Event CG / Illustration)")]
        [Tooltip("Optional illustration or CG image to show during the event")]
        public Sprite eventIllustration;

        [Header("Prerequisite Events & Story Flags")]
        public string[] prerequisiteEventIds;
        public FlagCondition[] flagConditions;

        [Header("Yarn Narrative Content & Rewards")]
        [Tooltip("Yarn node name inside CC_Narrative.yarnproject to play when this event triggers.")]
        public string yarnNodeName;

        [Tooltip("Extensible rewards & outcomes (up to 10 entries): Stats, Items, Story Flags, Progress")]
        public System.Collections.Generic.List<EventRewardEntry> eventRewards = new System.Collections.Generic.List<EventRewardEntry>();

        public StatType rewardStat = StatType.Affection;
        public float rewardAmount = 0f;
        public FlagResult[] flagsToSetOnComplete;
    }
}
