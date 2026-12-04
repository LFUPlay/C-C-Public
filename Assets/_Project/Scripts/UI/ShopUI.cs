using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CC.Core;
using CC.Systems.Project;
using CC.Systems.Stats;
using CC.Systems.SaveLoad;
using CC.Systems.Actions;

namespace CC.UI
{
    /// <summary>
    /// CreatorOS Modal Shop interface displaying categorized items (Convenience, Tech Mall, Cafe & Bakery).
    /// Handles buy actions, passive/instant item rewards, and persistent upgrades.
    /// </summary>
    public class ShopUI : MonoBehaviour
    {
        public static ShopUI Instance { get; private set; }

        [Header("Modal Root & Animations")]
        [SerializeField] private GameObject modalRoot;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Button backdropButton;

        [Header("Header Elements")]
        [SerializeField] private TextMeshProUGUI playerMoneyLabel;
        [SerializeField] private Button closeButton;

        [Header("Store Category Tabs")]
        [SerializeField] private Button tabAllButton;
        [SerializeField] private Button tabConvenienceButton;
        [SerializeField] private Button tabTechButton;
        [SerializeField] private Button tabCafeButton;

        [Header("Scroll Container")]
        [SerializeField] private Transform itemContainer;
        [SerializeField] private GameObject itemCardPrefab;

        [Header("Typography")]
        [SerializeField] private TMP_FontAsset fontAsset;
        [SerializeField] private TMP_FontAsset boldFontAsset;

        private readonly List<GameObject> spawnedCards = new List<GameObject>();
        private StoreType activeFilterStore = StoreType.All;
        private bool isLockedToSingleStore = false;
        private bool isOpen = false;

        public bool IsOpen => isOpen;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (modalRoot == null) modalRoot = gameObject;
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (backdropButton == null) backdropButton = GetComponent<Button>();

            EnsureFonts();
            WireButtons();
            SetVisible(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            WireButtons();
            EnsureVerticalScrollbar();
            if (!isOpen)
            {
                SetVisible(false);
            }
        }

        private void EnsureVerticalScrollbar()
        {
            var scrollRect = GetComponentInChildren<ScrollRect>(true);
            if (scrollRect == null || scrollRect.verticalScrollbar != null) return;

            var sbGO = new GameObject("VerticalScrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
            sbGO.transform.SetParent(scrollRect.transform, false);

            var sbRT = sbGO.GetComponent<RectTransform>();
            sbRT.anchorMin = new Vector2(1f, 0f);
            sbRT.anchorMax = new Vector2(1f, 1f);
            sbRT.pivot = new Vector2(1f, 0.5f);
            sbRT.anchoredPosition = new Vector2(-2f, 0f);
            sbRT.sizeDelta = new Vector2(10f, -8f);

            var trackImg = sbGO.GetComponent<Image>();
            trackImg.color = new Color(0.08f, 0.11f, 0.18f, 0.85f);

            var slidingArea = new GameObject("Sliding Area", typeof(RectTransform));
            slidingArea.transform.SetParent(sbGO.transform, false);
            var saRT = slidingArea.GetComponent<RectTransform>();
            saRT.anchorMin = Vector2.zero;
            saRT.anchorMax = Vector2.one;
            saRT.offsetMin = Vector2.zero;
            saRT.offsetMax = Vector2.zero;

            var handleGO = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleGO.transform.SetParent(slidingArea.transform, false);
            var hRT = handleGO.GetComponent<RectTransform>();
            hRT.anchorMin = Vector2.zero;
            hRT.anchorMax = Vector2.one;
            hRT.offsetMin = Vector2.zero;
            hRT.offsetMax = Vector2.zero;

            var handleImg = handleGO.GetComponent<Image>();
            handleImg.color = new Color(0.42f, 0.62f, 0.96f, 0.9f);

            var sb = sbGO.GetComponent<Scrollbar>();
            sb.direction = Scrollbar.Direction.BottomToTop;
            sb.handleRect = hRT;
            sb.targetGraphic = handleImg;

            scrollRect.verticalScrollbar = sb;
            scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            scrollRect.verticalScrollbarSpacing = 6f;
        }

        private void EnsureFonts()
        {
            if (fontAsset == null && playerMoneyLabel != null)
            {
                fontAsset = playerMoneyLabel.font;
            }
            if (fontAsset == null)
            {
                fontAsset = TMP_Settings.defaultFontAsset;
            }
            if (boldFontAsset == null)
            {
                boldFontAsset = fontAsset;
            }
        }

        private void WireButtons()
        {
            if (backdropButton == null) backdropButton = GetComponent<Button>();
            if (backdropButton != null)
            {
                backdropButton.onClick.RemoveAllListeners();
                backdropButton.onClick.AddListener(Close);
            }

            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }

            if (tabAllButton != null)
            {
                tabAllButton.onClick.RemoveAllListeners();
                tabAllButton.onClick.AddListener(() => SwitchStoreTab(StoreType.All));
            }

            if (tabConvenienceButton != null)
            {
                tabConvenienceButton.onClick.RemoveAllListeners();
                tabConvenienceButton.onClick.AddListener(() => SwitchStoreTab(StoreType.ConvenienceStore));
            }

            if (tabTechButton != null)
            {
                tabTechButton.onClick.RemoveAllListeners();
                tabTechButton.onClick.AddListener(() => SwitchStoreTab(StoreType.TechMall));
            }

            if (tabCafeButton != null)
            {
                tabCafeButton.onClick.RemoveAllListeners();
                tabCafeButton.onClick.AddListener(() => SwitchStoreTab(StoreType.CafeBakery));
            }
        }

