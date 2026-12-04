using UnityEngine;
using UnityEngine.SceneManagement;
using CC.Systems.Time;
using CC.Systems.Stats;
using CC.Systems.Project;
using CC.Systems.SaveLoad;
using CC.Systems.Events;
using CC.Systems.Actions;

namespace CC.Core
{
    public enum GameState
    {
        Boot,
        MainMenu,
        InGame,
        DaySummary,
        GameOver,
        Victory
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("State")]
        [SerializeField] private GameState currentState = GameState.Boot;

        [Header("Managers References (Optional Auto-Find)")]
        [SerializeField] private TimeManager timeManager;
        [SerializeField] private StatManager statManager;
        [SerializeField] private ProjectManager projectManager;

        public GameState CurrentState => currentState;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (timeManager == null) timeManager = GetComponentInChildren<TimeManager>();
            if (statManager == null) statManager = GetComponentInChildren<StatManager>();
            if (projectManager == null) projectManager = GetComponentInChildren<ProjectManager>();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            if (Instance != this) return;
            EventBus.OnDeadlineReached += HandleDeadlineReached;
            EventBus.OnProjectCompleted += HandleProjectCompleted;
        }

        private void OnDisable()
        {
            EventBus.OnDeadlineReached -= HandleDeadlineReached;
            EventBus.OnProjectCompleted -= HandleProjectCompleted;
        }

        private void Start()
        {
            var activeScene = SceneManager.GetActiveScene().name;
            if (activeScene == SceneNames.MainMenu)
            {
                currentState = GameState.MainMenu;
                Debug.Log("[GameManager] Main Menu initialized.");
                return;
            }

            // Ensure manager references are resolved if not assigned in Inspector
            if (timeManager == null) timeManager = TimeManager.Instance;
            if (statManager == null) statManager = StatManager.Instance;
            if (projectManager == null) projectManager = ProjectManager.Instance;

            int pendingSlot = GameSessionContext.ConsumePendingLoadSlot();
            bool testMassage = GameSessionContext.ConsumePendingTestMassageMinigame();
            if (pendingSlot >= 0)
            {
                currentState = GameState.InGame;
                var saveMgr = SaveManager.Instance;
                if (saveMgr != null && saveMgr.LoadGame(pendingSlot))
                {
                    Debug.Log($"[GameManager] Restored saved game from Slot {pendingSlot} on scene start.");
                }
                else
                {
                    Debug.LogWarning($"[GameManager] Failed to load Slot {pendingSlot}; falling back to New Game.");
                    StartNewGame();
                }
            }
            else
            {
                StartNewGame();
            }

            if (testMassage)
            {
                StartCoroutine(LaunchTestMassageMinigameRoutine());
            }
        }

        private System.Collections.IEnumerator LaunchTestMassageMinigameRoutine()
        {
            yield return null;
            CC.UI.CCYarnDialogueUI.Instance?.ForceStopDialogue();
            if (CC.UI.MassageMinigameUI.Instance != null)
            {
                CC.UI.MassageMinigameUI.Instance.StartMinigame(_ => ReturnToMainMenu());
            }
        }

        public void ReturnToMainMenu()
        {
            currentState = GameState.MainMenu;
            EventBus.ClearAllListeners();
            CodingMinigameController.ClearStaticListeners();
            SceneManager.LoadScene(SceneNames.MainMenu);
            Destroy(gameObject);
        }

        public void SetInGameState()
        {
            currentState = GameState.InGame;
        }

        public void StartNewGame()
        {
            currentState = GameState.InGame;

            // 1. Reset all persistent/runtime manager states BEFORE broadcasting initial time/events
            CC.UI.DemoCompleteUI.ResetStaticState();
            CC.UI.CCYarnDialogueUI.Instance?.ForceStopDialogue();
            CodingMinigameController.Instance?.CloseMinigame();

            var saveMgr = SaveManager.Instance;
            if (saveMgr != null)
            {
                saveMgr.ResetForNewGame(
                    GameSessionContext.PendingPlayerName,
                    GameSessionContext.PendingPlayerGender,
                    GameSessionContext.PendingStudioName,
                    GameSessionContext.PrologueCompleted
                );
                // Do not overwrite an existing Auto-Save on frame 1 of a brand-new game
                saveMgr.SuppressNextAutoSave();
            }

            EventManager.Instance?.ResetForNewGame();
            ShopManager.Instance?.ResetForNewGame();
            OutingManager.Instance?.ResetForNewGame();
            HourlyActionManager.Instance?.ResetForNewGame();
            CC.Systems.Character.HeroineController.Instance?.ResetForNewGame();
            projectManager?.ResetForNewGame();
            statManager?.InitializeStats(broadcast: true);
            timeManager?.InitializeTime();

            // 2. Now that profile, stats, and progression are cleanly initialized, broadcast Day 1 Morning
            timeManager?.BroadcastCurrentTime();

            Debug.Log($"[GameManager] New Game started for {GameSessionContext.PendingPlayerName} ({GameSessionContext.PendingPlayerGender}) @ {GameSessionContext.PendingStudioName}.");
        }

        private void HandleDeadlineReached()
        {
            if (projectManager != null && !projectManager.IsProjectCompleted)
            {
                currentState = GameState.GameOver;
                Debug.LogWarning("[GameManager] Deadline reached and project was not finished! Game Over.");
            }
        }

        private void HandleProjectCompleted()
        {
            currentState = GameState.Victory;
            Debug.Log("[GameManager] Project is 100% completed! Victory achieved!");
        }
    }
}
