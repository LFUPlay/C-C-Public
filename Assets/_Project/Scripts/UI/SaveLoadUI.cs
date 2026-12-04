using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CC.Core;
using CC.Systems.SaveLoad;

namespace CC.UI
{
    /// <summary>
    /// Modal interface for Save and Load system (Auto-Save + Slots 1-3).
    /// Uses TMP_Text for crisp Thai font rendering and proper scene wiring.
    /// </summary>
    public class SaveLoadUI : MonoBehaviour
    {
        [System.Serializable]
        public struct SlotView
        {
            public int slotIndex;
            public TMP_Text infoLabel;
            public Button saveButton;
            public Button loadButton;
        }

        [Header("Modal Root")]
        [SerializeField] private GameObject modalRoot;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button returnToTitleButton;

        [Header("Slots")]
        [SerializeField] private SlotView[] slots;

        public bool IsOpen => modalRoot != null && modalRoot.activeSelf;

        private void Awake()
        {
            WireButtons();
            WireSlotButtons();
            if (modalRoot != null) modalRoot.SetActive(false);
        }

        private void Start()
        {
        }

        private void WireButtons()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }

            if (returnToTitleButton != null)
            {
                returnToTitleButton.onClick.RemoveAllListeners();
                returnToTitleButton.onClick.AddListener(() =>
                {
                    Close();
                    GameManager.Instance?.ReturnToMainMenu();
                });
            }
        }

        public void Open()
        {
            if (modalRoot != null)
            {
                modalRoot.SetActive(true);
                modalRoot.transform.SetAsLastSibling();
            }
            transform.SetAsLastSibling();
            RefreshSlots();
        }

        public void Close()
        {
            if (modalRoot != null) modalRoot.SetActive(false);
        }

        public void Toggle()
        {
            if (modalRoot != null && modalRoot.activeSelf) Close();
            else Open();
        }

        private void WireSlotButtons()
        {
            if (slots == null) return;

            foreach (var slot in slots)
            {
                int idx = slot.slotIndex;

                if (slot.saveButton != null)
                {
                    slot.saveButton.onClick.RemoveAllListeners();
                    if (idx == SaveManager.AutoSaveSlot)
                    {
                        slot.saveButton.interactable = false;
                    }
                    else
                    {
                        slot.saveButton.onClick.AddListener(() =>
                        {
                            var saveMgr = SaveManager.Instance;
                            if (saveMgr != null && saveMgr.SaveGame(idx, $"Manual Slot {idx}"))
                            {
                                EventBus.TriggerToast($"บันทึกเกมลงช่อง {idx} สำเร็จ!", 2.5f);
                                RefreshSlots();
                            }
                        });
                    }
                }

                if (slot.loadButton != null)
                {
                    slot.loadButton.onClick.RemoveAllListeners();
                    slot.loadButton.onClick.AddListener(() =>
                    {
                        var saveMgr = SaveManager.Instance;
                        if (saveMgr != null && saveMgr.LoadGame(idx))
                        {
                            EventBus.TriggerToast($"โหลดเกมจากช่อง {idx} สำเร็จ!", 2.5f);
                            Close();
                        }
                    });
                }
            }
        }

        public void RefreshSlots()
        {
            var saveMgr = SaveManager.Instance;
            if (saveMgr == null || slots == null) return;

            foreach (var slot in slots)
            {
                bool exists = saveMgr.HasSave(slot.slotIndex);
                if (slot.infoLabel != null)
                {
                    string slotName = slot.slotIndex == SaveManager.AutoSaveSlot ? "Auto-Save" : $"ช่อง {slot.slotIndex}";
                    if (exists)
                    {
                        var meta = saveMgr.GetMetaData(slot.slotIndex);
                        if (meta != null)
                        {
                            slot.infoLabel.text = $"<b>{slotName}</b>\n<size=11><color=#cccccc>Day {meta.currentDay} ({meta.currentPhase}) | {meta.projectProgress:F1}% | {meta.timestamp}</color></size>";
                        }
                        else
                        {
                            slot.infoLabel.text = $"<b>{slotName}</b> (มีไฟล์เซฟ)";
                        }
                    }
                    else
                    {
                        slot.infoLabel.text = $"<b>{slotName}</b>\n<size=11><color=#888888>[ว่างเปล่า]</color></size>";
                    }
                }

                if (slot.loadButton != null)
                {
                    slot.loadButton.interactable = exists;
                }
            }
        }
    }
}
