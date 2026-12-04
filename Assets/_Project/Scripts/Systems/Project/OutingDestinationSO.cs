using System;
using System.Collections.Generic;
using UnityEngine;

namespace CC.Systems.Project
{
    public enum OutingType
    {
        Errand,         // ออกไปทำธุระ / ช้อปปิ้ง (1 ชม. เลือกระหว่าง Solo หรือ Duo)
        AllDayDate      // ออกไปเที่ยวทั้งวัน (ต้องชวนก่อน 10:00 น. ข้ามเวลาถึง 19:00 น.)
    }

    [CreateAssetMenu(fileName = "NewOutingDestination", menuName = "C&C/Data/Outing Destination", order = 35)]
    public class OutingDestinationSO : ScriptableObject
    {
        [Header("General Identity")]
        public string destinationId;
        public string destinationName;
        public OutingType outingType = OutingType.Errand;
        [TextArea(2, 4)]
        public string description;
        public string atmosphereText;

        [Header("Visuals")]
        public Sprite thumbnailIcon;
        public Sprite backgroundIllustration;

        [Header("City Map")]
        [Tooltip("Normalized position (0..1) on the City Map viewport. X = left-to-right, Y = bottom-to-top.")]
        public Vector2 mapPosition = new Vector2(0.5f, 0.5f);
        [Tooltip("Short display label shown below the map pin (falls back to destinationName if empty).")]
        public string shortMapLabel;
        [Tooltip("Optional emoji or short glyph shown on the map pin when mapPinIcon is null.")]
        public string mapPinEmoji;
        [Tooltip("Optional custom sprite icon for the map pin.")]
        public Sprite mapPinIcon;
        [Tooltip("Accent color for the map pin ring and badge. Alpha 0 uses default color by OutingType.")]
        public Color pinAccentColor = Color.clear;

        [Header("Store Link (For Errands)")]
        [Tooltip("If this is an errand with shopping, which store catalog is shown")]
        public StoreType associatedStore = StoreType.All;

        [Header("Costs")]
        [Tooltip("Base ticket / entrance / trip cost (e.g. $100 - $180 for dates, $0 for grocery shopping)")]
        public int baseCost = 0;
        [Tooltip("Extra transport / snack fee when Navy accompanies on errands ($30 - $50)")]
        public int companionExtraCost = 30;

        [Header("Stat Rewards & Impacts")]
        [Tooltip("Flat fatigue change for Dev (negative reduces fatigue, e.g. -5)")]
        public float devFatigueDelta = 0f;
        [Tooltip("Flat fatigue change for Heroine (negative reduces fatigue, e.g. -10)")]
        public float heroineFatigueDelta = 0f;
        [Tooltip("Fatigue reduction multiplier for Dates (e.g. 0.5f = cut fatigue by 50%)")]
        [Range(0f, 1f)] public float fatigueMultiplier = 0.5f;

        [Tooltip("Affection gained on this outing")]
        public int affectionReward = 0;
        [Tooltip("Trust gained on this outing")]
        public int trustReward = 0;
        [Tooltip("Bonus Housework/Art Insight if applicable")]
        public float artInsightBonus = 0f;

        [Header("Yarn Narrative")]
        [Tooltip("Yarn node name inside CC_Narrative.yarnproject to play during this outing.")]
        public string yarnNodeName;

        [Header("Special Highlights")]
        public string highlightTitle;
        [TextArea(2, 3)]
        public string highlightDescription;
    }
}
