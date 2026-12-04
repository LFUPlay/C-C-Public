using System.Collections.Generic;
using UnityEngine;
using CC.Core;
using CC.Systems.Stats;
using CC.Systems.Time;

namespace CC.Systems.Events
{
    public class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instance { get; private set; }

        public static event System.Action<DialogueNodeSO> OnDialogueStarted;
        public static event System.Action<int, DialogueChoice> OnChoiceSelected;
        public static event System.Action OnDialogueClosed;

        [Header("Dialogue Pool")]
        [SerializeField] private List<DialogueNodeSO> dialoguePool = new List<DialogueNodeSO>();

        [Header("Runtime State")]
        [SerializeField] private bool isDialogueActive = false;
        [SerializeField] private DialogueNodeSO currentNode;
        [SerializeField] private string currentResponseText = string.Empty;
        [SerializeField] private bool hasAnswered = false;

        public bool IsDialogueActive => isDialogueActive;
        public DialogueNodeSO CurrentNode => currentNode;
        public string CurrentResponseText => currentResponseText;
        public bool HasAnswered => hasAnswered;
        public IReadOnlyList<DialogueNodeSO> DialoguePool => dialoguePool;

        public string FormattedDialogueText => currentNode != null ? CC.Utilities.TextFormatter.Format(currentNode.dialogueText) : string.Empty;
        public string FormattedSpeakerName => currentNode != null ? CC.Utilities.TextFormatter.Format(currentNode.speakerName) : string.Empty;

        public string GetFormattedChoiceText(int index)
        {
            if (currentNode == null || currentNode.choices == null || index < 0 || index >= currentNode.choices.Length) return string.Empty;
            return CC.Utilities.TextFormatter.Format(currentNode.choices[index].choiceText);
        }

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

        public void StartDialogue(DialogueNodeSO node)
        {
            if (node == null) return;

            currentNode = node;
            isDialogueActive = true;
            hasAnswered = false;
            currentResponseText = string.Empty;

            Debug.Log($"[DialogueManager] 💬 Started dialogue: {node.dialogueId} ({node.speakerName})");
            OnDialogueStarted?.Invoke(node);
        }

        public void SelectChoice(int choiceIndex)
        {
            if (!isDialogueActive || currentNode == null || currentNode.choices == null) return;
            if (choiceIndex < 0 || choiceIndex >= currentNode.choices.Length) return;

            var choice = currentNode.choices[choiceIndex];
            currentResponseText = CC.Utilities.TextFormatter.Format(choice.heroineResponse);
            hasAnswered = true;

            // Apply reward stat (both positive and negative values)
            if (!Mathf.Approximately(choice.rewardAmount, 0f))
            {
                var statMgr = StatManager.Instance;
                if (statMgr != null)
                {
                    statMgr.ModifyStat(choice.rewardStat, choice.rewardAmount);
                }
            }

            Debug.Log($"[DialogueManager] Selected choice '{choice.choiceText}'. Reward: {(choice.rewardAmount >= 0 ? "+" : "")}{choice.rewardAmount} {choice.rewardStat}");
            OnChoiceSelected?.Invoke(choiceIndex, choice);
        }

        public void CloseDialogue()
        {
            isDialogueActive = false;
            currentNode = null;
            hasAnswered = false;
            currentResponseText = string.Empty;
            OnDialogueClosed?.Invoke();
        }

        /// <summary>
        /// Finds an eligible dialogue from the pool matching the current phase and stat conditions.
        /// </summary>
        public bool TryTriggerContextualDialogue(DayPhase phase)
        {
            var statMgr = StatManager.Instance;
            float affection = statMgr != null ? statMgr.Affection : 0f;
            float trust = statMgr != null ? statMgr.Trust : 0f;

            var eligible = new List<DialogueNodeSO>();
            foreach (var d in dialoguePool)
            {
                if (d == null) continue;
                bool phaseMatch = d.anyPhase || d.triggerPhase == phase;
                bool statMatch = affection >= d.minAffectionRequired && trust >= d.minTrustRequired;

                if (phaseMatch && statMatch)
                {
                    eligible.Add(d);
                }
            }

            if (eligible.Count > 0)
            {
                var chosen = eligible[Random.Range(0, eligible.Count)];
                StartDialogue(chosen);
                return true;
            }

            return false;
        }
    }
}
