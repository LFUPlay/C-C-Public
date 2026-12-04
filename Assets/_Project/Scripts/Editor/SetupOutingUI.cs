using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using CC.UI;
using CC.Systems.Project;

namespace CC.Editor
{
    public static class SetupOutingUI
    {
        private const string ASSET_FOLDER = "Assets/_Project/Art/UI/CreatorOS";

        [MenuItem("Tools/C&C/Setup Outing & Dating Systems", false, 12)]
        public static void SetupOutingSystem()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Art/Fonts/Prompt-Medium SDF.asset");
            var boldFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Art/Fonts/Prompt-Bold SDF.asset");

            var windowSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ASSET_FOLDER}/creator_os_window_frame.png");
            var cardSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ASSET_FOLDER}/creator_card_button.png");
            var capsuleSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ASSET_FOLDER}/creator_capsule_pill.png");
            var polaroidSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ASSET_FOLDER}/creator_polaroid_card.png");
            var cityMapSprite = EnsureSpriteAsset($"{ASSET_FOLDER}/City.png");

            // 0. Populate default City Map coordinates & labels on OutingDestinationSO assets
            ConfigureDefaultOutingMapData();

            // 1. Ensure OutingManager on --- CORE SYSTEMS ---
            var coreSystemsGO = GameObject.Find("--- CORE SYSTEMS ---");
            if (coreSystemsGO != null)
            {
                var outingMgr = coreSystemsGO.GetComponent<OutingManager>();
                if (outingMgr == null) outingMgr = coreSystemsGO.AddComponent<OutingManager>();
                outingMgr.ReloadAllDestinations();
                Debug.Log("<color=#4ECCA3><b>[Outing Setup]</b></color> ✔️ OutingManager verified on --- CORE SYSTEMS ---");
            }

            var canvasGO = GameObject.Find("--- GAME HUD CANVAS ---");
            if (canvasGO == null)
            {
                Debug.LogError("[Outing Setup] ❌ --- GAME HUD CANVAS --- not found in scene!");
                return;
            }

            // 2. Setup Buttons on HourlyActionContainer
            var hourlyActionGO = canvasGO.transform.Find("HourlyActionContainer")?.gameObject;
            if (hourlyActionGO != null)
            {
                SetupHourlyActionButtons(hourlyActionGO, cardSprite, font, boldFont);
            }

            // 3. Setup OutingModalContainer on Canvas (Interactive City Map)
            var outingModalGO = SetupOutingModal(canvasGO, windowSprite, cardSprite, capsuleSprite, polaroidSprite, cityMapSprite, font, boldFont);

            // 4. Setup ShopContainer on Canvas
            var shopModalGO = SetupShopModal(canvasGO, windowSprite, cardSprite, capsuleSprite, font, boldFont);

            // 5. Link OutingUI & ShopUI to UIManager
            var uiMgr = canvasGO.GetComponent<UIManager>();
            if (uiMgr != null)
            {
                var so = new SerializedObject(uiMgr);
                if (outingModalGO != null)
                {
                    var outingUI = outingModalGO.GetComponent<OutingUI>();
                    so.FindProperty("outingUI").objectReferenceValue = outingUI;
                }
                if (shopModalGO != null)
                {
                    var shopUI = shopModalGO.GetComponent<ShopUI>();
                    so.FindProperty("shopUI").objectReferenceValue = shopUI;
                }
                so.ApplyModifiedProperties();
                Debug.Log("<color=#4ECCA3><b>[Outing Setup]</b></color> ✔️ OutingUI & ShopUI wired into UIManager!");
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("<color=#4ECCA3><b>[Outing Setup]</b></color> 🎉 Successfully setup Outing & Dating Systems in active scene!");
        }

        private static void SetupHourlyActionButtons(GameObject hourlyGO, Sprite cardSprite, TMP_FontAsset font, TMP_FontAsset boldFont)
        {
            var hourlyUI = hourlyGO.GetComponent<HourlyActionUI>();
            if (hourlyUI == null) return;

            // Find or create Btn_GoErrand
            var errandTransform = hourlyGO.transform.Find("Btn_GoErrand");
            GameObject errandGO = errandTransform != null ? errandTransform.gameObject : null;
            if (errandGO == null)
            {
                errandGO = new GameObject("Btn_GoErrand", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                errandGO.transform.SetParent(hourlyGO.transform, false);
            }

            var eRT = errandGO.GetComponent<RectTransform>();
            eRT.sizeDelta = new Vector2(420f, 48f);

            var eLE = errandGO.GetComponent<LayoutElement>() ?? errandGO.AddComponent<LayoutElement>();
            eLE.minHeight = 48f;
            eLE.preferredHeight = 48f;
            eLE.flexibleHeight = 0f;

            var eImg = errandGO.GetComponent<Image>();
            eImg.sprite = cardSprite;
            eImg.type = Image.Type.Sliced;
            eImg.color = Color.white;
            eImg.raycastTarget = true;

            var eBtn = errandGO.GetComponent<Button>();
            eBtn.targetGraphic = eImg;
            var eColors = eBtn.colors;
            eColors.normalColor = Color.white;
            eColors.highlightedColor = new Color(1.1f, 1.1f, 1.2f, 1f);
            eColors.pressedColor = new Color(0.85f, 0.85f, 0.95f, 1f);
            eBtn.colors = eColors;

            // Label
            var eTextGO = errandGO.transform.Find("Text")?.gameObject;
            if (eTextGO == null)
            {
                eTextGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                eTextGO.transform.SetParent(errandGO.transform, false);
            }
            var eTextRT = eTextGO.GetComponent<RectTransform>();
            eTextRT.anchorMin = Vector2.zero;
            eTextRT.anchorMax = Vector2.one;
            eTextRT.offsetMin = new Vector2(24f, 4f);
            eTextRT.offsetMax = new Vector2(-16f, -4f);

            var eTmp = eTextGO.GetComponent<TextMeshProUGUI>();
            eTmp.font = boldFont ?? eTmp.font;
            eTmp.fontSize = 15f;
            eTmp.color = new Color(0.95f, 0.96f, 1f);
            eTmp.alignment = TextAlignmentOptions.MidlineLeft;
            eTmp.text = "ออกไปทำธุระ & ซื้อของ (1 ชม.)";
            eTmp.raycastTarget = false; // NEVER block button click!

            // Find or create Btn_AllDayDate
            var dateTransform = hourlyGO.transform.Find("Btn_AllDayDate");
            GameObject dateGO = dateTransform != null ? dateTransform.gameObject : null;
            if (dateGO == null)
            {
                dateGO = new GameObject("Btn_AllDayDate", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                dateGO.transform.SetParent(hourlyGO.transform, false);
            }

            var dRT = dateGO.GetComponent<RectTransform>();
            dRT.sizeDelta = new Vector2(420f, 48f);

            var dLE = dateGO.GetComponent<LayoutElement>() ?? dateGO.AddComponent<LayoutElement>();
            dLE.minHeight = 48f;
            dLE.preferredHeight = 48f;
            dLE.flexibleHeight = 0f;

            var dImg = dateGO.GetComponent<Image>();
            dImg.sprite = cardSprite;
            dImg.type = Image.Type.Sliced;
            dImg.color = new Color(1f, 0.92f, 0.96f, 1f);
            dImg.raycastTarget = true;

            var dBtn = dateGO.GetComponent<Button>();
            dBtn.targetGraphic = dImg;
            var dColors = dBtn.colors;
            dColors.normalColor = new Color(1f, 0.92f, 0.96f, 1f);
            dColors.highlightedColor = Color.white;
            dColors.pressedColor = new Color(0.95f, 0.8f, 0.88f, 1f);
            dColors.disabledColor = new Color(0.5f, 0.5f, 0.55f, 0.6f);
            dBtn.colors = dColors;

            // Label
            var dTextGO = dateGO.transform.Find("Text")?.gameObject;
            if (dTextGO == null)
            {
                dTextGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                dTextGO.transform.SetParent(dateGO.transform, false);
            }
            var dTextRT = dTextGO.GetComponent<RectTransform>();
            dTextRT.anchorMin = Vector2.zero;
            dTextRT.anchorMax = Vector2.one;
            dTextRT.offsetMin = new Vector2(24f, 4f);
            dTextRT.offsetMax = new Vector2(-16f, -4f);

            var dTmp = dTextGO.GetComponent<TextMeshProUGUI>();
            dTmp.font = boldFont ?? dTmp.font;
            dTmp.fontSize = 15f;
            dTmp.color = new Color(1f, 0.78f, 0.88f);
            dTmp.alignment = TextAlignmentOptions.MidlineLeft;
            dTmp.text = "ออกไปเที่ยวเต็มวัน (ถึง 19:00 น.)";
            dTmp.raycastTarget = false; // NEVER block button click!

            // Wire into HourlyActionUI via SerializedObject
            var so = new SerializedObject(hourlyUI);
            so.FindProperty("errandButton").objectReferenceValue = eBtn;
            so.FindProperty("allDayDateButton").objectReferenceValue = dBtn;
            so.FindProperty("allDayDateLabel").objectReferenceValue = dTmp;
            so.ApplyModifiedProperties();

            // Set hierarchy order nicely before Sleep button
            var sleepBtn = hourlyGO.transform.Find("Btn_Sleep");
            if (sleepBtn != null)
            {
                int sleepIdx = sleepBtn.GetSiblingIndex();
                errandGO.transform.SetSiblingIndex(sleepIdx);
                dateGO.transform.SetSiblingIndex(sleepIdx + 1);
            }
        }

        private static Sprite EnsureSpriteAsset(string assetPath)
        {
            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer &&
                importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static void ConfigureDefaultOutingMapData()
        {
            string[] guids = AssetDatabase.FindAssets("t:OutingDestinationSO", new[] { "Assets/_Project/Resources/Outings" });
            int updated = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var so = AssetDatabase.LoadAssetAtPath<OutingDestinationSO>(path);
                if (so == null) continue;

                so.mapPosition = OutingUI.GetDefaultMapPosition(so.destinationId, so.outingType);
                so.shortMapLabel = OutingUI.GetDefaultShortLabel(so.destinationId, so.destinationName);
                so.mapPinEmoji = OutingUI.GetDefaultPinEmoji(so.destinationId, so.outingType);

                EditorUtility.SetDirty(so);
                updated++;
            }

            if (updated > 0)
            {
                AssetDatabase.SaveAssets();
                Debug.Log($"<color=#4ECCA3><b>[Outing Setup]</b></color> 🗺️ Configured City Map coordinates on {updated} OutingDestinationSO assets.");
            }
        }

        private static GameObject SetupOutingModal(GameObject canvasGO, Sprite windowSprite, Sprite cardSprite, Sprite capsuleSprite, Sprite polaroidSprite, Sprite cityMapSprite, TMP_FontAsset font, TMP_FontAsset boldFont)
        {
            var modalTransform = canvasGO.transform.Find("OutingModalContainer");
            GameObject modalGO = modalTransform != null ? modalTransform.gameObject : null;
            if (modalGO == null)
            {
                modalGO = new GameObject("OutingModalContainer", typeof(RectTransform), typeof(CanvasGroup), typeof(OutingUI));
                modalGO.transform.SetParent(canvasGO.transform, false);
            }

            // CRITICAL: Must be active so Awake runs and coroutines work smoothly! Visibility is controlled by CanvasGroup.
            modalGO.SetActive(true);

            var rootRT = modalGO.GetComponent<RectTransform>();
            rootRT.anchorMin = Vector2.zero;
            rootRT.anchorMax = Vector2.one;
            rootRT.offsetMin = Vector2.zero;
            rootRT.offsetMax = Vector2.zero;

            var cg = modalGO.GetComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.interactable = false;
            cg.blocksRaycasts = false;

            // Backdrop Button
            var backdrop = modalGO.transform.Find("BackdropCloseButton")?.gameObject;
            if (backdrop == null)
            {
                backdrop = new GameObject("BackdropCloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
                backdrop.transform.SetParent(modalGO.transform, false);
            }
            var bRT = backdrop.GetComponent<RectTransform>();
            bRT.anchorMin = Vector2.zero;
            bRT.anchorMax = Vector2.one;
            bRT.offsetMin = Vector2.zero;
            bRT.offsetMax = Vector2.zero;
            var bImg = backdrop.GetComponent<Image>();
            bImg.color = new Color(0.04f, 0.05f, 0.09f, 0.75f);
            bImg.raycastTarget = true;
            var bBtn = backdrop.GetComponent<Button>();
            bBtn.targetGraphic = bImg;

            // Window
            var window = modalGO.transform.Find("Window")?.gameObject;
            if (window == null)
            {
                window = new GameObject("Window", typeof(RectTransform), typeof(Image));
                window.transform.SetParent(modalGO.transform, false);
            }
            var wRT = window.GetComponent<RectTransform>();
            wRT.anchorMin = new Vector2(0.5f, 0.5f);
            wRT.anchorMax = new Vector2(0.5f, 0.5f);
            wRT.pivot = new Vector2(0.5f, 0.5f);
            wRT.sizeDelta = new Vector2(1800f, 960f);
            wRT.anchoredPosition = new Vector2(0f, -12f);

            var wImg = window.GetComponent<Image>();
            wImg.sprite = windowSprite;
            wImg.type = Image.Type.Sliced;
            wImg.color = Color.white;
            wImg.raycastTarget = true;

            // Header Title
            var titleGO = window.transform.Find("HeaderTitle")?.gameObject;
            if (titleGO == null)
            {
                titleGO = new GameObject("HeaderTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
                titleGO.transform.SetParent(window.transform, false);
            }
            var tRT = titleGO.GetComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0f, 1f);
            tRT.anchorMax = new Vector2(1f, 1f);
            tRT.pivot = new Vector2(0.5f, 1f);
            tRT.anchoredPosition = new Vector2(0f, -14f);
            tRT.sizeDelta = new Vector2(-80f, 40f);

            var titleTmp = titleGO.GetComponent<TextMeshProUGUI>();
            titleTmp.font = boldFont ?? titleTmp.font;
            titleTmp.fontSize = 23f;
            titleTmp.color = Color.white;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.text = "Creator OS — Outing & Dating Systems";
            titleTmp.raycastTarget = false;

            // Close Button (X)
            var closeGO = window.transform.Find("CloseButton")?.gameObject;
            if (closeGO == null)
            {
                closeGO = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
                closeGO.transform.SetParent(window.transform, false);
            }
            var cRT = closeGO.GetComponent<RectTransform>();
            cRT.anchorMin = new Vector2(1f, 1f);
            cRT.anchorMax = new Vector2(1f, 1f);
            cRT.pivot = new Vector2(1f, 1f);
            cRT.anchoredPosition = new Vector2(-18f, -14f);
            cRT.sizeDelta = new Vector2(42f, 42f);

            var cImg = closeGO.GetComponent<Image>();
            cImg.color = new Color(0.85f, 0.25f, 0.35f, 0.9f);
            cImg.raycastTarget = true;

            var cBtn = closeGO.GetComponent<Button>();
            cBtn.targetGraphic = cImg;

            var cText = closeGO.transform.Find("Text")?.GetComponent<TextMeshProUGUI>();
            if (cText == null)
            {
                var txtGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                txtGO.transform.SetParent(closeGO.transform, false);
                cText = txtGO.GetComponent<TextMeshProUGUI>();
            }
            cText.font = boldFont ?? cText.font;
            cText.text = "✕";
            cText.fontSize = 21f;
            cText.alignment = TextAlignmentOptions.Center;
            cText.color = Color.white;
            cText.raycastTarget = false;
            var ctRT = cText.GetComponent<RectTransform>();
            ctRT.anchorMin = Vector2.zero;
            ctRT.anchorMax = Vector2.one;
            ctRT.offsetMin = Vector2.zero;
            ctRT.offsetMax = Vector2.zero;

            // Status Bar (Time & Money)
            var timeStatusGO = window.transform.Find("TimeStatusText")?.gameObject;
            if (timeStatusGO == null)
            {
                timeStatusGO = new GameObject("TimeStatusText", typeof(RectTransform), typeof(TextMeshProUGUI));
                timeStatusGO.transform.SetParent(window.transform, false);
            }
            var tsRT = timeStatusGO.GetComponent<RectTransform>();
            tsRT.anchorMin = new Vector2(0f, 1f);
            tsRT.anchorMax = new Vector2(0.60f, 1f);
            tsRT.pivot = new Vector2(0f, 1f);
            tsRT.anchoredPosition = new Vector2(30f, -66f);
            tsRT.sizeDelta = new Vector2(0f, 28f);

            var tsTmp = timeStatusGO.GetComponent<TextMeshProUGUI>();
            tsTmp.font = font ?? tsTmp.font;
            tsTmp.fontSize = 16.5f;
            tsTmp.color = new Color(0.85f, 0.90f, 1f);
            tsTmp.text = "เวลาปัจจุบัน: 08:00 AM";
            tsTmp.raycastTarget = false;

            var moneyGO = window.transform.Find("PlayerMoneyText")?.gameObject;
            if (moneyGO == null)
            {
                moneyGO = new GameObject("PlayerMoneyText", typeof(RectTransform), typeof(TextMeshProUGUI));
                moneyGO.transform.SetParent(window.transform, false);
            }
            var mRT = moneyGO.GetComponent<RectTransform>();
            mRT.anchorMin = new Vector2(0.60f, 1f);
            mRT.anchorMax = new Vector2(1f, 1f);
            mRT.pivot = new Vector2(1f, 1f);
            mRT.anchoredPosition = new Vector2(-30f, -66f);
            mRT.sizeDelta = new Vector2(0f, 28f);

            var mTmp = moneyGO.GetComponent<TextMeshProUGUI>();
            mTmp.font = boldFont ?? mTmp.font;
            mTmp.fontSize = 17.5f;
            mTmp.color = new Color(1f, 0.85f, 0.4f);
            mTmp.alignment = TextAlignmentOptions.TopRight;
            mTmp.text = "เงินกองกลาง: $500";
            mTmp.raycastTarget = false;

            // Tabs Area
            var tabsGO = window.transform.Find("TabsGroup")?.gameObject;
            if (tabsGO == null)
            {
                tabsGO = new GameObject("TabsGroup", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                tabsGO.transform.SetParent(window.transform, false);
            }
            var tabsRT = tabsGO.GetComponent<RectTransform>();
            tabsRT.anchorMin = new Vector2(0f, 1f);
            tabsRT.anchorMax = new Vector2(1f, 1f);
            tabsRT.pivot = new Vector2(0.5f, 1f);
            tabsRT.anchoredPosition = new Vector2(0f, -100f);
            tabsRT.sizeDelta = new Vector2(-60f, 48f);

            var hlg = tabsGO.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 16f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = false;
            hlg.childControlHeight = true;
            hlg.childForceExpandHeight = true;

            // Filter Tabs: All / Errands / All-Day Dates
            var tabAll = CreateTabButton(tabsGO.transform, "Tab_All", "ทั้งหมด", cardSprite, boldFont);
            var tab1 = CreateTabButton(tabsGO.transform, "Tab_Errands", "ร้านค้า & ธุระ (1 ชม.)", cardSprite, boldFont);
            var tab2 = CreateTabButton(tabsGO.transform, "Tab_Date", "เที่ยวเต็มวัน (ถึง 1 ทุ่ม)", cardSprite, boldFont);
            tabAll.transform.SetSiblingIndex(0);
            tab1.transform.SetSiblingIndex(1);
            tab2.transform.SetSiblingIndex(2);

            // Clean up legacy DestinationArea if present
            var oldDestArea = window.transform.Find("DestinationArea")?.gameObject;
            if (oldDestArea != null) Object.DestroyImmediate(oldDestArea);

            // Left Side: Map Frame (holds 16:9 AspectRatioFitter MapViewport so City.png never stretches)
            var mapFrameGO = window.transform.Find("MapFrame")?.gameObject;
            if (mapFrameGO == null)
            {
                mapFrameGO = new GameObject("MapFrame", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
                mapFrameGO.transform.SetParent(window.transform, false);
            }
            var mfRT = mapFrameGO.GetComponent<RectTransform>();
            mfRT.anchorMin = new Vector2(0f, 0f);
            mfRT.anchorMax = new Vector2(0.745f, 1f);
            mfRT.pivot = new Vector2(0f, 0.5f);
            mfRT.offsetMin = new Vector2(28f, 24f);
            mfRT.offsetMax = new Vector2(-10f, -158f);

            var mfImg = mapFrameGO.GetComponent<Image>();
            mfImg.color = new Color(0.06f, 0.09f, 0.14f, 0.95f);
            mfImg.raycastTarget = false;

            // Clean up legacy direct child MapViewport if migrating into MapFrame
            var legacyViewport = window.transform.Find("MapViewport")?.gameObject;
            if (legacyViewport != null) Object.DestroyImmediate(legacyViewport);

            // Interactive 16:9 City Map Viewport inside MapFrame
            var mapViewportGO = mapFrameGO.transform.Find("MapViewport")?.gameObject;
            if (mapViewportGO == null)
            {
                mapViewportGO = new GameObject("MapViewport", typeof(RectTransform), typeof(AspectRatioFitter), typeof(RectMask2D));
                mapViewportGO.transform.SetParent(mapFrameGO.transform, false);
            }
            else
            {
                if (mapViewportGO.GetComponent<AspectRatioFitter>() == null) mapViewportGO.AddComponent<AspectRatioFitter>();
                if (mapViewportGO.GetComponent<RectMask2D>() == null) mapViewportGO.AddComponent<RectMask2D>();
            }

            var mvRT = mapViewportGO.GetComponent<RectTransform>();
            mvRT.anchorMin = Vector2.zero;
            mvRT.anchorMax = Vector2.one;
            mvRT.offsetMin = Vector2.zero;
            mvRT.offsetMax = Vector2.zero;

            var mvArf = mapViewportGO.GetComponent<AspectRatioFitter>();
            mvArf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            mvArf.aspectRatio = cityMapSprite != null && cityMapSprite.rect.height > 0f
                ? cityMapSprite.rect.width / cityMapSprite.rect.height
                : (16f / 9f);

            // Map Background Illustration
            var mapBgGO = mapViewportGO.transform.Find("MapBackground")?.gameObject;
            if (mapBgGO == null)
            {
                mapBgGO = new GameObject("MapBackground", typeof(RectTransform), typeof(Image));
                mapBgGO.transform.SetParent(mapViewportGO.transform, false);
            }
            var mbgRT = mapBgGO.GetComponent<RectTransform>();
            mbgRT.anchorMin = Vector2.zero;
            mbgRT.anchorMax = Vector2.one;
            mbgRT.offsetMin = Vector2.zero;
            mbgRT.offsetMax = Vector2.zero;

            var mbgImg = mapBgGO.GetComponent<Image>();
            mbgImg.sprite = cityMapSprite;
            mbgImg.color = Color.white;
            mbgImg.preserveAspect = false;
            mbgImg.raycastTarget = false;

            // Route Line (from Home Apartment to Selected Pin)
            var routeLineGO = mapViewportGO.transform.Find("RouteLine")?.gameObject;
            if (routeLineGO == null)
            {
                routeLineGO = new GameObject("RouteLine", typeof(RectTransform), typeof(Image));
                routeLineGO.transform.SetParent(mapViewportGO.transform, false);
            }
            var rlRT = routeLineGO.GetComponent<RectTransform>();
            rlRT.anchorMin = new Vector2(0.5f, 0.5f);
            rlRT.anchorMax = new Vector2(0.5f, 0.5f);
            rlRT.pivot = new Vector2(0f, 0.5f);
            rlRT.sizeDelta = new Vector2(100f, 4f);
            var rlImg = routeLineGO.GetComponent<Image>();
            rlImg.color = new Color(0.25f, 0.75f, 0.95f, 0.85f);
            rlImg.raycastTarget = false;
            routeLineGO.SetActive(false);

            // Home Apartment Marker (non-clickable anchor point at Landmark #1)
            var homeMarkerGO = mapViewportGO.transform.Find("HomeMarker")?.gameObject;
            if (homeMarkerGO == null)
            {
                homeMarkerGO = new GameObject("HomeMarker", typeof(RectTransform), typeof(Image), typeof(Outline));
                homeMarkerGO.transform.SetParent(mapViewportGO.transform, false);
            }
            var hmRT = homeMarkerGO.GetComponent<RectTransform>();
            hmRT.anchorMin = new Vector2(0.335f, 0.590f);
            hmRT.anchorMax = new Vector2(0.335f, 0.590f);
            hmRT.pivot = new Vector2(0.5f, 0.5f);
            hmRT.anchoredPosition = Vector2.zero;
            hmRT.sizeDelta = new Vector2(98f, 30f);

            var hmImg = homeMarkerGO.GetComponent<Image>();
            hmImg.color = new Color(0.95f, 0.52f, 0.20f, 0.96f);
            hmImg.raycastTarget = false;
            var hmOutline = homeMarkerGO.GetComponent<Outline>();
            hmOutline.effectColor = Color.white;
            hmOutline.effectDistance = new Vector2(1.8f, -1.8f);

            var hmLabel = homeMarkerGO.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
            if (hmLabel == null)
            {
                var hmTxtGO = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                hmTxtGO.transform.SetParent(homeMarkerGO.transform, false);
                hmLabel = hmTxtGO.GetComponent<TextMeshProUGUI>();
            }
            hmLabel.font = boldFont ?? font;
            hmLabel.text = "ห้องเช่า";
            hmLabel.fontSize = 11f;
            hmLabel.alignment = TextAlignmentOptions.Center;
            hmLabel.color = Color.white;
            hmLabel.raycastTarget = false;
            var hmLabelRT = hmLabel.GetComponent<RectTransform>();
            hmLabelRT.anchorMin = Vector2.zero;
            hmLabelRT.anchorMax = Vector2.one;
            hmLabelRT.offsetMin = Vector2.zero;
            hmLabelRT.offsetMax = Vector2.zero;

            // Pins Container (full stretch over MapViewport)
            var pinsContainerGO = mapViewportGO.transform.Find("PinsContainer")?.gameObject;
            if (pinsContainerGO == null)
            {
                pinsContainerGO = new GameObject("PinsContainer", typeof(RectTransform));
                pinsContainerGO.transform.SetParent(mapViewportGO.transform, false);
            }
            var pcRT = pinsContainerGO.GetComponent<RectTransform>();
            pcRT.anchorMin = Vector2.zero;
            pcRT.anchorMax = Vector2.one;
            pcRT.offsetMin = Vector2.zero;
            pcRT.offsetMax = Vector2.zero;

            // Right Side: Preview & Companion Selector Group
            var rightArea = window.transform.Find("RightArea")?.gameObject;
            if (rightArea == null)
            {
                rightArea = new GameObject("RightArea", typeof(RectTransform));
                rightArea.transform.SetParent(window.transform, false);
            }
            var raRT = rightArea.GetComponent<RectTransform>();
            raRT.anchorMin = new Vector2(0.755f, 0f);
            raRT.anchorMax = new Vector2(1f, 1f);
            raRT.offsetMin = new Vector2(10f, 24f);
            raRT.offsetMax = new Vector2(-28f, -158f);

            // Companion Selector (Solo vs Duo)
            var compGroup = rightArea.transform.Find("CompanionGroup")?.gameObject;
            if (compGroup == null)
            {
                compGroup = new GameObject("CompanionGroup", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                compGroup.transform.SetParent(rightArea.transform, false);
            }
            var cgRT = compGroup.GetComponent<RectTransform>();
            cgRT.anchorMin = new Vector2(0f, 1f);
            cgRT.anchorMax = new Vector2(1f, 1f);
            cgRT.pivot = new Vector2(0.5f, 1f);
            cgRT.anchoredPosition = Vector2.zero;
            cgRT.sizeDelta = new Vector2(0f, 56f);

            var cgHLG = compGroup.GetComponent<HorizontalLayoutGroup>();
            cgHLG.spacing = 12f;
            cgHLG.childControlWidth = true;
            cgHLG.childForceExpandWidth = true;
            cgHLG.childControlHeight = true;
            cgHLG.childForceExpandHeight = true;

            var soloBtn = CreateCompanionButton(compGroup.transform, "Btn_Solo", "ไปคนเดียว ($0)", cardSprite, boldFont);
            var duoBtn = CreateCompanionButton(compGroup.transform, "Btn_Duo", "ชวนเนวี่ (+$30)", cardSprite, boldFont);

            // Preview Box (VerticalLayoutGroup so Thai text NEVER overlaps)
            var previewBox = rightArea.transform.Find("PreviewBox")?.gameObject;
            if (previewBox == null)
            {
                previewBox = new GameObject("PreviewBox", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
                previewBox.transform.SetParent(rightArea.transform, false);
            }
            var pbRT = previewBox.GetComponent<RectTransform>();
            pbRT.anchorMin = new Vector2(0f, 0f);
            pbRT.anchorMax = new Vector2(1f, 1f);
            pbRT.offsetMin = new Vector2(0f, 76f);
            pbRT.offsetMax = new Vector2(0f, -66f);

            var pbImg = previewBox.GetComponent<Image>();
            pbImg.color = new Color(0.12f, 0.15f, 0.22f, 0.85f);
            pbImg.raycastTarget = false;

            var pbVlg = previewBox.GetComponent<VerticalLayoutGroup>() ?? previewBox.AddComponent<VerticalLayoutGroup>();
            pbVlg.padding = new RectOffset(20, 20, 18, 18);
            pbVlg.spacing = 14f;
            pbVlg.childAlignment = TextAnchor.UpperLeft;
            pbVlg.childControlWidth = true;
            pbVlg.childControlHeight = true;
            pbVlg.childForceExpandWidth = true;
            pbVlg.childForceExpandHeight = false;

            // Preview Title
            var pTitle = CreateTMPLabel(previewBox.transform, "PreviewTitle", "ชื่อสถานที่", boldFont, 21f, Vector2.zero, new Vector2(0f, 52f));
            pTitle.textWrappingMode = TextWrappingModes.Normal;
            pTitle.lineSpacing = 4f;
            var pAtmo = CreateTMPLabel(previewBox.transform, "PreviewAtmosphere", "\"บรรยากาศ...\"", font, 15.5f, Vector2.zero, new Vector2(0f, 64f));
            pAtmo.color = new Color(0.75f, 0.82f, 0.95f);
            pAtmo.textWrappingMode = TextWrappingModes.Normal;
            pAtmo.lineSpacing = 6f;

            var pCost = CreateTMPLabel(previewBox.transform, "PreviewCost", "ค่าใช้จ่าย: $0", boldFont, 17f, Vector2.zero, new Vector2(0f, 32f));
            pCost.textWrappingMode = TextWrappingModes.Normal;
            var pRewards = CreateTMPLabel(previewBox.transform, "PreviewRewards", "ผลลัพธ์: ...", font, 15.5f, Vector2.zero, new Vector2(0f, 140f));
            pRewards.textWrappingMode = TextWrappingModes.Normal;
            pRewards.lineSpacing = 10f;

            // Depart Button
            var departGO = rightArea.transform.Find("Btn_Depart")?.gameObject;
            if (departGO == null)
            {
                departGO = new GameObject("Btn_Depart", typeof(RectTransform), typeof(Image), typeof(Button));
                departGO.transform.SetParent(rightArea.transform, false);
            }
            var dBtnRT = departGO.GetComponent<RectTransform>();
            dBtnRT.anchorMin = new Vector2(0f, 0f);
            dBtnRT.anchorMax = new Vector2(1f, 0f);
            dBtnRT.pivot = new Vector2(0.5f, 0f);
            dBtnRT.anchoredPosition = Vector2.zero;
            dBtnRT.sizeDelta = new Vector2(0f, 64f);

            var depImg = departGO.GetComponent<Image>();
            depImg.sprite = capsuleSprite;
            depImg.type = Image.Type.Sliced;
            depImg.color = new Color(0.18f, 0.72f, 0.52f);
            depImg.raycastTarget = true;

            var depBtn = departGO.GetComponent<Button>();
            depBtn.targetGraphic = depImg;
            var depLabel = CreateTMPLabel(departGO.transform, "Label", "ออกเดินทาง", boldFont, 19f, Vector2.zero, Vector2.zero);
            depLabel.alignment = TextAlignmentOptions.Center;

            // 4. Setup Polaroid Summary Modal (Child of modalGO)
            var summaryGO = SetupSummaryModal(modalGO, polaroidSprite, capsuleSprite, font, boldFont);

            // Wire OutingUI serialized fields
            var outingUI = modalGO.GetComponent<OutingUI>();
            var so = new SerializedObject(outingUI);

            so.FindProperty("panelRoot").objectReferenceValue = modalGO;
            so.FindProperty("canvasGroup").objectReferenceValue = cg;
            so.FindProperty("windowRect").objectReferenceValue = wRT;
            so.FindProperty("backdropCloseButton").objectReferenceValue = bBtn;
            so.FindProperty("closeButton").objectReferenceValue = cBtn;

            so.FindProperty("headerTitleText").objectReferenceValue = titleTmp;
            so.FindProperty("timeStatusText").objectReferenceValue = tsTmp;
            so.FindProperty("playerMoneyText").objectReferenceValue = mTmp;

            so.FindProperty("tabAllButton").objectReferenceValue = tabAll.GetComponent<Button>();
            so.FindProperty("tabErrandsButton").objectReferenceValue = tab1.GetComponent<Button>();
            so.FindProperty("tabDateButton").objectReferenceValue = tab2.GetComponent<Button>();
            so.FindProperty("tabAllIndicator").objectReferenceValue = tabAll.GetComponent<Image>();
            so.FindProperty("tabErrandsIndicator").objectReferenceValue = tab1.GetComponent<Image>();
            so.FindProperty("tabDateIndicator").objectReferenceValue = tab2.GetComponent<Image>();

            so.FindProperty("mapViewport").objectReferenceValue = mvRT;
            so.FindProperty("mapBackgroundImage").objectReferenceValue = mbgImg;
            so.FindProperty("routeLineRect").objectReferenceValue = rlRT;
            so.FindProperty("routeLineImage").objectReferenceValue = rlImg;
            so.FindProperty("homeMarkerRect").objectReferenceValue = hmRT;
            so.FindProperty("homeNormalizedPosition").vector2Value = new Vector2(0.335f, 0.590f);
            so.FindProperty("pinsContainer").objectReferenceValue = pinsContainerGO.transform;
            so.FindProperty("destinationContainer").objectReferenceValue = pinsContainerGO.transform;
            so.FindProperty("companionSelectorGroup").objectReferenceValue = compGroup;
            so.FindProperty("soloButton").objectReferenceValue = soloBtn.GetComponent<Button>();
            so.FindProperty("duoButton").objectReferenceValue = duoBtn.GetComponent<Button>();
            so.FindProperty("soloActiveIndicator").objectReferenceValue = soloBtn.GetComponent<Image>();
            so.FindProperty("duoActiveIndicator").objectReferenceValue = duoBtn.GetComponent<Image>();

            so.FindProperty("previewGroup").objectReferenceValue = previewBox;
            so.FindProperty("previewTitleText").objectReferenceValue = pTitle;
            so.FindProperty("previewAtmosphereText").objectReferenceValue = pAtmo;
            so.FindProperty("previewCostText").objectReferenceValue = pCost;
            so.FindProperty("previewStatRewardsText").objectReferenceValue = pRewards;
            so.FindProperty("departButton").objectReferenceValue = depBtn;
            so.FindProperty("departButtonText").objectReferenceValue = depLabel;

            // Summary modal wires
            var summaryCg = summaryGO.GetComponent<CanvasGroup>();
            so.FindProperty("summaryModalRoot").objectReferenceValue = summaryGO;
            so.FindProperty("summaryCanvasGroup").objectReferenceValue = summaryCg;
            so.FindProperty("summaryTitleText").objectReferenceValue = summaryGO.transform.Find("Card/Title")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("summarySpeechText").objectReferenceValue = summaryGO.transform.Find("Card/Speech")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("summaryStatsDeltaText").objectReferenceValue = summaryGO.transform.Find("Card/StatsDelta")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("summaryOpenShopButton").objectReferenceValue = summaryGO.transform.Find("Card/Btn_OpenShop")?.GetComponent<Button>();
            so.FindProperty("summaryReturnHomeButton").objectReferenceValue = summaryGO.transform.Find("Card/Btn_ReturnHome")?.GetComponent<Button>();

            so.ApplyModifiedProperties();
            return modalGO;
        }

        private static GameObject SetupSummaryModal(GameObject parent, Sprite polaroidSprite, Sprite capsuleSprite, TMP_FontAsset font, TMP_FontAsset boldFont)
        {
            var summaryGO = parent.transform.Find("OutingSummaryModal")?.gameObject;
            if (summaryGO == null)
            {
                summaryGO = new GameObject("OutingSummaryModal", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
                summaryGO.transform.SetParent(parent.transform, false);
            }
            var sRT = summaryGO.GetComponent<RectTransform>();
            sRT.anchorMin = Vector2.zero;
            sRT.anchorMax = Vector2.one;
            sRT.offsetMin = Vector2.zero;
            sRT.offsetMax = Vector2.zero;

            var bgImg = summaryGO.GetComponent<Image>();
            bgImg.color = new Color(0.04f, 0.05f, 0.09f, 0.88f);
            bgImg.raycastTarget = true;

            // Polaroid Card
            var card = summaryGO.transform.Find("Card")?.gameObject;
            if (card == null)
            {
                card = new GameObject("Card", typeof(RectTransform), typeof(Image));
                card.transform.SetParent(summaryGO.transform, false);
            }
            var cRT = card.GetComponent<RectTransform>();
            cRT.anchorMin = new Vector2(0.5f, 0.5f);
            cRT.anchorMax = new Vector2(0.5f, 0.5f);
            cRT.pivot = new Vector2(0.5f, 0.5f);
            cRT.sizeDelta = new Vector2(560f, 620f);
            cRT.anchoredPosition = Vector2.zero;

            var cImg = card.GetComponent<Image>();
            cImg.sprite = polaroidSprite;
            cImg.type = Image.Type.Sliced;
            cImg.color = Color.white;
            cImg.raycastTarget = true;

            // Title
            var title = CreateTMPLabel(card.transform, "Title", "ความทรงจำกับเนวี่", boldFont, 20f, new Vector2(24f, -28f), new Vector2(-48f, 32f));
            title.alignment = TextAlignmentOptions.Center;
            title.color = new Color(0.18f, 0.15f, 0.25f);

            // Speech (Navy's quote)
            var speech = CreateTMPLabel(card.transform, "Speech", "\"เนวี่มีความสุขมากเลยค่ะ!\"", font, 15f, new Vector2(36f, -120f), new Vector2(-72f, 180f));
            speech.color = new Color(0.22f, 0.20f, 0.30f);
            speech.alignment = TextAlignmentOptions.TopLeft;
            speech.lineSpacing = 16f;

            // Stats Delta
            var stats = CreateTMPLabel(card.transform, "StatsDelta", "Affection +30   Trust +20\nFatigue -50%", boldFont, 15.5f, new Vector2(36f, -340f), new Vector2(-72f, 80f));
            stats.color = new Color(0.15f, 0.55f, 0.38f);
            stats.alignment = TextAlignmentOptions.Center;
            stats.lineSpacing = 14f;

            // Buttons: Open Store & Return Home
            var shopBtnGO = card.transform.Find("Btn_OpenShop")?.gameObject;
            if (shopBtnGO == null)
            {
                shopBtnGO = new GameObject("Btn_OpenShop", typeof(RectTransform), typeof(Image), typeof(Button));
                shopBtnGO.transform.SetParent(card.transform, false);
            }
            var sbRT = shopBtnGO.GetComponent<RectTransform>();
            sbRT.anchorMin = new Vector2(0.5f, 0f);
            sbRT.anchorMax = new Vector2(0.5f, 0f);
            sbRT.pivot = new Vector2(0.5f, 0f);
            sbRT.anchoredPosition = new Vector2(0f, 84f);
            sbRT.sizeDelta = new Vector2(340f, 46f);
            var sbImg = shopBtnGO.GetComponent<Image>();
            sbImg.sprite = capsuleSprite;
            sbImg.type = Image.Type.Sliced;
            sbImg.color = new Color(0.25f, 0.60f, 0.88f);
            sbImg.raycastTarget = true;
            var sbBtn = shopBtnGO.GetComponent<Button>();
            sbBtn.targetGraphic = sbImg;

            var sbLbl = CreateTMPLabel(shopBtnGO.transform, "Label", "แวะเปิดร้านค้าซื้อไอเทม", boldFont, 14.5f, Vector2.zero, Vector2.zero);
            sbLbl.alignment = TextAlignmentOptions.Center;

            var returnBtnGO = card.transform.Find("Btn_ReturnHome")?.gameObject;
            if (returnBtnGO == null)
            {
                returnBtnGO = new GameObject("Btn_ReturnHome", typeof(RectTransform), typeof(Image), typeof(Button));
                returnBtnGO.transform.SetParent(card.transform, false);
            }
            var rbRT = returnBtnGO.GetComponent<RectTransform>();
            rbRT.anchorMin = new Vector2(0.5f, 0f);
            rbRT.anchorMax = new Vector2(0.5f, 0f);
            rbRT.pivot = new Vector2(0.5f, 0f);
            rbRT.anchoredPosition = new Vector2(0f, 26f);
            rbRT.sizeDelta = new Vector2(340f, 48f);
            var rbImg = returnBtnGO.GetComponent<Image>();
            rbImg.sprite = capsuleSprite;
            rbImg.type = Image.Type.Sliced;
            rbImg.color = new Color(0.88f, 0.32f, 0.52f);
            rbImg.raycastTarget = true;
            var rbBtn = returnBtnGO.GetComponent<Button>();
            rbBtn.targetGraphic = rbImg;

            var rbLbl = CreateTMPLabel(returnBtnGO.transform, "Label", "กลับเข้าห้องคอนโด", boldFont, 16f, Vector2.zero, Vector2.zero);
            rbLbl.alignment = TextAlignmentOptions.Center;

            summaryGO.SetActive(false);
            return summaryGO;
        }

        private static GameObject CreateTabButton(Transform parent, string name, string label, Sprite cardSprite, TMP_FontAsset font)
        {
            var tr = parent.Find(name);
            var go = tr != null ? tr.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);

            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.minWidth = 240f;
            le.preferredWidth = 280f;
            le.flexibleWidth = 0f;

            var img = go.GetComponent<Image>();
            img.sprite = cardSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            img.raycastTarget = true;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            var txt = CreateTMPLabel(go.transform, "Label", label, font, 15f, Vector2.zero, Vector2.zero);
            txt.alignment = TextAlignmentOptions.Center;
            return go;
        }

        private static GameObject CreateCompanionButton(Transform parent, string name, string label, Sprite cardSprite, TMP_FontAsset font)
        {
            var tr = parent.Find(name);
            var go = tr != null ? tr.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            var img = go.GetComponent<Image>();
            img.sprite = cardSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            img.raycastTarget = true;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            var txt = CreateTMPLabel(go.transform, "Label", label, font, 14f, Vector2.zero, Vector2.zero);
            txt.alignment = TextAlignmentOptions.Center;
            return go;
        }

        private static TextMeshProUGUI CreateTMPLabel(Transform parent, string name, string text, TMP_FontAsset font, float size, Vector2 pos, Vector2 sizeDelta)
        {
            var tr = parent.Find(name);
            var go = tr != null ? tr.gameObject : new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);

            var rt = go.GetComponent<RectTransform>();
            if (sizeDelta == Vector2.zero)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
            else
            {
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = pos;
                rt.sizeDelta = sizeDelta;
            }

            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = font ?? tmp.font;
            tmp.fontSize = size;
            tmp.text = text;
            tmp.color = Color.white;
            tmp.raycastTarget = false; // CRITICAL: NEVER block button raycasts!
            return tmp;
        }

        private static GameObject SetupShopModal(GameObject canvasGO, Sprite windowSprite, Sprite cardSprite, Sprite capsuleSprite, TMP_FontAsset font, TMP_FontAsset boldFont)
        {
            var shopTransform = canvasGO.transform.Find("ShopContainer");
            GameObject shopGO = shopTransform != null ? shopTransform.gameObject : null;
            if (shopGO == null)
            {
                shopGO = new GameObject("ShopContainer", typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button), typeof(ShopUI));
                shopGO.transform.SetParent(canvasGO.transform, false);
            }

            // CRITICAL: Must be active so Awake runs and singleton Instance is initialized!
            shopGO.SetActive(true);

            var rootRT = shopGO.GetComponent<RectTransform>();
            rootRT.anchorMin = Vector2.zero;
            rootRT.anchorMax = Vector2.one;
            rootRT.offsetMin = Vector2.zero;
            rootRT.offsetMax = Vector2.zero;

            var cg = shopGO.GetComponent<CanvasGroup>() ?? shopGO.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.interactable = false;
            cg.blocksRaycasts = false;

            var bImg = shopGO.GetComponent<Image>() ?? shopGO.AddComponent<Image>();
            bImg.color = new Color(0.04f, 0.05f, 0.08f, 0.86f);
            bImg.raycastTarget = true;

            var bBtn = shopGO.GetComponent<Button>() ?? shopGO.AddComponent<Button>();
            bBtn.targetGraphic = bImg;

            // Window
            var windowTransform = shopGO.transform.Find("Window");
            var window = windowTransform != null ? windowTransform.gameObject : null;
            if (window == null)
            {
                window = new GameObject("Window", typeof(RectTransform), typeof(Image));
                window.transform.SetParent(shopGO.transform, false);
            }
            var wRT = window.GetComponent<RectTransform>();
            wRT.anchorMin = new Vector2(0.5f, 0.5f);
            wRT.anchorMax = new Vector2(0.5f, 0.5f);
            wRT.pivot = new Vector2(0.5f, 0.5f);
            wRT.sizeDelta = new Vector2(740f, 650f);
            wRT.anchoredPosition = Vector2.zero;

            var wImg = window.GetComponent<Image>() ?? window.AddComponent<Image>();
            if (windowSprite != null)
            {
                wImg.sprite = windowSprite;
                wImg.type = Image.Type.Sliced;
            }
            wImg.color = Color.white;
            wImg.raycastTarget = true; // Block clicks through window

            // Header (positioned cleanly below creator_os_window_frame top border)
            var headerTransform = window.transform.Find("Header");
            var headerGO = headerTransform != null ? headerTransform.gameObject : null;
            if (headerGO == null)
            {
                headerGO = new GameObject("Header", typeof(RectTransform));
                headerGO.transform.SetParent(window.transform, false);
            }
            // Clear any stray duplicate children from earlier builds
            for (int i = headerGO.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(headerGO.transform.GetChild(i).gameObject);
            }
            var hRT = headerGO.GetComponent<RectTransform>();
            hRT.anchorMin = new Vector2(0f, 1f);
            hRT.anchorMax = new Vector2(1f, 1f);
            hRT.pivot = new Vector2(0.5f, 1f);
            hRT.anchoredPosition = new Vector2(0f, -22f);
            hRT.sizeDelta = new Vector2(-48f, 38f);

            // Title
            var titleText = CreateTMPLabel(headerGO.transform, "TitleText", "ร้านค้าไอเทม & ของอัปเกรด", boldFont, 18f, new Vector2(0f, 0f), new Vector2(-48f, 36f));
            titleText.color = Color.white;
            titleText.alignment = TextAlignmentOptions.MidlineLeft;

            // Btn_Close
            var closeTransform = headerGO.transform.Find("Btn_Close");
            var closeGO = closeTransform != null ? closeTransform.gameObject : null;
            if (closeGO == null)
            {
                closeGO = new GameObject("Btn_Close", typeof(RectTransform), typeof(Image), typeof(Button));
                closeGO.transform.SetParent(headerGO.transform, false);
            }
            var cRT = closeGO.GetComponent<RectTransform>();
            cRT.anchorMin = new Vector2(1f, 0.5f);
            cRT.anchorMax = new Vector2(1f, 0.5f);
            cRT.pivot = new Vector2(1f, 0.5f);
            cRT.anchoredPosition = Vector2.zero;
            cRT.sizeDelta = new Vector2(36f, 36f);

            var cImg = closeGO.GetComponent<Image>() ?? closeGO.AddComponent<Image>();
            cImg.color = new Color(0.85f, 0.25f, 0.35f, 0.90f);
            cImg.raycastTarget = true;

            var cBtn = closeGO.GetComponent<Button>() ?? closeGO.AddComponent<Button>();
            cBtn.targetGraphic = cImg;

            var cTxt = CreateTMPLabel(closeGO.transform, "Label", "✕", boldFont, 18f, Vector2.zero, Vector2.zero);
            cTxt.color = Color.white;
            cTxt.alignment = TextAlignmentOptions.Center;

            // PlayerMoneyText
            var moneyTransform = window.transform.Find("PlayerMoneyText");
            var moneyGO = moneyTransform != null ? moneyTransform.gameObject : null;
            if (moneyGO == null)
            {
                moneyGO = new GameObject("PlayerMoneyText", typeof(RectTransform), typeof(TextMeshProUGUI));
                moneyGO.transform.SetParent(window.transform, false);
            }
            for (int i = moneyGO.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(moneyGO.transform.GetChild(i).gameObject);
            }
            var mRT = moneyGO.GetComponent<RectTransform>();
            mRT.anchorMin = new Vector2(0f, 1f);
            mRT.anchorMax = new Vector2(1f, 1f);
            mRT.pivot = new Vector2(0f, 1f);
            mRT.anchoredPosition = new Vector2(24f, -66f);
            mRT.sizeDelta = new Vector2(-48f, 28f);

            var moneyTMP = moneyGO.GetComponent<TextMeshProUGUI>() ?? moneyGO.AddComponent<TextMeshProUGUI>();
            moneyTMP.font = boldFont ?? moneyTMP.font;
            moneyTMP.fontSize = 15f;
            moneyTMP.color = new Color(1f, 0.85f, 0.3f);
            moneyTMP.raycastTarget = false;
            moneyTMP.text = "เงินกองกลาง: $0";

            // TabGroup
            var tabGroupTransform = window.transform.Find("TabGroup");
            var tabGroupGO = tabGroupTransform != null ? tabGroupTransform.gameObject : null;
            if (tabGroupGO == null)
            {
                tabGroupGO = new GameObject("TabGroup", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                tabGroupGO.transform.SetParent(window.transform, false);
            }
            var tgRT = tabGroupGO.GetComponent<RectTransform>();
            tgRT.anchorMin = new Vector2(0f, 1f);
            tgRT.anchorMax = new Vector2(1f, 1f);
            tgRT.pivot = new Vector2(0.5f, 1f);
            tgRT.anchoredPosition = new Vector2(0f, -100f);
            tgRT.sizeDelta = new Vector2(-48f, 38f);

            var hlg = tabGroupGO.GetComponent<HorizontalLayoutGroup>() ?? tabGroupGO.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            var tabAll = SetupTabButton(tabGroupGO.transform, "Tab_All", "ทั้งหมด", capsuleSprite, font);
            var tabConvenience = SetupTabButton(tabGroupGO.transform, "Tab_Convenience", "มินิมาร์ท", capsuleSprite, font);
            var tabTech = SetupTabButton(tabGroupGO.transform, "Tab_Tech", "ไอทีมอลล์", capsuleSprite, font);
            var tabCafe = SetupTabButton(tabGroupGO.transform, "Tab_Cafe", "คาเฟ่ & เบเกอรี่", capsuleSprite, font);
            foreach (var tabBtn in new[] { tabAll, tabConvenience, tabTech, tabCafe })
            {
                if (tabBtn == null) continue;
                var le = tabBtn.GetComponent<LayoutElement>() ?? tabBtn.gameObject.AddComponent<LayoutElement>();
                le.minWidth = 140f;
                le.preferredWidth = 152f;
                le.flexibleWidth = 0f;
            }

            // ScrollContainer
            var scrollTransform = window.transform.Find("ScrollContainer");
            var scrollGO = scrollTransform != null ? scrollTransform.gameObject : null;
            if (scrollGO == null)
            {
                scrollGO = new GameObject("ScrollContainer", typeof(RectTransform), typeof(ScrollRect), typeof(Image));
                scrollGO.transform.SetParent(window.transform, false);
            }
            var sRT = scrollGO.GetComponent<RectTransform>();
            sRT.anchorMin = Vector2.zero;
            sRT.anchorMax = Vector2.one;
            sRT.offsetMin = new Vector2(24f, 20f);
            sRT.offsetMax = new Vector2(-24f, -148f);

            var sImg = scrollGO.GetComponent<Image>() ?? scrollGO.AddComponent<Image>();
            sImg.color = new Color(0.08f, 0.10f, 0.16f, 0.4f);
            sImg.raycastTarget = false;

            var scrollRect = scrollGO.GetComponent<ScrollRect>() ?? scrollGO.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.scrollSensitivity = 25f;

            // Viewport
            var vpTransform = scrollGO.transform.Find("Viewport");
            var vpGO = vpTransform != null ? vpTransform.gameObject : null;
            if (vpGO == null)
            {
                vpGO = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
                vpGO.transform.SetParent(scrollGO.transform, false);
            }
            var vpRT = vpGO.GetComponent<RectTransform>();
            vpRT.anchorMin = Vector2.zero;
            vpRT.anchorMax = Vector2.one;
            vpRT.offsetMin = Vector2.zero;
            vpRT.offsetMax = Vector2.zero;
            scrollRect.viewport = vpRT;

            // Content
            var contentTransform = vpGO.transform.Find("Content");
            var contentGO = contentTransform != null ? contentTransform.gameObject : null;
            if (contentGO == null)
            {
                contentGO = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
                contentGO.transform.SetParent(vpGO.transform, false);
            }
            var ctRT = contentGO.GetComponent<RectTransform>();
            ctRT.anchorMin = new Vector2(0f, 1f);
            ctRT.anchorMax = new Vector2(1f, 1f);
            ctRT.pivot = new Vector2(0.5f, 1f);
            ctRT.anchoredPosition = Vector2.zero;
            ctRT.sizeDelta = new Vector2(0f, 300f);

            var vlg = contentGO.GetComponent<VerticalLayoutGroup>() ?? contentGO.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.padding = new RectOffset(4, 4, 8, 8);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = contentGO.GetComponent<ContentSizeFitter>() ?? contentGO.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scrollRect.content = ctRT;

            // Wire into ShopUI via SerializedObject
            var shopUI = shopGO.GetComponent<ShopUI>() ?? shopGO.AddComponent<ShopUI>();
            var so = new SerializedObject(shopUI);
            so.FindProperty("modalRoot").objectReferenceValue = shopGO;
            so.FindProperty("canvasGroup").objectReferenceValue = cg;
            so.FindProperty("backdropButton").objectReferenceValue = bBtn;
            so.FindProperty("playerMoneyLabel").objectReferenceValue = moneyTMP;
            so.FindProperty("closeButton").objectReferenceValue = cBtn;
            so.FindProperty("tabAllButton").objectReferenceValue = tabAll.GetComponent<Button>();
            so.FindProperty("tabConvenienceButton").objectReferenceValue = tabConvenience.GetComponent<Button>();
            so.FindProperty("tabTechButton").objectReferenceValue = tabTech.GetComponent<Button>();
            so.FindProperty("tabCafeButton").objectReferenceValue = tabCafe.GetComponent<Button>();
            so.FindProperty("itemContainer").objectReferenceValue = ctRT;
            so.FindProperty("fontAsset").objectReferenceValue = font;
            so.FindProperty("boldFontAsset").objectReferenceValue = boldFont;
            so.ApplyModifiedProperties();

            Debug.Log("<color=#4ECCA3><b>[Outing Setup]</b></color> ✔️ ShopUI & ShopContainer successfully configured!");
            return shopGO;
        }

        private static GameObject SetupTabButton(Transform parent, string name, string label, Sprite capsuleSprite, TMP_FontAsset font)
        {
            var tr = parent.Find(name);
            var go = tr != null ? tr.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(140f, 36f);

            var img = go.GetComponent<Image>() ?? go.AddComponent<Image>();
            if (capsuleSprite != null)
            {
                img.sprite = capsuleSprite;
                img.type = Image.Type.Sliced;
            }
            img.color = new Color(0.14f, 0.16f, 0.22f, 0.70f);
            img.raycastTarget = true;

            var btn = go.GetComponent<Button>() ?? go.AddComponent<Button>();
            btn.targetGraphic = img;

            for (int i = go.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(go.transform.GetChild(i).gameObject);
            }

            var txt = CreateTMPLabel(go.transform, "Label", label, font, 13f, Vector2.zero, Vector2.zero);
            txt.alignment = TextAlignmentOptions.Center;
            txt.color = Color.white;
            txt.raycastTarget = false;

            return go;
        }
    }
}
