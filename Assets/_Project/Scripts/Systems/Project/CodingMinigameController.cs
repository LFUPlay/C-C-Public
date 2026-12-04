using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CC.Core;
using CC.Systems.SaveLoad;
using CC.Systems.Actions;
using CC.Systems.Time;

namespace CC.Systems.Project
{
    public class CodingMinigameController : MonoBehaviour
    {
        public static CodingMinigameController Instance { get; private set; }

        [Header("Puzzles Pool")]
        [SerializeField] private List<CodingPuzzleSO> puzzleDatabase = new List<CodingPuzzleSO>();

        [Header("Runtime State")]
        [SerializeField] private CodingPuzzleSO currentPuzzle;
        [SerializeField] private bool isMinigameActive = false;

        private int sessionHours = 1;
        private int totalPuzzlesInSession = 1;
        private int currentPuzzleIndex = 1;
        private int perfectPuzzlesCount = 0;
        private int activeSkillLevel = 1;
        private readonly List<CodingPuzzleSO> usedPuzzlesInSession = new List<CodingPuzzleSO>();
        private Coroutine advanceRoutine;

        // Decoupled Events (cleared via ClearStaticListeners on ReturnToMainMenu)
        public static event Action<CodingPuzzleSO, List<string>, int, int, int> OnPuzzleStartedWithSession;
        public static event Action<bool, string> OnPuzzleEvaluated;
        public static event Action<bool, float> OnMinigameCompleted;

        public static void ClearStaticListeners()
        {
            OnPuzzleStartedWithSession = null;
            OnPuzzleEvaluated = null;
            OnMinigameCompleted = null;
        }

        private bool isAdvancingPuzzle = false;

        public CodingPuzzleSO CurrentPuzzle => currentPuzzle;
        public bool IsMinigameActive => isMinigameActive;
        public int CurrentPuzzleIndex => currentPuzzleIndex;
        public int TotalPuzzlesInSession => totalPuzzlesInSession;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            ReloadAllPuzzles();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ReloadAllPuzzles()
        {
            puzzleDatabase = ResourceDatabase.LoadAll<CodingPuzzleSO>("Puzzles");
            Debug.Log($"[CodingMinigame] Loaded {puzzleDatabase.Count} coding puzzles from Resources/Puzzles.");
        }

        /// <summary>
        /// Starts work session coding minigame based on hours:
        /// 1-2 hours = 1 puzzle, 3-5 hours = 2 puzzles.
        /// Clamps hours to remaining session hours so puzzle count always matches actual hours worked.
        /// </summary>
        public void StartWorkMinigameSession(int hours)
        {
            if (isMinigameActive || isAdvancingPuzzle) return;
            if (HourlyActionManager.Instance != null && HourlyActionManager.Instance.HasPendingHourAdvance) return;
            if (CC.UI.CCYarnDialogueUI.Instance != null && CC.UI.CCYarnDialogueUI.Instance.IsOpen) return;
            if (CC.Systems.Events.EventManager.Instance != null && CC.Systems.Events.EventManager.Instance.IsEventRunning) return;

            if (advanceRoutine != null)
            {
                StopCoroutine(advanceRoutine);
                advanceRoutine = null;
            }

            int maxAllowed = TimeManager.Instance != null ? TimeManager.Instance.GetRemainingSessionHours() : 4;
            sessionHours = Mathf.Clamp(hours, 1, maxAllowed);
            totalPuzzlesInSession = (sessionHours <= 2) ? 1 : 2;
            currentPuzzleIndex = 1;
            perfectPuzzlesCount = 0;
            usedPuzzlesInSession.Clear();

            var saveMgr = SaveManager.Instance;
            activeSkillLevel = saveMgr != null ? saveMgr.Progression.GetFlag("coding_skill_level", 1) : 1;

            Debug.Log($"[CodingMinigame] Work session started: {sessionHours}h -> {totalPuzzlesInSession} puzzle(s), Dev Lv.{activeSkillLevel}.");
            LoadNextPuzzle();
        }

        public void StartMinigame() => StartWorkMinigameSession(1);

        private void LoadNextPuzzle()
        {
            var saveMgr = SaveManager.Instance;
            activeSkillLevel = saveMgr != null ? saveMgr.Progression.GetFlag("coding_skill_level", 1) : 1;

            var projMgr = ProjectManager.Instance;
            float progress = projMgr != null ? projMgr.CurrentProgress : 0f;

            var eligible = new List<CodingPuzzleSO>();
            foreach (var p in puzzleDatabase)
            {
                if (p != null && progress >= p.minProjectProgress && !usedPuzzlesInSession.Contains(p))
                {
                    eligible.Add(p);
                }
            }

            if (eligible.Count == 0 && puzzleDatabase.Count > 0)
            {
                foreach (var p in puzzleDatabase)
                {
                    if (p != null && !usedPuzzlesInSession.Contains(p))
                        eligible.Add(p);
                }
            }

            if (eligible.Count == 0 && puzzleDatabase.Count > 0)
            {
                eligible.Add(puzzleDatabase[0]);
            }

            if (eligible.Count == 0)
            {
                Debug.LogWarning("[CodingMinigame] No puzzles available in database!");
                FinishSession(1.0f);
                return;
            }

            currentPuzzle = eligible[UnityEngine.Random.Range(0, eligible.Count)];
            usedPuzzlesInSession.Add(currentPuzzle);
            isMinigameActive = true;

            // Lv. 2+ Keyboard perk: removes 1 distractor bug block
            bool reduceDistractors = activeSkillLevel >= 2;
            var blocks = currentPuzzle.GetShuffledBlocks(reduceDistractors);

            Debug.Log($"[CodingMinigame] Puzzle ({currentPuzzleIndex}/{totalPuzzlesInSession}): {currentPuzzle.featureName} (Dev Skill Lv.{activeSkillLevel})");
            OnPuzzleStartedWithSession?.Invoke(currentPuzzle, blocks, activeSkillLevel, currentPuzzleIndex, totalPuzzlesInSession);
        }

