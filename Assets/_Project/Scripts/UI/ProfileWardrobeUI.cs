using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CC.Core;
using CC.Systems.Character;
using CC.Systems.SaveLoad;

namespace CC.UI
{
    /// <summary>
    /// Modal interface for Wardrobe (Heroine outfit switching) and Player/Studio identity profile.
    /// Uses TMP_Text and resolves HeroineController in Start/RefreshUI to avoid Awake order bugs.
    /// </summary>
    public class ProfileWardrobeUI : MonoBehaviour
    {
        [Header("Modal Root")]
        [SerializeField] private GameObject modalRoot;
        [SerializeField] private Button closeButton;

        [Header("Wardrobe Elements")]
        [SerializeField] private TMP_Text currentOutfitLabel;
        [SerializeField] private Button casualOutfitButton;
        [SerializeField] private Button pajamasOutfitButton;
        [SerializeField] private Button apronOutfitButton;
        [SerializeField] private HeroineOutfitSO casualOutfitSO;
        [SerializeField] private HeroineOutfitSO pajamasOutfitSO;
        [SerializeField] private HeroineOutfitSO apronOutfitSO;
        [SerializeField] private Transform dynamicOutfitContainer;
        [SerializeField] private TMP_FontAsset outfitFontAsset;

        [Header("Profile & Studio Elements")]
        [SerializeField] private TMP_Text playerNameLabel;
        [SerializeField] private TMP_Text genderLabel;
        [SerializeField] private TMP_Text studioNameLabel;
        [SerializeField] private Button toggleGenderButton;
        [SerializeField] private Button toggleStudioButton;

        [Header("Emotion Quick Triggers")]
        [SerializeField] private Button happyEmotionButton;
        [SerializeField] private Button ideaEmotionButton;
        [SerializeField] private Button shockEmotionButton;
        [SerializeField] private Button loveEmotionButton;

        private readonly List<GameObject> spawnedOutfitButtons = new List<GameObject>();
        private string customStudioNameCache;

        public bool IsOpen => modalRoot != null && modalRoot.activeSelf;

        private void Awake()
        {
            WireButtons();
            ResolveDefaultOutfits();
            if (modalRoot != null) modalRoot.SetActive(false);
        }

        private void Start()
        {
            ResolveDefaultOutfits();
        }

        public void Open()
        {
            ResolveDefaultOutfits();
            if (modalRoot != null)
            {
                modalRoot.SetActive(true);
                modalRoot.transform.SetAsLastSibling();
            }
            transform.SetAsLastSibling();
            RefreshUI();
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

        private void ResolveDefaultOutfits()
        {
            var heroine = HeroineController.Instance;
            if (heroine == null || heroine.AvailableOutfits == null) return;

            foreach (var o in heroine.AvailableOutfits)
            {
                if (o == null) continue;
                if (casualOutfitSO == null && o.outfitId == "outfit_casual") casualOutfitSO = o;
                if (pajamasOutfitSO == null && o.outfitId == "outfit_pajamas") pajamasOutfitSO = o;
                if (apronOutfitSO == null && o.outfitId == "outfit_apron") apronOutfitSO = o;
            }
        }

        private void WireButtons()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }

            if (casualOutfitButton != null)
            {
                casualOutfitButton.onClick.RemoveAllListeners();
                casualOutfitButton.onClick.AddListener(() => EquipOutfit(casualOutfitSO, "ชุดอยู่บ้านสบายๆ"));
            }

            if (pajamasOutfitButton != null)
            {
                pajamasOutfitButton.onClick.RemoveAllListeners();
                pajamasOutfitButton.onClick.AddListener(() => EquipOutfit(pajamasOutfitSO, "ชุดนอนผ้าแพรนุ่ม"));
            }

            if (apronOutfitButton != null)
            {
                apronOutfitButton.onClick.RemoveAllListeners();
                apronOutfitButton.onClick.AddListener(() => EquipOutfit(apronOutfitSO, "ชุดผ้ากันเปื้อนลายจุด"));
            }

            if (toggleGenderButton != null)
            {
                toggleGenderButton.onClick.RemoveAllListeners();
                toggleGenderButton.onClick.AddListener(OnToggleGender);
            }

            if (toggleStudioButton != null)
            {
                toggleStudioButton.onClick.RemoveAllListeners();
                toggleStudioButton.onClick.AddListener(OnToggleStudio);
            }

            if (happyEmotionButton != null)
            {
                happyEmotionButton.onClick.RemoveAllListeners();
                happyEmotionButton.onClick.AddListener(() => HeroineController.Instance?.EmotionBubble?.ShowEmotion(EmotionType.Happy, 2.5f));
            }

            if (ideaEmotionButton != null)
            {
                ideaEmotionButton.onClick.RemoveAllListeners();
                ideaEmotionButton.onClick.AddListener(() => HeroineController.Instance?.EmotionBubble?.ShowEmotion(EmotionType.Idea, 2.5f));
            }

            if (shockEmotionButton != null)
            {
                shockEmotionButton.onClick.RemoveAllListeners();
                shockEmotionButton.onClick.AddListener(() => HeroineController.Instance?.EmotionBubble?.ShowEmotion(EmotionType.Shocked, 2.5f));
            }