        public void Open()
        {
            isLockedToSingleStore = false;
            OpenInternal();
        }

        public void OpenStore(StoreType storeType)
        {
            activeFilterStore = storeType;
            isLockedToSingleStore = storeType != StoreType.All;
            OpenInternal();
        }

        private void OpenInternal()
        {
            isOpen = true;
            gameObject.SetActive(true);
            if (modalRoot != null) modalRoot.SetActive(true);

            bool isDay1Lunch = HourlyActionManager.Instance != null && HourlyActionManager.Instance.IsDay1LunchShopPending;
            if (isDay1Lunch)
            {
                activeFilterStore = StoreType.ConvenienceStore;
                isLockedToSingleStore = true;
            }

            SetVisible(true);
            RefreshTabsUI();
            RefreshShop();
        }

        public void Close()
        {
            // During Day 1 Lunch mandatory tutorial, keep shop open until lunch is bought
            if (HourlyActionManager.Instance != null && HourlyActionManager.Instance.IsDay1LunchShopPending)
            {
                return;
            }

            ForceClose();
        }

        private void ForceClose()
        {
            isOpen = false;
            isLockedToSingleStore = false;
            activeFilterStore = StoreType.All;
            SetVisible(false);
            OutingManager.Instance?.CompletePendingPostOutingFlow();
        }

        public void Toggle()
        {
            if (isOpen) Close();
            else Open();
        }

