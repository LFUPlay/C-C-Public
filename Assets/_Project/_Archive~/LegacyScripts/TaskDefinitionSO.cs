using UnityEngine;
using CC.Core;

namespace CC.Systems.Project
{
    [CreateAssetMenu(fileName = "NewTask", menuName = "C&C/Data/Task Definition", order = 10)]
    public class TaskDefinitionSO : ScriptableObject
    {
        [Header("General Info")]
        public string taskID;
        public string taskName;
        [TextArea(2, 4)]
        public string description;
        public Sprite icon;

        [Header("Target & Category")]
        public TaskTarget target = TaskTarget.Dev;
        public TaskCategory category = TaskCategory.MainProject;

        [Header("Stat Impact")]
        [Tooltip("Fatigue cost added to the character upon performing this task")]
        [Range(0f, 100f)]
        public float fatigueCost = 15f;

        [Tooltip("Direct percentage added to Main Project Progress (0 - 100)")]
        [Range(0f, 50f)]
        public float progressYield = 5f;

        [Tooltip("Money earned from this task (e.g., for Freelance)")]
        public int moneyYield = 0;

        [Tooltip("Affection change (can be positive if caretaking/cooking together)")]
        public float affectionChange = 0f;

        [Tooltip("Housework skill experience gain (if applicable)")]
        public float houseworkSkillGain = 0f;

        [Header("Requirements / Constraints")]
        public float minAffectionRequired = 0f;
        public float minHouseworkSkillRequired = 0f;
    }
}