            if (loveEmotionButton != null)
            {
                loveEmotionButton.onClick.RemoveAllListeners();
                loveEmotionButton.onClick.AddListener(() => HeroineController.Instance?.EmotionBubble?.ShowEmotion(EmotionType.Love, 2.5f));
            }
        }

        private void EquipOutfit(HeroineOutfitSO outfit, string name)
        {
            if (outfit == null) return;
            HeroineController.Instance?.EquipOutfit(outfit);
            EventBus.TriggerToast($"เปลี่ยนชุดนางเอกเป็น: {name}", 2.0f);
            RefreshUI();
        }

        private void OnToggleGender()
        {
            var saveMgr = SaveManager.Instance;
            if (saveMgr == null) return;

            var prof = saveMgr.Profile;
            PlayerGender next = prof.playerGender == PlayerGender.Male ? PlayerGender.Female : PlayerGender.Male;
            saveMgr.UpdatePlayerProfile(prof.playerName, next, prof.studioName);
            EventBus.TriggerToast($"เปลี่ยนเพศตัวเอกเป็น: {(next == PlayerGender.Male ? "ชาย" : "หญิง")}", 2.0f);
            RefreshUI();
        }

        private void OnToggleStudio()
        {
            var saveMgr = SaveManager.Instance;
            if (saveMgr == null) return;

            var prof = saveMgr.Profile;
            if (string.IsNullOrEmpty(customStudioNameCache) && prof.studioName != "C&C Studio")
            {
                customStudioNameCache = prof.studioName;
            }

            string altName = !string.IsNullOrEmpty(customStudioNameCache) ? customStudioNameCache : "Code & Canvas Indie";
            string nextStudio = prof.studioName == "C&C Studio" ? altName : "C&C Studio";
            saveMgr.UpdatePlayerProfile(prof.playerName, prof.playerGender, nextStudio);
            EventBus.TriggerToast($"อัปเดตชื่อสตูดิโอเป็น: {nextStudio}", 2.0f);
            RefreshUI();
        }

        public void RefreshUI()
        {
            var heroine = HeroineController.Instance;
            if (currentOutfitLabel != null && heroine != null)
            {
                string oName = heroine.CurrentOutfit != null ? heroine.CurrentOutfit.outfitName : "ชุดอยู่บ้าน";
                currentOutfitLabel.text = $"ชุดปัจจุบัน: <color=#66ddff>{oName}</color>";
            }

            if (dynamicOutfitContainer != null && heroine != null && heroine.AvailableOutfits != null)
            {
                foreach (var b in spawnedOutfitButtons)
                {
                    if (b != null) Destroy(b);
                }
                spawnedOutfitButtons.Clear();

                TMP_FontAsset resolvedFont = outfitFontAsset != null
                    ? outfitFontAsset
                    : (currentOutfitLabel != null && currentOutfitLabel.font != null ? currentOutfitLabel.font : TMP_Settings.defaultFontAsset);

                foreach (var outfit in heroine.AvailableOutfits)
                {
                    if (outfit == null) continue;
                    var oCapture = outfit;
                    var btnGO = new GameObject($"Outfit_{outfit.outfitId}", typeof(RectTransform), typeof(Image), typeof(Button));
                    btnGO.transform.SetParent(dynamicOutfitContainer, false);
                    spawnedOutfitButtons.Add(btnGO);

                    var rt = btnGO.GetComponent<RectTransform>();
                    rt.sizeDelta = new Vector2(160f, 40f);

                    var img = btnGO.GetComponent<Image>();
                    bool isEquipped = heroine.CurrentOutfit == outfit;
                    img.color = isEquipped ? new Color(0.2f, 0.6f, 0.9f, 0.95f) : new Color(0.18f, 0.20f, 0.28f, 0.90f);

                    var txtGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                    txtGO.transform.SetParent(btnGO.transform, false);
                    var tRT = txtGO.GetComponent<RectTransform>();
                    tRT.anchorMin = Vector2.zero;
                    tRT.anchorMax = Vector2.one;
                    tRT.offsetMin = Vector2.zero;
                    tRT.offsetMax = Vector2.zero;

                    var txt = txtGO.GetComponent<TextMeshProUGUI>();
                    if (resolvedFont != null) txt.font = resolvedFont;
                    txt.fontSize = 14f;
                    txt.alignment = TextAlignmentOptions.Center;
                    txt.color = Color.white;
                    txt.raycastTarget = false;
                    txt.text = outfit.outfitName;

                    var btn = btnGO.GetComponent<Button>();
                    btn.onClick.AddListener(() => EquipOutfit(oCapture, oCapture.outfitName));
                }
            }

            var saveMgr = SaveManager.Instance;
            if (saveMgr != null)
            {
                var prof = saveMgr.Profile;
                if (playerNameLabel != null) playerNameLabel.text = $"โปรแกรมเมอร์: <b>{prof.playerName}</b>";
                if (genderLabel != null) genderLabel.text = $"เพศ: <b>{(prof.playerGender == PlayerGender.Male ? "ชาย" : "หญิง")}</b>";
                if (studioNameLabel != null) studioNameLabel.text = $"สตูดิโอ: <color=#ffff66><b>{prof.studioName}</b></color>";
            }
        }
    }
}
