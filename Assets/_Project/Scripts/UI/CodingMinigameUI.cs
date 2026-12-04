using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CC.Core;
using CC.Systems.Project;

namespace CC.UI
{
    /// <summary>
    /// Visual Canvas modal for the Human-Language C# Syntax Coding Minigame.
    /// Reads C# snippets and display metadata directly from CodingPuzzleSO (no hardcoded Thai switch tables).
    /// </summary>
    public class CodingMinigameUI : MonoBehaviour
    {
        private struct SpawnedBlockView
        {
            public string rawWord;
            public GameObject root;
            public Image background;
            public Button button;
        }

        [Header("Modal Root")]
        [SerializeField] private GameObject modalRoot;

        [Header("Headers")]
        [SerializeField] private TextMeshProUGUI titleLabel;
        [SerializeField] private TextMeshProUGUI descriptionLabel;
        [SerializeField] private TextMeshProUGUI skillBadge;

        [Header("Slots (C# Syntax Display)")]
        [SerializeField] private TextMeshProUGUI slot1Text;
        [SerializeField] private TextMeshProUGUI slot2Text;

        [Header("Block Container")]
        [SerializeField] private Transform wordBlocksContainer;
        [SerializeField] private GameObject wordBlockButtonPrefab;
        [SerializeField] private Sprite wordBlockSprite;
        [SerializeField] private TMP_FontAsset fontAsset;

        [Header("Action Buttons")]
        [SerializeField] private Button submitButton;
        [SerializeField] private Button clearButton;
        [SerializeField] private Button hintButton;
        [SerializeField] private Button autoSolveButton;

        [Header("Feedback")]
        [SerializeField] private TextMeshProUGUI feedbackLabel;

        private CodingPuzzleSO currentPuzzle;
        private string selectedBlock1 = "";
        private string selectedBlock2 = "";
        private bool isInputLocked = false;
        private readonly List<SpawnedBlockView> spawnedBlocks = new List<SpawnedBlockView>();

        private void Awake()
        {
            if (modalRoot != null)
            {
                modalRoot.SetActive(false);
            }
        }

        private void OnEnable()
        {
            CodingMinigameController.OnPuzzleStartedWithSession += HandlePuzzleStartedWithSession;
            CodingMinigameController.OnPuzzleEvaluated += HandlePuzzleEvaluated;
            CodingMinigameController.OnMinigameCompleted += HandleMinigameCompleted;

            if (submitButton != null) submitButton.onClick.AddListener(OnSubmit);
            if (clearButton != null) clearButton.onClick.AddListener(OnClear);
            if (hintButton != null) hintButton.onClick.AddListener(OnHint);
            if (autoSolveButton != null) autoSolveButton.onClick.AddListener(OnAutoSolve);
        }

        private void OnDisable()
        {
            CodingMinigameController.OnPuzzleStartedWithSession -= HandlePuzzleStartedWithSession;
            CodingMinigameController.OnPuzzleEvaluated -= HandlePuzzleEvaluated;
            CodingMinigameController.OnMinigameCompleted -= HandleMinigameCompleted;

            if (submitButton != null) submitButton.onClick.RemoveListener(OnSubmit);
            if (clearButton != null) clearButton.onClick.RemoveListener(OnClear);
            if (hintButton != null) hintButton.onClick.RemoveListener(OnHint);
            if (autoSolveButton != null) autoSolveButton.onClick.RemoveListener(OnAutoSolve);
        }

        private void Start()
        {
            if (modalRoot != null && (CodingMinigameController.Instance == null || !CodingMinigameController.Instance.IsMinigameActive))
            {
                modalRoot.SetActive(false);
            }
        }

        private void HandlePuzzleStartedWithSession(CodingPuzzleSO puzzle, List<string> blocks, int skillLevel, int puzzleIndex, int totalPuzzles)
        {
            currentPuzzle = puzzle;
            selectedBlock1 = "";
            selectedBlock2 = "";
            isInputLocked = false;

            if (modalRoot != null) modalRoot.SetActive(true);
            HUDController.Instance?.SetStatusDrawerOpen(false);

            if (titleLabel != null)
            {
                string progressTag = totalPuzzles > 1 ? $" <color=#79c0ff>({puzzleIndex}/{totalPuzzles})</color>" : "";
                string fileName = puzzle != null ? puzzle.GetDisplayFileName() : "Gameplay_Script.cs";
                titleLabel.text = $"<b>[C&C_IDE.exe</b> // {fileName}]{progressTag}";
            }
            if (descriptionLabel != null && puzzle != null)
            {
                descriptionLabel.text = $"// เป้าหมาย: {puzzle.promptDescription}";
            }
            if (skillBadge != null)
            {
                skillBadge.text = skillLevel >= 4 ? "Dev Lv.4 (CI/CD)" : $"Dev Lv.{skillLevel}";
            }
            if (feedbackLabel != null)
            {
                feedbackLabel.text = "คลิกเลือกบล็อกโค้ดด้านล่างเพื่อเชื่อมต่อตรรกะระบบเข้าด้วยกัน";
            }

            UpdateSlotDisplays();
            SetupWordBlocks(blocks);
            SetInputsInteractable(true);

            if (hintButton != null)
            {
                hintButton.gameObject.SetActive(skillLevel >= 2);
            }
            if (autoSolveButton != null)
            {
                autoSolveButton.gameObject.SetActive(skillLevel >= 3);
                var autoLabel = autoSolveButton.GetComponentInChildren<TMP_Text>();
                if (autoLabel != null)
                {
                    autoLabel.text = skillLevel >= 4 ? "CI/CD Auto-Deploy" : "AI Copilot";
                }
            }
        }