        private void SetVisible(bool visible)
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup != null)
            {
                canvasGroup.alpha = visible ? 1f : 0f;
                canvasGroup.blocksRaycasts = visible;
                canvasGroup.interactable = visible;
            }
            if (modalRoot != null && canvasGroup == null)
            {
                modalRoot.SetActive(visible);
            }
        }

        public void SwitchStoreTab(StoreType type)
        {
            if (isLockedToSingleStore && type != activeFilterStore) return;
            activeFilterStore = type;
            RefreshTabsUI();
            RefreshShop();
        }

        private void RefreshTabsUI()
        {
            bool isDay1Lunch = HourlyActionManager.Instance != null && HourlyActionManager.Instance.IsDay1LunchShopPending;
            bool lockSingle = isLockedToSingleStore || isDay1Lunch;

            if (tabAllButton != null) tabAllButton.gameObject.SetActive(!lockSingle);
            if (tabConvenienceButton != null) tabConvenienceButton.gameObject.SetActive(!lockSingle || activeFilterStore == StoreType.ConvenienceStore);
            if (tabTechButton != null) tabTechButton.gameObject.SetActive(!lockSingle || activeFilterStore == StoreType.TechMall);
            if (tabCafeButton != null) tabCafeButton.gameObject.SetActive(!lockSingle || activeFilterStore == StoreType.CafeBakery);
            if (closeButton != null) closeButton.gameObject.SetActive(!isDay1Lunch);
            if (backdropButton != null) backdropButton.interactable = !isDay1Lunch;

            UpdateTabVisual(tabAllButton, activeFilterStore == StoreType.All);
            UpdateTabVisual(tabConvenienceButton, activeFilterStore == StoreType.ConvenienceStore);
            UpdateTabVisual(tabTechButton, activeFilterStore == StoreType.TechMall);
            UpdateTabVisual(tabCafeButton, activeFilterStore == StoreType.CafeBakery);
        }

        private void UpdateTabVisual(Button tabBtn, bool isActive)
        {
            if (tabBtn == null) return;
            var img = tabBtn.GetComponent<Image>();
            if (img != null)
            {
                img.color = isActive
                    ? new Color(0.25f, 0.45f, 0.85f, 0.95f)
                    : new Color(0.14f, 0.16f, 0.22f, 0.70f);
            }
        }

        public void RefreshShop()
        {
            EnsureFonts();
            var statMgr = StatManager.Instance;
            var shopMgr = ShopManager.Instance;
            var saveMgr = SaveManager.Instance;

            if (playerMoneyLabel != null && statMgr != null)
            {
                playerMoneyLabel.text = $"เงินกองกลาง: <color=#4ECCA3><b>${statMgr.Money:N0}</b></color>";
            }

            foreach (var go in spawnedCards)
            {
                if (go != null) Destroy(go);
            }
            spawnedCards.Clear();

            if (shopMgr == null || itemContainer == null) return;

            var itemsToDisplay = shopMgr.GetItemsByStore(activeFilterStore);
            if (itemsToDisplay == null) return;

            int currentCodingSkill = saveMgr != null ? saveMgr.Progression.GetFlag("coding_skill_level", 1) : 1;

            foreach (var item in itemsToDisplay)
            {
                if (item == null) continue;
                var itemCapture = item;

                bool isOwned = item.itemType == ItemType.PermanentUpgrade && shopMgr.IsUpgradeOwned(item.itemId);
                bool hasPrereq = item.requiredCodingSkillLevel <= 0 || currentCodingSkill >= item.requiredCodingSkillLevel;
                bool canAfford = statMgr != null && statMgr.Money >= item.price;
                bool canBuy = !isOwned && hasPrereq && canAfford;

                GameObject cardObj = itemCardPrefab != null
                    ? CreatePrefabItemCard(itemCapture, isOwned, hasPrereq, canAfford, canBuy)
                    : CreateProceduralItemCard(itemCapture, isOwned, hasPrereq, canAfford, canBuy);

                if (cardObj != null)
                {
                    spawnedCards.Add(cardObj);
                }
            }
        }

        private GameObject CreatePrefabItemCard(ItemDefinitionSO item, bool isOwned, bool hasPrereq, bool canAfford, bool canBuy)
        {
            var cardObj = Instantiate(itemCardPrefab, itemContainer);
            cardObj.name = "Card_" + item.itemId;

            var texts = cardObj.GetComponentsInChildren<TMP_Text>(true);
            if (texts.Length > 0)
            {
                texts[0].text = $"<b>{item.itemName}</b>  <color=#FFD166>${item.price:N0}</color>\n<size=12><color=#A6B5D0>{item.description}</color></size>";
            }

            var btn = cardObj.GetComponentInChildren<Button>(true);
            if (btn != null)
            {
                btn.interactable = canBuy;
                var btnLabel = btn.GetComponentInChildren<TMP_Text>(true);
                if (btnLabel != null)
                {
                    btnLabel.text = FormatBuyButtonText(item, isOwned, hasPrereq, canAfford);
                }
                btn.onClick.RemoveAllListeners();
                if (canBuy)
                {
                    btn.onClick.AddListener(() => HandleBuyClick(item));
                }
            }

            return cardObj;
        }

        private GameObject CreateProceduralItemCard(ItemDefinitionSO item, bool isOwned, bool hasPrereq, bool canAfford, bool canBuy)
        {
            var card = new GameObject("Card_" + item.itemId, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            card.transform.SetParent(itemContainer, false);

            var img = card.GetComponent<Image>();
            img.color = isOwned ? new Color(0.12f, 0.22f, 0.18f, 0.85f) : new Color(0.14f, 0.16f, 0.24f, 0.90f);
            img.raycastTarget = false;

            var rect = card.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(520f, 108f);
            var le = card.GetComponent<LayoutElement>();
            le.minHeight = 108f;
            le.preferredHeight = 108f;

            var tagGO = new GameObject("StoreTag", typeof(RectTransform), typeof(TextMeshProUGUI));
            tagGO.transform.SetParent(card.transform, false);
            var tagTMP = tagGO.GetComponent<TextMeshProUGUI>();
            tagTMP.font = fontAsset;
            tagTMP.fontSize = 11.5f;
            tagTMP.color = GetStoreTagColor(item.storeType);
            tagTMP.text = GetStoreTagName(item.storeType);
            tagTMP.raycastTarget = false;
            var tagRT = tagGO.GetComponent<RectTransform>();
            tagRT.anchorMin = new Vector2(0f, 1f);
            tagRT.anchorMax = new Vector2(0.72f, 1f);
            tagRT.pivot = new Vector2(0f, 1f);
            tagRT.anchoredPosition = new Vector2(16f, -8f);
            tagRT.sizeDelta = new Vector2(-24f, 18f);

            var textGO = new GameObject("InfoText", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGO.transform.SetParent(card.transform, false);
            var tmp = textGO.GetComponent<TextMeshProUGUI>();
            tmp.font = boldFontAsset ?? fontAsset;
            tmp.fontSize = 13.5f;
            tmp.lineSpacing = 2f;
            tmp.color = Color.white;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.text = $"<b>{item.itemName}</b>  <color=#FFD166>${item.price:N0}</color>\n<size=12><color=#A6B5D0>{item.description}</color></size>";
            tmp.raycastTarget = false;

            var textRT = textGO.GetComponent<RectTransform>();
            textRT.anchorMin = new Vector2(0f, 0f);
            textRT.anchorMax = new Vector2(0.72f, 1f);
            textRT.offsetMin = new Vector2(16f, 8f);
            textRT.offsetMax = new Vector2(-10f, -28f);

            var btnGO = new GameObject("BuyBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGO.transform.SetParent(card.transform, false);

            var bImg = btnGO.GetComponent<Image>();
            bImg.color = isOwned ? new Color(0.20f, 0.45f, 0.30f, 0.85f) : (canBuy ? new Color(0.18f, 0.65f, 0.45f, 1f) : new Color(0.35f, 0.38f, 0.45f, 0.6f));
            bImg.raycastTarget = true;

            var bRT = btnGO.GetComponent<RectTransform>();
            bRT.anchorMin = new Vector2(0.74f, 0.20f);
            bRT.anchorMax = new Vector2(0.97f, 0.80f);
            bRT.offsetMin = Vector2.zero;
            bRT.offsetMax = Vector2.zero;

            var btn = btnGO.GetComponent<Button>();
            btn.targetGraphic = bImg;
            btn.interactable = canBuy;

            var btnTextGO = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            btnTextGO.transform.SetParent(btnGO.transform, false);
            var bt = btnTextGO.GetComponent<TextMeshProUGUI>();
            bt.font = boldFontAsset ?? fontAsset;
            bt.fontSize = 14f;
            bt.color = Color.white;
            bt.alignment = TextAlignmentOptions.Center;
            bt.raycastTarget = false;
            bt.text = FormatBuyButtonText(item, isOwned, hasPrereq, canAfford);

            var btRT = btnTextGO.GetComponent<RectTransform>();
            btRT.anchorMin = Vector2.zero;
            btRT.anchorMax = Vector2.one;
            btRT.offsetMin = Vector2.zero;
            btRT.offsetMax = Vector2.zero;

            if (canBuy)
            {
                btn.onClick.AddListener(() => HandleBuyClick(item));
            }

            return card;
        }

        private string FormatBuyButtonText(ItemDefinitionSO item, bool isOwned, bool hasPrereq, bool canAfford)
        {
            if (isOwned) return "มีแล้ว";
            if (!hasPrereq) return $"Coding Lv.{item.requiredCodingSkillLevel}";
            if (!canAfford) return "เงินไม่พอ";
            return $"ซื้อ (${item.price})";
        }

        private void HandleBuyClick(ItemDefinitionSO item)
        {
            string msg = null;
            bool success = ShopManager.Instance != null && ShopManager.Instance.TryBuyItem(item, out msg);
            if (success)
            {
                var actionMgr = HourlyActionManager.Instance;
                if (actionMgr != null && actionMgr.IsDay1LunchShopPending)
                {
                    ForceClose();
                    actionMgr.CompleteDay1LunchShopping();
                    return;
                }
                RefreshShop();
            }
            else if (!string.IsNullOrEmpty(msg))
            {
                EventBus.TriggerToast(msg, 3f);
            }
        }

        private string GetStoreTagName(StoreType type)
        {
            return type switch
            {
                StoreType.ConvenienceStore => "มินิมาร์ท",
                StoreType.TechMall => "ย่านไอทีมอลล์",
                StoreType.CafeBakery => "คาเฟ่ & เบเกอรี่",
                _ => "ทั่วไป"
            };
        }

        private Color GetStoreTagColor(StoreType type)
        {
            return type switch
            {
                StoreType.ConvenienceStore => new Color(0.4f, 0.85f, 0.65f),
                StoreType.TechMall => new Color(0.4f, 0.75f, 1f),
                StoreType.CafeBakery => new Color(1f, 0.65f, 0.8f),
                _ => new Color(0.8f, 0.8f, 0.8f)
            };
        }
    }
}
