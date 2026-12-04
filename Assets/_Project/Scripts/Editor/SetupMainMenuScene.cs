using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using CC.UI;

namespace CC.Editor
{
    public static class SetupMainMenuScene
    {
        private const string SCENE_PATH = "Assets/_Project/Scenes/MainMenu.unity";
        private const string GAMEPLAY_SCENE_PATH = "Assets/_Project/Scenes/Gameplay.unity";

        private const string FONT_PROMPT_BOLD = "Assets/_Project/Art/Fonts/Prompt-Bold SDF.asset";
        private const string FONT_PROMPT_MED = "Assets/_Project/Art/Fonts/Prompt-Medium SDF.asset";
        private const string FONT_CHAKRA_BOLD = "Assets/_Project/Art/Fonts/ChakraPetch-Bold SDF.asset";

        private const string SPRITE_BG = "Assets/_Project/Art/Environment/Condo/Condo_MainInterior_F3_Evening.png";

        private const string SPRITE_WINDOW_FRAME = "Assets/_Project/Art/UI/CreatorOS/creator_os_window_frame.png";
        private const string SPRITE_CARD_BUTTON = "Assets/_Project/Art/UI/CreatorOS/creator_card_button.png";
        private const string SPRITE_CARD_BUTTON_SOLID = "Assets/_Project/Art/UI/CreatorOS/mainmenu_card_button_solid.png";
        private const string SPRITE_CAPSULE_PILL = "Assets/_Project/Art/UI/CreatorOS/creator_capsule_pill.png";
        private const string SPRITE_CANDY_DOTS = "Assets/_Project/Art/UI/CreatorOS/creator_candy_dots.png";

        [MenuItem("Tools/C&C/Create & Setup Main Menu Scene", priority = 1)]
        public static void CreateAndSetupScene()
        {
            // Ensure folder exists
            string dir = Path.GetDirectoryName(SCENE_PATH);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            // 1. Create fresh new scene
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 2. Setup Camera
            var camGO = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            var cam = camGO.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.08f, 0.12f, 1f);
            cam.orthographic = true;
            cam.orthographicSize = 5f;