        private void SetupWordBlocks(List<string> blocks)
        {
            foreach (var entry in spawnedBlocks)
            {
                if (entry.root != null) Destroy(entry.root);
            }
            spawnedBlocks.Clear();

            if (wordBlocksContainer != null)
            {
                for (int i = wordBlocksContainer.childCount - 1; i >= 0; i--)
                {
                    Destroy(wordBlocksContainer.GetChild(i).gameObject);
                }
            }

            if (wordBlocksContainer == null || blocks == null) return;

            TMP_FontAsset resolvedFont = fontAsset != null ? fontAsset : TMP_Settings.defaultFontAsset;

            foreach (var word in blocks)
            {
                string wordCapture = word;
                GameObject btnObj;

                if (wordBlockButtonPrefab != null)
                {
                    btnObj = Instantiate(wordBlockButtonPrefab, wordBlocksContainer);
                }
                else
                {
                    btnObj = new GameObject("Block_" + wordCapture, typeof(RectTransform), typeof(Image), typeof(Button));
                    btnObj.transform.SetParent(wordBlocksContainer, false);

                    var txtObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                    txtObj.transform.SetParent(btnObj.transform, false);
                    var t = txtObj.GetComponent<TextMeshProUGUI>();
                    if (resolvedFont != null) t.font = resolvedFont;
                    t.alignment = TextAlignmentOptions.MidlineLeft;
                    t.color = Color.white;
                    t.fontSize = 13.5f;
                    t.raycastTarget = false;

                    var rt = txtObj.GetComponent<RectTransform>();
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.one;
                    rt.offsetMin = new Vector2(20, 0);
                    rt.offsetMax = new Vector2(-20, 0);
                }

                btnObj.name = "Block_" + wordCapture;
                var textComp = btnObj.GetComponentInChildren<TMP_Text>();
                if (textComp != null)
                {
                    if (resolvedFont != null) textComp.font = resolvedFont;
                    textComp.text = currentPuzzle != null ? currentPuzzle.FormatBlockLabel(wordCapture) : wordCapture;
                    textComp.raycastTarget = false;
                    textComp.textWrappingMode = TextWrappingModes.Normal;
                    textComp.overflowMode = TextOverflowModes.Ellipsis;
                    textComp.fontSize = 13f;
                }

                var img = btnObj.GetComponent<Image>();
                if (img != null)
                {
                    if (wordBlockSprite != null)
                    {
                        img.sprite = wordBlockSprite;
                        img.type = Image.Type.Sliced;
                    }
                    img.color = Color.white;
                }

                var btn = btnObj.GetComponent<Button>();
                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() => OnSelectWordBlock(wordCapture));
                }

