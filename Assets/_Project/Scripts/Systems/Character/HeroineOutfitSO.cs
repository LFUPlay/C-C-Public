using UnityEngine;
using CC.Core;

namespace CC.Systems.Character
{
    [CreateAssetMenu(fileName = "NewOutfit", menuName = "C&C/Data/Heroine Outfit", order = 60)]
    public class HeroineOutfitSO : ScriptableObject
    {
        [Header("Outfit Identity")]
        public string outfitId;
        public string outfitName;
        [TextArea(2, 3)]
        public string description;
        public Sprite previewIcon;

        [Header("Visual Representation")]
        public Color clothesColor = new Color(1.0f, 0.55f, 0.65f); // Primary clothes color
        public Color accentColor = new Color(0.95f, 0.95f, 1.0f);   // Collar / ribbon / trim color

        [Header("Outfit Perks / Passive Buffs")]
        [Tooltip("Reduces fatigue accumulation while wearing this outfit (e.g., 0.15 = 15%)")]
        public float fatigueReductionRate = 0f;
        [Tooltip("Bonus to housework success rate while wearing this outfit (e.g., 0.20 = 20%)")]
        public float houseworkSuccessBonus = 0f;
        [Tooltip("Daily affection bonus simply for letting her wear her favorite outfit")]
        public float dailyAffectionBonus = 0f;

        [Header("Default Dressing Habits")]
        public bool autoEquipAtNight = false; // e.g., Pajamas automatically at night
        public bool autoEquipWhenCooking = false; // e.g., Apron
    }
}