        public void SubmitAnswer(string selectedBlockA, string selectedBlockB)
        {
            if (!isMinigameActive || isAdvancingPuzzle || currentPuzzle == null) return;

            bool isCorrect = currentPuzzle.IsCorrectMatch(selectedBlockA, selectedBlockB);
            isMinigameActive = false;
            isAdvancingPuzzle = true;

            if (isCorrect)
            {
                perfectPuzzlesCount++;
                string successMsg = $"Compile Success! ระบบ {currentPuzzle.featureName} ทำงานสมบูรณ์แบบ!";
                OnPuzzleEvaluated?.Invoke(true, successMsg);
            }
            else
            {
                string bugMsg = $"Compile Warning: มี Warning ใน {currentPuzzle.featureName} แต่คอมไพล์ผ่าน!";
                OnPuzzleEvaluated?.Invoke(false, bugMsg);
            }

            if (advanceRoutine != null) StopCoroutine(advanceRoutine);
            advanceRoutine = StartCoroutine(AdvanceAfterDelay());
        }

        private IEnumerator AdvanceAfterDelay()
        {
            yield return new WaitForSecondsRealtime(1.2f);
            advanceRoutine = null;
            isAdvancingPuzzle = false;

            if (currentPuzzleIndex < totalPuzzlesInSession)
            {
                currentPuzzleIndex++;
                LoadNextPuzzle();
            }
            else
            {
                float bonus = CalculateSessionBonus();
                FinishSession(bonus);
            }
        }

        private float CalculateSessionBonus()
        {
            bool allPerfect = perfectPuzzlesCount >= totalPuzzlesInSession;

            // Lv. 4 Full CI/CD perk boosts max perfect multiplier to 1.5x
            if (activeSkillLevel >= 4 && allPerfect)
            {
                return 1.5f;
            }

            if (totalPuzzlesInSession == 1)
            {
                return perfectPuzzlesCount >= 1 ? 1.3f : 1.0f;
            }

            if (perfectPuzzlesCount >= 2) return 1.4f;
            if (perfectPuzzlesCount == 1) return 1.2f;
            return 1.0f;
        }

        private void FinishSession(float bonus)
        {
            isMinigameActive = false;
            currentPuzzle = null;
            bool isPerfect = perfectPuzzlesCount >= totalPuzzlesInSession;
            OnMinigameCompleted?.Invoke(isPerfect, bonus);

            HourlyActionManager.Instance?.ExecuteAction(HourlyActionType.DevelopGame, sessionHours, bonus);
        }

        public void SubmitPair(string blockA, string blockB) => SubmitAnswer(blockA, blockB);

        /// <summary>
        /// Lv. 3 AI Copilot solves current puzzle; Lv. 4 CI/CD Auto-Deploys the entire session with 1.5x bonus.
        /// </summary>
        public void AutoSolveWithCopilot()
        {
            if (!isMinigameActive || currentPuzzle == null) return;

            if (activeSkillLevel >= 4)
            {
                AutoDeploySessionWithCICD();
                return;
            }

            Debug.Log("[CodingMinigame] [AI Copilot Lv.3] Auto-solving current puzzle...");
            SubmitAnswer(currentPuzzle.correctCondition, currentPuzzle.correctResult);
        }

        public void AutoDeploySessionWithCICD()
        {
            if (!isMinigameActive || isAdvancingPuzzle) return;

            isMinigameActive = false;
            isAdvancingPuzzle = true;
            perfectPuzzlesCount = totalPuzzlesInSession;
            OnPuzzleEvaluated?.Invoke(true, "[CI/CD Pipeline Lv.4] Auto-Build & Deploy ผ่านฉลุยทั้งเซสชัน! (โบนัส x1.5)");

            if (advanceRoutine != null) StopCoroutine(advanceRoutine);
            advanceRoutine = StartCoroutine(FinishCICDAfterDelay());
        }

        private IEnumerator FinishCICDAfterDelay()
        {
            yield return new WaitForSecondsRealtime(0.8f);
            advanceRoutine = null;
            isAdvancingPuzzle = false;
            FinishSession(1.5f);
        }

        public void AutoSolve() => AutoSolveWithCopilot();

        public string GetHint()
        {
            if (currentPuzzle == null) return string.Empty;
            return $"ลองมองหาเงื่อนไข '{currentPuzzle.correctCondition}'";
        }

        public void CloseMinigame()
        {
            isMinigameActive = false;
            isAdvancingPuzzle = false;
            currentPuzzle = null;
            if (advanceRoutine != null)
            {
                StopCoroutine(advanceRoutine);
                advanceRoutine = null;
            }
        }
    }
}
