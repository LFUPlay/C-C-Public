using UnityEngine;
using CC.Core;

namespace CC.Systems.Project
{
    public class ProjectManager : MonoBehaviour
    {
        public static ProjectManager Instance { get; private set; }

        [Header("Project Info")]
        [SerializeField] private string defaultProjectName = "Indie Dream";
        [SerializeField] private string projectName = "Indie Dream";
        [SerializeField] private float currentProgress = 0f;
        public const float TargetProgress = 100f;

        public string ProjectName => projectName;
        public float CurrentProgress => currentProgress;
        public float TargetProgressValue => TargetProgress;
        public bool IsProjectCompleted => currentProgress >= TargetProgress;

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

        public void ResetForNewGame()
        {
            projectName = string.IsNullOrWhiteSpace(defaultProjectName) ? "Indie Dream" : defaultProjectName;
            currentProgress = 0f;
            EventBus.TriggerProjectProgressChanged(currentProgress, TargetProgress);
        }

        public void LoadProject(string savedProjectName, float savedProgress)
        {
            if (!string.IsNullOrWhiteSpace(savedProjectName))
            {
                projectName = savedProjectName;
            }
            currentProgress = Mathf.Clamp(savedProgress, 0f, TargetProgress);
            EventBus.TriggerProjectProgressChanged(currentProgress, TargetProgress);
        }

        public void AddProgress(float amount)
        {
            float oldProgress = currentProgress;
            currentProgress = Mathf.Clamp(currentProgress + amount, 0f, TargetProgress);

            if (!Mathf.Approximately(oldProgress, currentProgress))
            {
                EventBus.TriggerProjectProgressChanged(currentProgress, TargetProgress);
                if (oldProgress < TargetProgress && currentProgress >= TargetProgress)
                {
                    EventBus.TriggerProjectCompleted();
                }
            }
        }
    }
}
