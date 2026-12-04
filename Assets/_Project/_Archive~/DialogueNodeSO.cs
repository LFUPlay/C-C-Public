using System;
using UnityEngine;
using CC.Core;

namespace CC.Systems.Events
{
    public enum IllustrationMode
    {
        KeepCurrent = 0,    // ไม่เปลี่ยนแปลง (ถ้ามีรูปเดิมเปิดอยู่ก็ค้างไว้)
        ShowImage = 1,      // เปิดรูปใหม่ หรือเปลี่ยนรูป CG
        HideImage = 2       // ปิดรูป กลับมาฉากห้องปกติ
    }

    [Serializable]
    public struct DialogueLine
    {
        public string speakerName;
        [TextArea(2, 4)]
        public string text;

        [Header("Illustration Control (CG)")]
        public IllustrationMode illustrationMode;
        public Sprite customIllustration;

        [Header("Emotion Bubble")]
        public CC.Systems.Character.EmotionType emotionBubble;

        [Header("Audio SFX")]
        public AudioClip sfxClip;

        public DialogueLine(string speakerName, string text,
            IllustrationMode illustrationMode = IllustrationMode.KeepCurrent,
            Sprite customIllustration = null,
            CC.Systems.Character.EmotionType emotionBubble = CC.Systems.Character.EmotionType.None,
            AudioClip sfxClip = null)
        {
            this.speakerName = speakerName;
            this.text = text;
            this.illustrationMode = illustrationMode;
            this.customIllustration = customIllustration;
            this.emotionBubble = emotionBubble;
            this.sfxClip = sfxClip;
        }
    }

    [Serializable]
    public struct DialogueChoice
    {
        public string choiceText;
        [TextArea(1, 3)]
        public string heroineResponse;
        public StatType rewardStat;
        public float rewardAmount;
    }

    [CreateAssetMenu(fileName = "NewDialogue", menuName = "C&C/Data/Dialogue Node", order = 40)]
    public class DialogueNodeSO : ScriptableObject
    {
        [Header("Dialogue Identity")]
        public string dialogueId;
        public string speakerName = "นางเอก";
        [TextArea(2, 4)]
        public string dialogueText;

        [Header("Multi-line Narrative Sequence")]
        [Tooltip("If set, this list of lines will be played sequentially on click. If empty, falls back to single speakerName + dialogueText.")]
        public DialogueLine[] dialogueLines;

        [Header("Trigger Conditions")]
        public DayPhase triggerPhase = DayPhase.Morning;
        public bool anyPhase = false;
        public float minAffectionRequired = 0f;
        public float minTrustRequired = 0f;

        [Header("Choices & Reactions")]
        public DialogueChoice[] choices;

        public System.Collections.Generic.List<DialogueLine> GetAllLines()
        {
            var list = new System.Collections.Generic.List<DialogueLine>();
            if (dialogueLines != null && dialogueLines.Length > 0)
            {
                foreach (var line in dialogueLines)
                {
                    if (!string.IsNullOrEmpty(line.text))
                    {
                        string spk = string.IsNullOrEmpty(line.speakerName) ? speakerName : line.speakerName;
                        list.Add(new DialogueLine(spk, line.text, line.illustrationMode, line.customIllustration, line.emotionBubble, line.sfxClip));
                    }
                }
            }
            if (list.Count == 0 && !string.IsNullOrEmpty(dialogueText))
            {
                list.Add(new DialogueLine(speakerName, dialogueText));
            }
            return list;
        }
    }
}
