using UnityEngine;

namespace CC.Systems.Project
{
    public enum ItemType
    {
        Consumable,         // ใช้แล้วหมดไป (กาแฟ, ขนม, วัตถุดิบ)
        PermanentUpgrade,   // อัปเกรดถาวร (แท็บเล็ต, เก้าอี้, อุปกรณ์)
        Gift                // ของขวัญให้นางเอก
    }

    public enum StoreType
    {
        All,                // ทั่วไป / ทุกร้าน
        ConvenienceStore,   // มินิมาร์ทหน้าปากซอย (เครื่องดื่ม & ของกินฟื้นฟู)
        TechMall,           // ย่านไอทีมอลล์ (ฮาร์ดแวร์ & อุปกรณ์สตูดิโอ)
        CafeBakery          // คาเฟ่ & เบเกอรี่ (ของขวัญ & วัตถุดิบพรีเมียม)
    }

    [CreateAssetMenu(fileName = "NewItem", menuName = "C&C/Data/Item Definition", order = 30)]
    public class ItemDefinitionSO : ScriptableObject
    {
        [Header("General Info")]
        public string itemId;
        public string itemName;
        [TextArea(2, 3)]
        public string description;
        public Sprite icon;
        public ItemType itemType = ItemType.Consumable;
        public StoreType storeType = StoreType.All;
        public int price = 100;

        [Header("Instant Stat Effects (Consumable / Gift)")]
        [Tooltip("Fatigue reduction for Dev (positive value reduces fatigue)")]
        public float devFatigueRecovery = 0f;
        [Tooltip("Fatigue reduction for Heroine (positive value reduces fatigue)")]
        public float heroineFatigueRecovery = 0f;
        public float affectionBonus = 0f;
        public float trustBonus = 0f;
        public float houseworkSkillBonus = 0f;

        [Header("Permanent Passive Multipliers")]
        [Tooltip("Multiplier for Dev work efficiency (e.g., 0.2 = +20% progress/money)")]
        public float devEfficiencyBoost = 0f;
        [Tooltip("Multiplier for Artist work efficiency (e.g., 0.2 = +20% progress/money)")]
        public float artistEfficiencyBoost = 0f;
        [Tooltip("Reduces daily fatigue accumulation for Dev (e.g., 0.2 = 20% less fatigue)")]
        public float devFatigueReductionRate = 0f;
        [Tooltip("Reduces daily fatigue accumulation for Artist (e.g., 0.2 = 20% less fatigue)")]
        public float heroineFatigueReductionRate = 0f;

        [Header("Dev Skill & Automation Tree")]
        [Tooltip("Requires Dev to have at least this Coding Skill level to purchase (0 = no requirement)")]
        public int requiredCodingSkillLevel = 0;
        [Tooltip("When purchased, sets Dev coding skill level to this value (e.g. 2 for Gaming Keyboard, 3 for AI Copilot, 4 for Full CI/CD)")]
        public int codingSkillLevelGrant = 0;
    }
}
