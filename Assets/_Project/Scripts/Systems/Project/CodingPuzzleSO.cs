using System.Collections.Generic;
using UnityEngine;

namespace CC.Systems.Project
{
    [CreateAssetMenu(fileName = "NewCodingPuzzle", menuName = "C&C/Data/Coding Word Puzzle", order = 70)]
    public class CodingPuzzleSO : ScriptableObject
    {
        [Header("Puzzle Identity & Pacing")]
        public string puzzleId;
        public string featureName = "ระบบกระโดด";
        [Tooltip("Display filename in C&C_IDE header (e.g. Jump_System.cs)")]
        public string scriptFileName = "Gameplay_Script.cs";
        [TextArea(1, 2)]
        public string promptDescription = "เขียนระบบให้ตัวละครกระโดดข้ามสิ่งกีดขวาง";

        [Tooltip("Minimum project progress % required for this puzzle to appear (e.g. 0% early, 30% mid, 60% late)")]
        [Range(0f, 100f)]
        public float minProjectProgress = 0f;

        [Header("Correct Pair [ ถ้า... -> จะเกิด... ]")]
        [Tooltip("Correct Condition Block (ถ้า...)")]
        public string correctCondition = "เมื่อกดปุ่ม Spacebar";
        [Tooltip("C# expression displayed in the IDE if-condition slot")]
        public string conditionCodeSnippet = "Input.GetKeyDown(KeyCode.Space)";

        [Tooltip("Correct Result Block (จะเกิด...)")]
        public string correctResult = "ส่งแรงผลักให้ตัวละครลอยขึ้น";
        [Tooltip("C# statement displayed in the IDE action slot")]
        public string resultCodeSnippet = "rb.AddForce(Vector3.up * 5f, ForceMode.Impulse);";

        [Header("Distractor & Bug Blocks (ตัวลวง/บั๊กฮาๆ)")]
        public string[] bugBlocks = new string[]
        {
            "ตัวละครลื่นก้นกระแทกพื้น",
            "มอนสเตอร์บินหนีทะลุแมพ"
        };

        [Tooltip("Optional 1-to-1 C# bug snippets aligned with bugBlocks")]
        public string[] bugCodeSnippets = new string[0];

        public string GetDisplayFileName()
        {
            return !string.IsNullOrWhiteSpace(scriptFileName) ? scriptFileName : "Gameplay_Script.cs";
        }

        public string GetCodeSyntax(string rawText, bool isCondition)
        {
            if (string.IsNullOrWhiteSpace(rawText)) return string.Empty;
            string trimmed = rawText.Trim();

            if (trimmed == correctCondition?.Trim() && !string.IsNullOrWhiteSpace(conditionCodeSnippet))
                return conditionCodeSnippet;

            if (trimmed == correctResult?.Trim() && !string.IsNullOrWhiteSpace(resultCodeSnippet))
                return resultCodeSnippet;

            if (bugBlocks != null && bugCodeSnippets != null)
            {
                for (int i = 0; i < bugBlocks.Length && i < bugCodeSnippets.Length; i++)
                {
                    if (trimmed == bugBlocks[i]?.Trim() && !string.IsNullOrWhiteSpace(bugCodeSnippets[i]))
                        return bugCodeSnippets[i];
                }
            }

            return isCondition ? $"{trimmed} == true" : $"ExecuteAction(\"{trimmed}\");";
        }

        public string FormatBlockLabel(string rawText)
        {
            if (string.IsNullOrWhiteSpace(rawText)) return string.Empty;
            string trimmed = rawText.Trim();

            string code = GetCodeSyntax(trimmed, isCondition: trimmed == correctCondition?.Trim());
            // Strip obvious spoiler comments like "// Bug!" or "// Troll Bug!" so the player evaluates the logic
            int commentIdx = code.IndexOf("//", System.StringComparison.Ordinal);
            if (commentIdx >= 0)
            {
                string comment = code.Substring(commentIdx);
                if (comment.IndexOf("Bug", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    code = code.Substring(0, commentIdx).TrimEnd();
                }
            }
            if (string.IsNullOrWhiteSpace(code)) code = "// Logic Block";
            return $"{trimmed}  <color=#9ecbff><size=11>{code}</size></color>";
        }

        /// <summary>
        /// Returns all blocks randomized.
        /// If reduceDistractors is true (Lv. 2 Keyboard perk), randomly drops 1 distractor when possible.
        /// </summary>
        public List<string> GetShuffledBlocks(bool reduceDistractors = false)
        {
            var list = new List<string>
            {
                correctCondition,
                correctResult
            };

            if (bugBlocks != null && bugBlocks.Length > 0)
            {
                var distractors = new List<string>(bugBlocks);
                if (reduceDistractors && distractors.Count > 1)
                {
                    int removeIdx = Random.Range(0, distractors.Count);
                    distractors.RemoveAt(removeIdx);
                }
                list.AddRange(distractors);
            }

            // Fisher-Yates shuffle
            for (int i = 0; i < list.Count; i++)
            {
                int r = Random.Range(i, list.Count);
                (list[i], list[r]) = (list[r], list[i]);
            }

            return list;
        }

        public bool IsCorrectMatch(string selectedCond, string selectedRes)
        {
            return (selectedCond == correctCondition && selectedRes == correctResult) ||
                   (selectedCond == correctResult && selectedRes == correctCondition);
        }
    }
}