            // 3. Setup EventSystem with InputSystemUIInputModule
            var esGO = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            // 4. Load Assets
            var promptBoldFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_PROMPT_BOLD);
            var promptMedFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_PROMPT_MED);
            var chakraBoldFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_CHAKRA_BOLD);

            var bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_BG);

            var windowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_WINDOW_FRAME);
            var cardSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_CARD_BUTTON);
            var solidCardSprite = EnsureSolidMenuButtonSprite();
            var capsuleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_CAPSULE_PILL);
            var dotsSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_CANDY_DOTS);

            // 5. Setup Canvas
            var canvasGO = new GameObject("MainMenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(MainMenuController));
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var menuController = canvasGO.GetComponent<MainMenuController>();

            // 6. Background Artwork
            var bgGO = new GameObject("BackgroundArtwork", typeof(RectTransform), typeof(Image));
            bgGO.transform.SetParent(canvasGO.transform, false);
            var bgRT = bgGO.GetComponent<RectTransform>();
            bgRT.anchorMin = Vector2.zero;
            bgRT.anchorMax = Vector2.one;
            bgRT.offsetMin = Vector2.zero;
            bgRT.offsetMax = Vector2.zero;
            var bgImg = bgGO.GetComponent<Image>();
            bgImg.sprite = bgSprite;
            bgImg.color = new Color(0.82f, 0.85f, 0.94f, 1f);
            bgImg.raycastTarget = false;

            // 7. Dark Gradient Vignette Overlay (Left side contrast for menu text)
            var gradGO = new GameObject("LeftVignetteOverlay", typeof(RectTransform), typeof(Image));
            gradGO.transform.SetParent(canvasGO.transform, false);
            var gradRT = gradGO.GetComponent<RectTransform>();
            gradRT.anchorMin = Vector2.zero;
            gradRT.anchorMax = Vector2.one;
            gradRT.offsetMin = Vector2.zero;
            gradRT.offsetMax = Vector2.zero;
            var gradImg = gradGO.GetComponent<Image>();
            gradImg.color = new Color(0.05f, 0.07f, 0.12f, 0.56f);
            gradImg.raycastTarget = false;

            // 8. (Heroine portrait removed from MainMenu for clean background showcase)

            // 9. Left Menu Panel Container
            var leftPanelGO = new GameObject("LeftMenuContainer", typeof(RectTransform));
            leftPanelGO.transform.SetParent(canvasGO.transform, false);
            var lpRT = leftPanelGO.GetComponent<RectTransform>();
            lpRT.anchorMin = new Vector2(0.06f, 0.5f);
            lpRT.anchorMax = new Vector2(0.06f, 0.5f);
            lpRT.pivot = new Vector2(0f, 0.5f);
            lpRT.anchoredPosition = Vector2.zero;
            lpRT.sizeDelta = new Vector2(580f, 660f);

            // 9.1 Title Box
            var titleBoxGO = new GameObject("TitleBox", typeof(RectTransform));
            titleBoxGO.transform.SetParent(leftPanelGO.transform, false);
            var tbRT = titleBoxGO.GetComponent<RectTransform>();
            tbRT.anchorMin = new Vector2(0f, 1f);
            tbRT.anchorMax = new Vector2(1f, 1f);
            tbRT.pivot = new Vector2(0f, 1f);
            tbRT.anchoredPosition = Vector2.zero;
            tbRT.sizeDelta = new Vector2(580f, 110f);

            // Main Logo Text
            var mainTitleGO = new GameObject("MainTitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
            mainTitleGO.transform.SetParent(titleBoxGO.transform, false);
            var mtRT = mainTitleGO.GetComponent<RectTransform>();
            mtRT.anchorMin = new Vector2(0f, 1f);
            mtRT.anchorMax = new Vector2(1f, 1f);
            mtRT.pivot = new Vector2(0f, 1f);
            mtRT.anchoredPosition = new Vector2(0f, -10f);
            mtRT.sizeDelta = new Vector2(580f, 90f);
            var mtTmp = mainTitleGO.GetComponent<TextMeshProUGUI>();
            mtTmp.font = promptBoldFont;
            mtTmp.fontSize = 52f;
            mtTmp.alignment = TextAlignmentOptions.Left;
            mtTmp.text = "<b><color=#79c0ff>C&C</color> <color=#ffffff>:</color> <color=#ff8da1>Code & Canvas</color></b>";

            // 9.2 Buttons Column Container
            var buttonsColumnGO = new GameObject("ButtonsColumn", typeof(RectTransform), typeof(VerticalLayoutGroup));
            buttonsColumnGO.transform.SetParent(leftPanelGO.transform, false);
            var bcRT = buttonsColumnGO.GetComponent<RectTransform>();
            bcRT.anchorMin = new Vector2(0f, 0f);
            bcRT.anchorMax = new Vector2(1f, 1f);
            bcRT.pivot = new Vector2(0f, 0.5f);
            bcRT.offsetMin = new Vector2(0f, 50f);
            bcRT.offsetMax = new Vector2(0f, -125f);

            var vlg = buttonsColumnGO.GetComponent<VerticalLayoutGroup>();
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 13f;

            // Create Menu Buttons (fully opaque solid buttons)
            var btnNewGame = CreateMenuButton(buttonsColumnGO.transform, "btn_new_game", "เริ่มเกมใหม่ (New Game)", new Color(0.12f, 0.68f, 0.52f, 1f), solidCardSprite, promptBoldFont);
            var btnContinue = CreateMenuButton(buttonsColumnGO.transform, "btn_continue", "เล่นต่อ (Continue)", new Color(0.18f, 0.50f, 0.88f, 1f), solidCardSprite, promptBoldFont);
            var btnLoad = CreateMenuButton(buttonsColumnGO.transform, "btn_load", "โหลดเกม (Load Game)", new Color(0.52f, 0.34f, 0.86f, 1f), solidCardSprite, promptBoldFont);
            var btnSettings = CreateMenuButton(buttonsColumnGO.transform, "btn_settings", "ตั้งค่าระบบ (Settings)", new Color(0.24f, 0.52f, 0.74f, 1f), solidCardSprite, promptBoldFont);
            var btnTestMassage = CreateMenuButton(buttonsColumnGO.transform, "btn_test_massage", "ทดสอบมินิเกมนวด (Test Massage)", new Color(0.90f, 0.45f, 0.65f, 1f), solidCardSprite, promptBoldFont);
            var btnExit = CreateMenuButton(buttonsColumnGO.transform, "btn_exit", "ออกจากเกม (Exit Game)", new Color(0.80f, 0.26f, 0.36f, 1f), solidCardSprite, promptBoldFont);

            // 9.3 Footer Version Label
            var footerGO = new GameObject("FooterVersion", typeof(RectTransform), typeof(TextMeshProUGUI));
            footerGO.transform.SetParent(leftPanelGO.transform, false);
            var fRT = footerGO.GetComponent<RectTransform>();
            fRT.anchorMin = new Vector2(0f, 0f);
            fRT.anchorMax = new Vector2(1f, 0f);
            fRT.pivot = new Vector2(0f, 0f);
            fRT.anchoredPosition = new Vector2(4f, 8f);
            fRT.sizeDelta = new Vector2(580f, 30f);
            var fTmp = footerGO.GetComponent<TextMeshProUGUI>();
            fTmp.font = promptMedFont;
            fTmp.fontSize = 12.5f;
            fTmp.color = new Color(0.55f, 0.60f, 0.72f, 0.85f);
            fTmp.text = "C&C : Code & Canvas  |  v0.2.0-alpha";

            // 10. Modals Setup
            var (charModalGO, nameInput, studioInput, maleBtn, femaleBtn, maleHL, femaleHL, confirmCharBtn, closeCharBtn) =
                CreateCharacterCreationModal(canvasGO.transform, windowSprite, cardSprite, dotsSprite, capsuleSprite, promptBoldFont, promptMedFont);
            var (loadModalGO, closeLoadBtn, slotBtns, slotLabels) = CreateLoadGameModal(canvasGO.transform, windowSprite, cardSprite, dotsSprite, promptBoldFont, promptMedFont);
            var (settingsModalGO, closeSettingsBtn, volSlider, fsToggle) = CreateSettingsModal(canvasGO.transform, windowSprite, cardSprite, dotsSprite, promptBoldFont, promptMedFont);

            // 11. Fullscreen Fade Curtain
            var curtainGO = new GameObject("CurtainOverlay", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            curtainGO.transform.SetParent(canvasGO.transform, false);
            var cRT = curtainGO.GetComponent<RectTransform>();
            cRT.anchorMin = Vector2.zero;
            cRT.anchorMax = Vector2.one;
            cRT.offsetMin = Vector2.zero;
            cRT.offsetMax = Vector2.zero;
            var cImg = curtainGO.GetComponent<Image>();
            cImg.color = Color.black;
            cImg.raycastTarget = false;
            var cCG = curtainGO.GetComponent<CanvasGroup>();
            cCG.alpha = 1f;

            // 12. Wire MainMenuController Serialized Properties
            var so = new SerializedObject(menuController);
            so.FindProperty("newGameButton").objectReferenceValue = btnNewGame.GetComponent<Button>();
            so.FindProperty("continueButton").objectReferenceValue = btnContinue.GetComponent<Button>();
            so.FindProperty("continueButtonText").objectReferenceValue = btnContinue.GetComponentInChildren<TextMeshProUGUI>();
            so.FindProperty("loadGameButton").objectReferenceValue = btnLoad.GetComponent<Button>();
            so.FindProperty("settingsButton").objectReferenceValue = btnSettings.GetComponent<Button>();
            so.FindProperty("testMassageButton").objectReferenceValue = btnTestMassage.GetComponent<Button>();
            so.FindProperty("exitButton").objectReferenceValue = btnExit.GetComponent<Button>();

            // Character Creation Modal
            so.FindProperty("characterCreationModal").objectReferenceValue = charModalGO;
            so.FindProperty("playerNameInput").objectReferenceValue = nameInput;
            so.FindProperty("studioNameInput").objectReferenceValue = studioInput;
            so.FindProperty("maleGenderButton").objectReferenceValue = maleBtn;
            so.FindProperty("femaleGenderButton").objectReferenceValue = femaleBtn;
            so.FindProperty("maleCardHighlight").objectReferenceValue = maleHL;
            so.FindProperty("femaleCardHighlight").objectReferenceValue = femaleHL;
            so.FindProperty("confirmCharacterButton").objectReferenceValue = confirmCharBtn;
            so.FindProperty("closeCharacterModalButton").objectReferenceValue = closeCharBtn;

            so.FindProperty("loadGameModal").objectReferenceValue = loadModalGO;
            so.FindProperty("closeLoadModalButton").objectReferenceValue = closeLoadBtn;

            var slotBtnsProp = so.FindProperty("slotButtons");
            slotBtnsProp.arraySize = slotBtns.Length;
            for (int i = 0; i < slotBtns.Length; i++)
            {
                slotBtnsProp.GetArrayElementAtIndex(i).objectReferenceValue = slotBtns[i];
            }

            var slotLabelsProp = so.FindProperty("slotInfoLabels");
            slotLabelsProp.arraySize = slotLabels.Length;
            for (int i = 0; i < slotLabels.Length; i++)
            {
                slotLabelsProp.GetArrayElementAtIndex(i).objectReferenceValue = slotLabels[i];
            }

            so.FindProperty("settingsModal").objectReferenceValue = settingsModalGO;
            so.FindProperty("closeSettingsButton").objectReferenceValue = closeSettingsBtn;
            so.FindProperty("masterVolumeSlider").objectReferenceValue = volSlider;
            so.FindProperty("fullscreenToggle").objectReferenceValue = fsToggle;

            so.FindProperty("curtainCanvasGroup").objectReferenceValue = cCG;
            so.FindProperty("curtainOverlay").objectReferenceValue = cImg;
            so.FindProperty("heroineVisualRoot").objectReferenceValue = null;

            so.ApplyModifiedProperties();

            // 13. Save Scene
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, SCENE_PATH);

            // 14. Register in EditorBuildSettings: MainMenu (Index 0), Prologue (Index 1), Gameplay (Index 2)
            const string PROLOGUE_SCENE_PATH = "Assets/_Project/Scenes/Prologue.unity";
            var buildScenes = new System.Collections.Generic.List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(SCENE_PATH, true)
            };
            if (System.IO.File.Exists(PROLOGUE_SCENE_PATH))
            {
                buildScenes.Add(new EditorBuildSettingsScene(PROLOGUE_SCENE_PATH, true));
            }
            buildScenes.Add(new EditorBuildSettingsScene(GAMEPLAY_SCENE_PATH, true));
            EditorBuildSettings.scenes = buildScenes.ToArray();

            Debug.Log($"<color=#4ECCA3><b>[Main Menu Setup]</b></color> 🎉 Created {SCENE_PATH} and updated EditorBuildSettings (Scene 0: MainMenu, Scene 1: Gameplay) successfully!");
        }

        private static GameObject CreateMenuButton(Transform parent, string name, string labelText, Color accentColor, Sprite cardSprite, TMP_FontAsset font)
        {
            var btnGO = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            btnGO.transform.SetParent(parent, false);
            var rt = btnGO.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(460f, 54f);

            var img = btnGO.GetComponent<Image>();
            img.sprite = cardSprite;
            img.type = Image.Type.Sliced;
            img.color = new Color(accentColor.r, accentColor.g, accentColor.b, 1f);

            var btn = btnGO.GetComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.disabledColor = new Color(0.45f, 0.48f, 0.54f, 1f);
            btn.colors = colors;

            var textGO = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGO.transform.SetParent(btnGO.transform, false);
            var tRT = textGO.GetComponent<RectTransform>();
            tRT.anchorMin = Vector2.zero;
            tRT.anchorMax = Vector2.one;
            tRT.offsetMin = new Vector2(24f, 0f);
            tRT.offsetMax = new Vector2(-24f, 0f);

            var tmp = textGO.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSize = 17f;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.color = Color.white;
            tmp.text = $"<b>{labelText}</b>";

            return btnGO;
        }

        private static (GameObject modalGO, Button closeBtn, Button[] slotBtns, TextMeshProUGUI[] slotLabels) CreateLoadGameModal(
            Transform parent, Sprite windowSprite, Sprite cardSprite, Sprite dotsSprite, TMP_FontAsset boldFont, TMP_FontAsset medFont)
        {
            var modalGO = new GameObject("LoadGameModal", typeof(RectTransform), typeof(Image));
            modalGO.transform.SetParent(parent, false);
            var mRT = modalGO.GetComponent<RectTransform>();
            mRT.anchorMin = Vector2.zero;
            mRT.anchorMax = Vector2.one;
            mRT.offsetMin = Vector2.zero;
            mRT.offsetMax = Vector2.zero;
            var mImg = modalGO.GetComponent<Image>();
            mImg.color = new Color(0f, 0f, 0f, 0.65f); // Backdrop dimmer

            // Window Frame
            var winGO = new GameObject("WindowFrame", typeof(RectTransform), typeof(Image));
            winGO.transform.SetParent(modalGO.transform, false);
            var wRT = winGO.GetComponent<RectTransform>();
            wRT.anchorMin = new Vector2(0.5f, 0.5f);
            wRT.anchorMax = new Vector2(0.5f, 0.5f);
            wRT.pivot = new Vector2(0.5f, 0.5f);
            wRT.sizeDelta = new Vector2(740f, 620f);
            var wImg = winGO.GetComponent<Image>();
            wImg.sprite = windowSprite;
            wImg.type = Image.Type.Sliced;
            wImg.color = Color.white;

            // Window Title
            var titleGO = new GameObject("WindowTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGO.transform.SetParent(winGO.transform, false);
            var tRT = titleGO.GetComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0f, 1f);
            tRT.anchorMax = new Vector2(1f, 1f);
            tRT.pivot = new Vector2(0f, 1f);
            tRT.anchoredPosition = new Vector2(30f, -16f);
            tRT.sizeDelta = new Vector2(500f, 40f);
            var tTmp = titleGO.GetComponent<TextMeshProUGUI>();
            tTmp.font = boldFont;
            tTmp.fontSize = 18f;
            tTmp.color = Color.white;
            tTmp.text = "<b>เลือกช่องเซฟที่ต้องการโหลด (Select Save Slot)</b>";

            // Close Button
            var closeBtnGO = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
            closeBtnGO.transform.SetParent(winGO.transform, false);
            var cRT = closeBtnGO.GetComponent<RectTransform>();
            cRT.anchorMin = new Vector2(1f, 1f);
            cRT.anchorMax = new Vector2(1f, 1f);
            cRT.pivot = new Vector2(1f, 1f);
            cRT.anchoredPosition = new Vector2(-20f, -14f);
            cRT.sizeDelta = new Vector2(38f, 38f);
            var cImg = closeBtnGO.GetComponent<Image>();
            cImg.color = new Color(0.85f, 0.25f, 0.35f, 0.9f);
            var cBtn = closeBtnGO.GetComponent<Button>();

            var cTxtGO = new GameObject("X", typeof(RectTransform), typeof(TextMeshProUGUI));
            cTxtGO.transform.SetParent(closeBtnGO.transform, false);
            var cxRT = cTxtGO.GetComponent<RectTransform>();
            cxRT.anchorMin = Vector2.zero;
            cxRT.anchorMax = Vector2.one;
            cxRT.offsetMin = Vector2.zero;
            cxRT.offsetMax = Vector2.zero;
            var cxTmp = cTxtGO.GetComponent<TextMeshProUGUI>();
            cxTmp.font = boldFont;
            cxTmp.fontSize = 18f;
            cxTmp.alignment = TextAlignmentOptions.Center;
            cxTmp.color = Color.white;
            cxTmp.text = "✕";

            // Slots Container
            var slotsContainerGO = new GameObject("SlotsContainer", typeof(RectTransform), typeof(VerticalLayoutGroup));
            slotsContainerGO.transform.SetParent(winGO.transform, false);
            var scRT = slotsContainerGO.GetComponent<RectTransform>();
            scRT.anchorMin = new Vector2(0f, 0f);
            scRT.anchorMax = new Vector2(1f, 1f);
            scRT.offsetMin = new Vector2(30f, 30f);
            scRT.offsetMax = new Vector2(-30f, -70f);

            var vlg = slotsContainerGO.GetComponent<VerticalLayoutGroup>();
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 14f;

            Button[] slotBtns = new Button[4];
            TextMeshProUGUI[] slotLabels = new TextMeshProUGUI[4];

            string[] defaultTitles = { "[Auto-Save อัตโนมัติ]", "[ช่องเซฟ 1]", "[ช่องเซฟ 2]", "[ช่องเซฟ 3]" };
            Color[] slotColors = {
                new Color(0.15f, 0.35f, 0.55f, 0.95f),
                new Color(0.18f, 0.22f, 0.32f, 0.95f),
                new Color(0.18f, 0.22f, 0.32f, 0.95f),
                new Color(0.18f, 0.22f, 0.32f, 0.95f)
            };

            for (int i = 0; i < 4; i++)
            {
                var sGO = new GameObject($"SlotCard_{i}", typeof(RectTransform), typeof(Image), typeof(Button));
                sGO.transform.SetParent(slotsContainerGO.transform, false);
                var sRT = sGO.GetComponent<RectTransform>();
                sRT.sizeDelta = new Vector2(680f, 105f);

                var sImg = sGO.GetComponent<Image>();
                sImg.sprite = cardSprite;
                sImg.type = Image.Type.Sliced;
                sImg.color = slotColors[i];

                var btn = sGO.GetComponent<Button>();
                var colors = btn.colors;
                colors.highlightedColor = new Color(1.2f, 1.2f, 1.2f, 1f);
                colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
                btn.colors = colors;

                var textGO = new GameObject("SlotText", typeof(RectTransform), typeof(TextMeshProUGUI));
                textGO.transform.SetParent(sGO.transform, false);
                var tTextRT = textGO.GetComponent<RectTransform>();
                tTextRT.anchorMin = Vector2.zero;
                tTextRT.anchorMax = Vector2.one;
                tTextRT.offsetMin = new Vector2(24f, 10f);
                tTextRT.offsetMax = new Vector2(-24f, -10f);

                var tmp = textGO.GetComponent<TextMeshProUGUI>();
                tmp.font = medFont;
                tmp.fontSize = 15f;
                tmp.color = Color.white;
                tmp.text = $"<b>{defaultTitles[i]}</b>\n<color=#6c757d>-- ว่างเปล่า --</color>";

                slotBtns[i] = btn;
                slotLabels[i] = tmp;
            }

            modalGO.SetActive(false);
            return (modalGO, cBtn, slotBtns, slotLabels);
        }

        private static (GameObject modalGO, Button closeBtn, Slider volSlider, Toggle fsToggle) CreateSettingsModal(
            Transform parent, Sprite windowSprite, Sprite cardSprite, Sprite dotsSprite, TMP_FontAsset boldFont, TMP_FontAsset medFont)
        {
            var modalGO = new GameObject("SettingsModal", typeof(RectTransform), typeof(Image));
            modalGO.transform.SetParent(parent, false);
            var mRT = modalGO.GetComponent<RectTransform>();
            mRT.anchorMin = Vector2.zero;
            mRT.anchorMax = Vector2.one;
            mRT.offsetMin = Vector2.zero;
            mRT.offsetMax = Vector2.zero;
            var mImg = modalGO.GetComponent<Image>();
            mImg.color = new Color(0f, 0f, 0f, 0.65f);

            // Window Frame
            var winGO = new GameObject("WindowFrame", typeof(RectTransform), typeof(Image));
            winGO.transform.SetParent(modalGO.transform, false);
            var wRT = winGO.GetComponent<RectTransform>();
            wRT.anchorMin = new Vector2(0.5f, 0.5f);
            wRT.anchorMax = new Vector2(0.5f, 0.5f);
            wRT.pivot = new Vector2(0.5f, 0.5f);
            wRT.sizeDelta = new Vector2(600f, 440f);
            var wImg = winGO.GetComponent<Image>();
            wImg.sprite = windowSprite;
            wImg.type = Image.Type.Sliced;
            wImg.color = Color.white;

            // Title
            var titleGO = new GameObject("WindowTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGO.transform.SetParent(winGO.transform, false);
            var tRT = titleGO.GetComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0f, 1f);
            tRT.anchorMax = new Vector2(1f, 1f);
            tRT.pivot = new Vector2(0f, 1f);
            tRT.anchoredPosition = new Vector2(30f, -16f);
            tRT.sizeDelta = new Vector2(500f, 40f);
            var tTmp = titleGO.GetComponent<TextMeshProUGUI>();
            tTmp.font = boldFont;
            tTmp.fontSize = 18f;
            tTmp.color = Color.white;
            tTmp.text = "<b>ตั้งค่าระบบ (Game Settings)</b>";

            // Close Button
            var closeBtnGO = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
            closeBtnGO.transform.SetParent(winGO.transform, false);
            var cRT = closeBtnGO.GetComponent<RectTransform>();
            cRT.anchorMin = new Vector2(1f, 1f);
            cRT.anchorMax = new Vector2(1f, 1f);
            cRT.pivot = new Vector2(1f, 1f);
            cRT.anchoredPosition = new Vector2(-20f, -14f);
            cRT.sizeDelta = new Vector2(38f, 38f);
            var cImg = closeBtnGO.GetComponent<Image>();
            cImg.color = new Color(0.85f, 0.25f, 0.35f, 0.9f);
            var cBtn = closeBtnGO.GetComponent<Button>();

            var cTxtGO = new GameObject("X", typeof(RectTransform), typeof(TextMeshProUGUI));
            cTxtGO.transform.SetParent(closeBtnGO.transform, false);
            var cxRT = cTxtGO.GetComponent<RectTransform>();
            cxRT.anchorMin = Vector2.zero;
            cxRT.anchorMax = Vector2.one;
            cxRT.offsetMin = Vector2.zero;
            cxRT.offsetMax = Vector2.zero;
            var cxTmp = cTxtGO.GetComponent<TextMeshProUGUI>();
            cxTmp.font = boldFont;
            cxTmp.fontSize = 18f;
            cxTmp.alignment = TextAlignmentOptions.Center;
            cxTmp.color = Color.white;
            cxTmp.text = "✕";

            // Volume Section
            var volLabelGO = new GameObject("VolumeLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            volLabelGO.transform.SetParent(winGO.transform, false);
            var vlRT = volLabelGO.GetComponent<RectTransform>();
            vlRT.anchoredPosition = new Vector2(-120f, 60f);
            vlRT.sizeDelta = new Vector2(260f, 34f);
            var vlTmp = volLabelGO.GetComponent<TextMeshProUGUI>();
            vlTmp.font = medFont;
            vlTmp.fontSize = 16f;
            vlTmp.color = Color.white;
            vlTmp.text = "ระดับเสียงหลัก (Master Volume)";

            var sliderGO = new GameObject("VolumeSlider", typeof(RectTransform), typeof(Slider));
            sliderGO.transform.SetParent(winGO.transform, false);
            var sRT = sliderGO.GetComponent<RectTransform>();
            sRT.anchoredPosition = new Vector2(0f, 15f);
            sRT.sizeDelta = new Vector2(500f, 26f);
            var slider = sliderGO.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;

            var bgSliderGO = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgSliderGO.transform.SetParent(sliderGO.transform, false);
            var bsRT = bgSliderGO.GetComponent<RectTransform>();
            bsRT.anchorMin = Vector2.zero;
            bsRT.anchorMax = Vector2.one;
            bsRT.offsetMin = Vector2.zero;
            bsRT.offsetMax = Vector2.zero;
            var bsImg = bgSliderGO.GetComponent<Image>();
            bsImg.color = new Color(0.18f, 0.22f, 0.32f, 0.9f);

            var fillAreaGO = new GameObject("Fill Area", typeof(RectTransform));
            fillAreaGO.transform.SetParent(sliderGO.transform, false);
            var faRT = fillAreaGO.GetComponent<RectTransform>();
            faRT.anchorMin = Vector2.zero;
            faRT.anchorMax = Vector2.one;
            faRT.offsetMin = new Vector2(4f, 4f);
            faRT.offsetMax = new Vector2(-4f, -4f);

            var fillGO = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGO.transform.SetParent(fillAreaGO.transform, false);
            var fRT = fillGO.GetComponent<RectTransform>();
            fRT.anchorMin = Vector2.zero;
            fRT.anchorMax = Vector2.one;
            fRT.offsetMin = Vector2.zero;
            fRT.offsetMax = Vector2.zero;
            var fImg = fillGO.GetComponent<Image>();
            fImg.color = new Color(0.2f, 0.7f, 1f, 1f);
            slider.fillRect = fRT;

            // Fullscreen Section
            var fsGO = new GameObject("FullscreenToggle", typeof(RectTransform), typeof(Toggle));
            fsGO.transform.SetParent(winGO.transform, false);
            var fsRT = fsGO.GetComponent<RectTransform>();
            fsRT.anchoredPosition = new Vector2(-100f, -70f);
            fsRT.sizeDelta = new Vector2(300f, 38f);
            var toggle = fsGO.GetComponent<Toggle>();

            var boxGO = new GameObject("Background", typeof(RectTransform), typeof(Image));
            boxGO.transform.SetParent(fsGO.transform, false);
            var bRT = boxGO.GetComponent<RectTransform>();
            bRT.anchorMin = new Vector2(0f, 0.5f);
            bRT.anchorMax = new Vector2(0f, 0.5f);
            bRT.pivot = new Vector2(0f, 0.5f);
            bRT.sizeDelta = new Vector2(28f, 28f);
            var bImg = boxGO.GetComponent<Image>();
            bImg.color = new Color(0.18f, 0.22f, 0.32f, 0.9f);

            var checkGO = new GameObject("Checkmark", typeof(RectTransform), typeof(Image));
            checkGO.transform.SetParent(boxGO.transform, false);
            var chRT = checkGO.GetComponent<RectTransform>();
            chRT.anchorMin = Vector2.zero;
            chRT.anchorMax = Vector2.one;
            chRT.offsetMin = new Vector2(4f, 4f);
            chRT.offsetMax = new Vector2(-4f, -4f);
            var chImg = checkGO.GetComponent<Image>();
            chImg.color = new Color(0.2f, 0.8f, 0.5f, 1f);
            toggle.graphic = chImg;

            var fsLabelGO = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            fsLabelGO.transform.SetParent(fsGO.transform, false);
            var fslRT = fsLabelGO.GetComponent<RectTransform>();
            fslRT.anchorMin = new Vector2(0f, 0f);
            fslRT.anchorMax = new Vector2(1f, 1f);
            fslRT.offsetMin = new Vector2(40f, 0f);
            fslRT.offsetMax = Vector2.zero;
            var fslTmp = fsLabelGO.GetComponent<TextMeshProUGUI>();
            fslTmp.font = medFont;
            fslTmp.fontSize = 16f;
            fslTmp.alignment = TextAlignmentOptions.MidlineLeft;
            fslTmp.color = Color.white;
            fslTmp.text = "โหมดเต็มจอ (Fullscreen)";

            modalGO.SetActive(false);
            return (modalGO, cBtn, slider, toggle);
        }

        private static (GameObject modalGO, TMP_InputField nameInput, TMP_InputField studioInput, Button maleBtn, Button femaleBtn, Image maleHL, Image femaleHL, Button confirmBtn, Button closeBtn)
            CreateCharacterCreationModal(Transform parent, Sprite winSprite, Sprite cardSprite, Sprite dotsSprite, Sprite capsuleSprite, TMP_FontAsset boldFont, TMP_FontAsset medFont)
        {
            var modalGO = new GameObject("CharacterCreationModal", typeof(RectTransform), typeof(Image));
            modalGO.transform.SetParent(parent, false);
            var mRT = modalGO.GetComponent<RectTransform>();
            mRT.anchorMin = Vector2.zero;
            mRT.anchorMax = Vector2.one;
            mRT.offsetMin = Vector2.zero;
            mRT.offsetMax = Vector2.zero;
            var mImg = modalGO.GetComponent<Image>();
            mImg.color = new Color(0.04f, 0.05f, 0.08f, 0.82f);

            // Modal Window Frame
            var winGO = new GameObject("Window", typeof(RectTransform), typeof(Image));
            winGO.transform.SetParent(modalGO.transform, false);
            var wRT = winGO.GetComponent<RectTransform>();
            wRT.anchorMin = new Vector2(0.5f, 0.5f);
            wRT.anchorMax = new Vector2(0.5f, 0.5f);
            wRT.pivot = new Vector2(0.5f, 0.5f);
            wRT.sizeDelta = new Vector2(680f, 620f);
            var wImg = winGO.GetComponent<Image>();
            wImg.sprite = winSprite;
            wImg.type = Image.Type.Sliced;
            wImg.color = new Color(0.12f, 0.15f, 0.22f, 0.98f);

            // Header Title
            var titleGO = new GameObject("HeaderTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGO.transform.SetParent(winGO.transform, false);
            var tRT = titleGO.GetComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0f, 1f);
            tRT.anchorMax = new Vector2(1f, 1f);
            tRT.pivot = new Vector2(0f, 1f);
            tRT.anchoredPosition = new Vector2(28f, -20f);
            tRT.sizeDelta = new Vector2(500f, 36f);
            var tTmp = titleGO.GetComponent<TextMeshProUGUI>();
            tTmp.font = boldFont;
            tTmp.fontSize = 20f;
            tTmp.color = Color.white;
            tTmp.text = "สร้างโปรไฟล์นักพัฒนา (New Game Profile)";

            // Close [X] Button
            var closeBtnGO = new GameObject("BtnClose", typeof(RectTransform), typeof(Image), typeof(Button));
            closeBtnGO.transform.SetParent(winGO.transform, false);
            var cbRT = closeBtnGO.GetComponent<RectTransform>();
            cbRT.anchorMin = new Vector2(1f, 1f);
            cbRT.anchorMax = new Vector2(1f, 1f);
            cbRT.pivot = new Vector2(1f, 1f);
            cbRT.anchoredPosition = new Vector2(-20f, -20f);
            cbRT.sizeDelta = new Vector2(34f, 34f);
            var cbImg = closeBtnGO.GetComponent<Image>();
            cbImg.sprite = cardSprite;
            cbImg.type = Image.Type.Sliced;
            cbImg.color = new Color(0.9f, 0.25f, 0.35f, 0.9f);
            var cBtn = closeBtnGO.GetComponent<Button>();

            var cxGO = new GameObject("X", typeof(RectTransform), typeof(TextMeshProUGUI));
            cxGO.transform.SetParent(closeBtnGO.transform, false);
            var cxTmp = cxGO.GetComponent<TextMeshProUGUI>();
            cxTmp.font = boldFont;
            cxTmp.fontSize = 18f;
            cxTmp.alignment = TextAlignmentOptions.Center;
            cxTmp.color = Color.white;
            cxTmp.text = "✕";

            // Subtitle Description
            var subGO = new GameObject("Subtitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            subGO.transform.SetParent(winGO.transform, false);
            var sRT = subGO.GetComponent<RectTransform>();
            sRT.anchorMin = new Vector2(0f, 1f);
            sRT.anchorMax = new Vector2(1f, 1f);
            sRT.pivot = new Vector2(0f, 1f);
            sRT.anchoredPosition = new Vector2(28f, -56f);
            sRT.sizeDelta = new Vector2(620f, 24f);
            var sTmp = subGO.GetComponent<TextMeshProUGUI>();
            sTmp.font = medFont;
            sTmp.fontSize = 13.5f;
            sTmp.color = new Color(0.65f, 0.72f, 0.85f, 0.9f);
            sTmp.text = "กำหนดชื่อและเพศของคุณเพื่อเริ่มต้นการเดินทางในโลกของ Code & Canvas";

            // 1. Developer Name Section
            var nameLabelGO = new GameObject("NameLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            nameLabelGO.transform.SetParent(winGO.transform, false);
            var nlRT = nameLabelGO.GetComponent<RectTransform>();
            nlRT.anchorMin = new Vector2(0f, 1f);
            nlRT.anchorMax = new Vector2(1f, 1f);
            nlRT.pivot = new Vector2(0f, 1f);
            nlRT.anchoredPosition = new Vector2(30f, -86f);
            nlRT.sizeDelta = new Vector2(620f, 22f);
            var nlTmp = nameLabelGO.GetComponent<TextMeshProUGUI>();
            nlTmp.font = boldFont;
            nlTmp.fontSize = 14f;
            nlTmp.color = new Color(0.55f, 0.85f, 1f, 1f);
            nlTmp.text = "ชื่อนักพัฒนา (Developer Name):";

            var nameInputGO = CreateInputField(winGO.transform, "NameInputField", new Vector2(30f, -112f), new Vector2(620f, 42f), "พิมพ์ชื่อตัวเอก... (เช่น เร็น, อลัน, ริน)", cardSprite, medFont);
            var nameInput = nameInputGO.GetComponent<TMP_InputField>();

            // 2. Studio Name Section
            var studioLabelGO = new GameObject("StudioLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            studioLabelGO.transform.SetParent(winGO.transform, false);
            var slRT = studioLabelGO.GetComponent<RectTransform>();
            slRT.anchorMin = new Vector2(0f, 1f);
            slRT.anchorMax = new Vector2(1f, 1f);
            slRT.pivot = new Vector2(0f, 1f);
            slRT.anchoredPosition = new Vector2(30f, -164f);
            slRT.sizeDelta = new Vector2(620f, 22f);
            var slTmp = studioLabelGO.GetComponent<TextMeshProUGUI>();
            slTmp.font = boldFont;
            slTmp.fontSize = 14f;
            slTmp.color = new Color(0.55f, 0.85f, 1f, 1f);
            slTmp.text = "ชื่อสตูดิโอสร้างเกม (Studio Name):";

            var studioInputGO = CreateInputField(winGO.transform, "StudioInputField", new Vector2(30f, -190f), new Vector2(620f, 42f), "C&C Studio", cardSprite, medFont);
            var studioInput = studioInputGO.GetComponent<TMP_InputField>();

            // 3. Gender Selection Section
            var genderLabelGO = new GameObject("GenderLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            genderLabelGO.transform.SetParent(winGO.transform, false);
            var glRT = genderLabelGO.GetComponent<RectTransform>();
            glRT.anchorMin = new Vector2(0f, 1f);
            glRT.anchorMax = new Vector2(1f, 1f);
            glRT.pivot = new Vector2(0f, 1f);
            glRT.anchoredPosition = new Vector2(30f, -244f);
            glRT.sizeDelta = new Vector2(620f, 22f);
            var glTmp = genderLabelGO.GetComponent<TextMeshProUGUI>();
            glTmp.font = boldFont;
            glTmp.fontSize = 14f;
            glTmp.color = new Color(0.55f, 0.85f, 1f, 1f);
            glTmp.text = "เลือกเพศตัวเอก (Protagonist Gender):";

            // Male Card
            var (maleCardGO, maleBtn, maleHL) = CreateGenderCard(
                winGO.transform, "MaleGenderCard",
                new Vector2(30f, -272f), new Vector2(300f, 130f),
                "นักพัฒนาหนุ่ม (Male)",
                "โปรแกรมเมอร์หนุ่มสายลุย",
                new Color(0.18f, 0.72f, 1f, 1f),
                cardSprite, boldFont, medFont
            );

            // Female Card
            var (femaleCardGO, femaleBtn, femaleHL) = CreateGenderCard(
                winGO.transform, "FemaleGenderCard",
                new Vector2(350f, -272f), new Vector2(300f, 130f),
                "นักพัฒนาสาว (Female)",
                "โปรแกรมเมอร์สาวสายลุย",
                new Color(0.98f, 0.45f, 0.82f, 1f),
                cardSprite, boldFont, medFont
            );

            // 4. Confirm & Start Button
            var confirmBtnGO = new GameObject("BtnConfirmStart", typeof(RectTransform), typeof(Image), typeof(Button));
            confirmBtnGO.transform.SetParent(winGO.transform, false);
            var cnfRT = confirmBtnGO.GetComponent<RectTransform>();
            cnfRT.anchorMin = new Vector2(0.5f, 0f);
            cnfRT.anchorMax = new Vector2(0.5f, 0f);
            cnfRT.pivot = new Vector2(0.5f, 0f);
            cnfRT.anchoredPosition = new Vector2(0f, 28f);
            cnfRT.sizeDelta = new Vector2(400f, 50f);
            var cnfImg = confirmBtnGO.GetComponent<Image>();
            cnfImg.sprite = capsuleSprite ?? cardSprite;
            cnfImg.type = Image.Type.Sliced;
            cnfImg.color = new Color(0.15f, 0.72f, 0.55f, 1f);
            var confirmBtn = confirmBtnGO.GetComponent<Button>();

            var cnfTextGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            cnfTextGO.transform.SetParent(confirmBtnGO.transform, false);
            var ctRT = cnfTextGO.GetComponent<RectTransform>();
            ctRT.anchorMin = Vector2.zero;
            ctRT.anchorMax = Vector2.one;
            ctRT.offsetMin = Vector2.zero;
            ctRT.offsetMax = Vector2.zero;
            var ctTmp = cnfTextGO.GetComponent<TextMeshProUGUI>();
            ctTmp.font = boldFont;
            ctTmp.fontSize = 16.5f;
            ctTmp.alignment = TextAlignmentOptions.Center;
            ctTmp.color = Color.white;
            ctTmp.text = "ยืนยันและเริ่มพัฒนาเกม! (Confirm & Start)";

            modalGO.SetActive(false);
            return (modalGO, nameInput, studioInput, maleBtn, femaleBtn, maleHL, femaleHL, confirmBtn, cBtn);
        }

        private static GameObject CreateInputField(Transform parent, string name, Vector2 anchoredPos, Vector2 size, string placeholderText, Sprite bgSprite, TMP_FontAsset font)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var img = go.GetComponent<Image>();
            img.sprite = bgSprite;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.08f, 0.11f, 0.18f, 0.95f);

            var input = go.GetComponent<TMP_InputField>();

            // Text
            var textGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGO.transform.SetParent(go.transform, false);
            var tRT = textGO.GetComponent<RectTransform>();
            tRT.anchorMin = Vector2.zero;
            tRT.anchorMax = Vector2.one;
            tRT.offsetMin = new Vector2(16f, 2f);
            tRT.offsetMax = new Vector2(-16f, -2f);
            var textTmp = textGO.GetComponent<TextMeshProUGUI>();
            textTmp.font = font;
            textTmp.fontSize = 15f;
            textTmp.color = Color.white;
            textTmp.alignment = TextAlignmentOptions.MidlineLeft;

            // Placeholder
            var phGO = new GameObject("Placeholder", typeof(RectTransform), typeof(TextMeshProUGUI));
            phGO.transform.SetParent(go.transform, false);
            var phRT = phGO.GetComponent<RectTransform>();
            phRT.anchorMin = Vector2.zero;
            phRT.anchorMax = Vector2.one;
            phRT.offsetMin = new Vector2(16f, 2f);
            phRT.offsetMax = new Vector2(-16f, -2f);
            var phTmp = phGO.GetComponent<TextMeshProUGUI>();
            phTmp.font = font;
            phTmp.fontSize = 15f;
            phTmp.color = new Color(0.5f, 0.55f, 0.65f, 0.65f);
            phTmp.alignment = TextAlignmentOptions.MidlineLeft;
            phTmp.text = placeholderText;

            input.textComponent = textTmp;
            input.placeholder = phTmp;
            input.fontAsset = font;

            return go;
        }

        private static (GameObject cardGO, Button btn, Image hlImg) CreateGenderCard(
            Transform parent, string name, Vector2 anchoredPos, Vector2 size,
            string title, string desc, Color themeColor,
            Sprite bgSprite, TMP_FontAsset boldFont, TMP_FontAsset medFont)
        {
            var cardGO = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            cardGO.transform.SetParent(parent, false);
            var cRT = cardGO.GetComponent<RectTransform>();
            cRT.anchorMin = new Vector2(0f, 1f);
            cRT.anchorMax = new Vector2(0f, 1f);
            cRT.pivot = new Vector2(0f, 1f);
            cRT.anchoredPosition = anchoredPos;
            cRT.sizeDelta = size;

            var cImg = cardGO.GetComponent<Image>();
            cImg.sprite = bgSprite;
            cImg.type = Image.Type.Sliced;
            cImg.color = new Color(0.10f, 0.13f, 0.20f, 0.95f);
            var btn = cardGO.GetComponent<Button>();

            // Border / Highlight frame
            var hlGO = new GameObject("HighlightFrame", typeof(RectTransform), typeof(Image));
            hlGO.transform.SetParent(cardGO.transform, false);
            var hlRT = hlGO.GetComponent<RectTransform>();
            hlRT.anchorMin = Vector2.zero;
            hlRT.anchorMax = Vector2.one;
            hlRT.offsetMin = new Vector2(-3f, -3f);
            hlRT.offsetMax = new Vector2(3f, 3f);
            var hlImg = hlGO.GetComponent<Image>();
            hlImg.sprite = bgSprite;
            hlImg.type = Image.Type.Sliced;
            hlImg.color = new Color(themeColor.r, themeColor.g, themeColor.b, 0.35f);
            hlImg.raycastTarget = false;
            hlGO.transform.SetAsFirstSibling();

            // Title
            var titleGO = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGO.transform.SetParent(cardGO.transform, false);
            var tRT = titleGO.GetComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0f, 1f);
            tRT.anchorMax = new Vector2(1f, 1f);
            tRT.pivot = new Vector2(0f, 1f);
            tRT.anchoredPosition = new Vector2(14f, -14f);
            tRT.sizeDelta = new Vector2(270f, 28f);
            var tTmp = titleGO.GetComponent<TextMeshProUGUI>();
            tTmp.font = boldFont;
            tTmp.fontSize = 15.5f;
            tTmp.color = themeColor;
            tTmp.text = title;

            // Description
            var descGO = new GameObject("Desc", typeof(RectTransform), typeof(TextMeshProUGUI));
            descGO.transform.SetParent(cardGO.transform, false);
            var dRT = descGO.GetComponent<RectTransform>();
            dRT.anchorMin = new Vector2(0f, 1f);
            dRT.anchorMax = new Vector2(1f, 1f);
            dRT.pivot = new Vector2(0f, 1f);
            dRT.anchoredPosition = new Vector2(14f, -48f);
            dRT.sizeDelta = new Vector2(270f, 115f);
            var dTmp = descGO.GetComponent<TextMeshProUGUI>();
            dTmp.font = medFont;
            dTmp.fontSize = 12f;
            dTmp.lineSpacing = 10f;
            dTmp.color = new Color(0.82f, 0.86f, 0.94f, 0.95f);
            dTmp.text = desc;

            return (cardGO, btn, hlImg);
        }

        private static Sprite EnsureSolidMenuButtonSprite()
        {
            const int width = 512;
            const int height = 140;
            const int radius = 20;

            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var clear = new Color(0f, 0f, 0f, 0f);
            var fillColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            var borderColor = new Color(1f, 1f, 1f, 1f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float d = DistToRoundedRect(x, y, 0f, 0f, width, height, radius);
                    if (d > 0.5f)
                    {
                        tex.SetPixel(x, y, clear);
                    }
                    else if (d > -2.0f)
                    {
                        float alpha = Mathf.Clamp01(-d + 0.5f);
                        tex.SetPixel(x, y, Color.Lerp(clear, borderColor, alpha));
                    }
                    else
                    {
                        tex.SetPixel(x, y, fillColor);
                    }
                }
            }
            tex.Apply();

            string dir = Path.GetDirectoryName(SPRITE_CARD_BUTTON_SOLID);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            File.WriteAllBytes(SPRITE_CARD_BUTTON_SOLID, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(SPRITE_CARD_BUTTON_SOLID, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(SPRITE_CARD_BUTTON_SOLID) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = new Vector4(24, 24, 28, 28);
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_CARD_BUTTON_SOLID);
        }

        private static float DistToRoundedRect(float x, float y, float rx, float ry, float rw, float rh, float r)
        {
            float cx = rx + rw * 0.5f;
            float cy = ry + rh * 0.5f;
            float dx = Mathf.Abs(x - cx) - (rw * 0.5f - r);
            float dy = Mathf.Abs(y - cy) - (rh * 0.5f - r);
            return Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f)) + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;
        }
    }
}