                spawnedBlocks.Add(new SpawnedBlockView
                {
                    rawWord = wordCapture,
                    root = btnObj,
                    background = img,
                    button = btn
                });
            }
        }

        private void SetInputsInteractable(bool interactable)
        {
            if (submitButton != null) submitButton.interactable = interactable;
            if (clearButton != null) clearButton.interactable = interactable;
            if (hintButton != null) hintButton.interactable = interactable;
            if (autoSolveButton != null) autoSolveButton.interactable = interactable;

            for (int i = 0; i < spawnedBlocks.Count; i++)
            {
                if (spawnedBlocks[i].button != null)
                {
                    spawnedBlocks[i].button.interactable = interactable;
                }
            }
        }

        private void OnSelectWordBlock(string word)
        {
            if (isInputLocked) return;

            if (selectedBlock1 == word)
                selectedBlock1 = "";
            else if (selectedBlock2 == word)
                selectedBlock2 = "";
            else if (string.IsNullOrEmpty(selectedBlock1))
                selectedBlock1 = word;
            else if (string.IsNullOrEmpty(selectedBlock2))
                selectedBlock2 = word;
            else
                selectedBlock2 = word;

            UpdateSlotDisplays();
            HighlightSelectedBlocks();
        }

        private void HighlightSelectedBlocks()
        {
            for (int i = 0; i < spawnedBlocks.Count; i++)
            {
                var entry = spawnedBlocks[i];
                if (entry.background == null) continue;

                if (entry.rawWord == selectedBlock1)
                    entry.background.color = new Color(0.40f, 0.75f, 1.00f, 1.00f);
                else if (entry.rawWord == selectedBlock2)
                    entry.background.color = new Color(0.40f, 1.00f, 0.70f, 1.00f);
                else
                    entry.background.color = Color.white;
            }
        }

        private void UpdateSlotDisplays()
        {
            if (slot1Text != null)
            {
                if (string.IsNullOrEmpty(selectedBlock1))
                {
                    slot1Text.text = "<color=#6e7681><size=12>01</size></color>  <color=#ff7b72><b>if</b></color> ( <color=#8b949e>/* คลิกเลือกเงื่อนไข (Condition) เช่น เมื่อกดปุ่ม Spacebar */</color> )";
                }
                else
                {
                    string syntax = currentPuzzle != null ? currentPuzzle.GetCodeSyntax(selectedBlock1, true) : selectedBlock1;
                    slot1Text.text = $"<color=#6e7681><size=12>01</size></color>  <color=#ff7b72><b>if</b></color> ( <color=#79c0ff><b>{syntax}</b></color> )  <color=#8b949e><size=12>// {selectedBlock1}</size></color>";
                }
            }

            if (slot2Text != null)
            {
                if (string.IsNullOrEmpty(selectedBlock2))
                {
                    slot2Text.text = "<color=#6e7681><size=12>02</size></color>      <color=#8b949e>/* คลิกเลือกคำสั่งการทำงาน (Action) เช่น ส่งแรงผลักให้ลอยขึ้น */</color>";
                }
                else
                {
                    string syntax = currentPuzzle != null ? currentPuzzle.GetCodeSyntax(selectedBlock2, false) : selectedBlock2;
                    slot2Text.text = $"<color=#6e7681><size=12>02</size></color>      <color=#7ee787><b>{syntax}</b></color>  <color=#8b949e><size=12>// {selectedBlock2}</size></color>";
                }
            }
        }

        private void OnSubmit()
        {
            if (isInputLocked) return;

            if (string.IsNullOrEmpty(selectedBlock1) || string.IsNullOrEmpty(selectedBlock2))
            {
                if (feedbackLabel != null) feedbackLabel.text = "<color=#ffa657>กรุณาเลือกบล็อกคำตอบให้ครบทั้ง 2 ช่องก่อนกดคอมไพล์!</color>";
                return;
            }

            var ctrl = CodingMinigameController.Instance;
            if (ctrl == null || !ctrl.IsMinigameActive) return;

            isInputLocked = true;
            SetInputsInteractable(false);
            ctrl.SubmitPair(selectedBlock1, selectedBlock2);
        }

        private void OnClear()
        {
            if (isInputLocked) return;
            selectedBlock1 = "";
            selectedBlock2 = "";
            UpdateSlotDisplays();
            HighlightSelectedBlocks();
            if (feedbackLabel != null) feedbackLabel.text = "ล้างการเลือกแล้ว";
        }

        private void OnHint()
        {
            if (isInputLocked) return;
            var controller = CodingMinigameController.Instance;
            if (controller != null && feedbackLabel != null)
            {
                feedbackLabel.text = $"<color=#f6d365>คำใบ้ (Lv.2): {controller.GetHint()}</color>";
            }
        }

        private void OnAutoSolve()
        {
            if (isInputLocked) return;
            var ctrl = CodingMinigameController.Instance;
            if (ctrl == null || !ctrl.IsMinigameActive) return;

            isInputLocked = true;
            SetInputsInteractable(false);
            ctrl.AutoSolve();
        }

        private void HandlePuzzleEvaluated(bool isSuccess, string message)
        {
            isInputLocked = true;
            SetInputsInteractable(false);
            if (feedbackLabel != null)
            {
                string col = isSuccess ? "#7ee787" : "#ff7b72";
                feedbackLabel.text = $"<color={col}>{message}</color>";
            }
        }

        private void HandleMinigameCompleted(bool isPerfect, float bonus)
        {
            isInputLocked = false;
            if (modalRoot != null) modalRoot.SetActive(false);
            EventBus.TriggerToast(isPerfect ? $"Perfect Compile! โบนัส x{bonus:F1}" : "โค้ดคอมไพล์ผ่านเรียบร้อย!", 2.5f);
        }
    }
}
