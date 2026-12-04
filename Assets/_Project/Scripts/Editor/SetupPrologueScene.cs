using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using Yarn.Unity;
using CC.UI;

namespace CC.Editor
{
    public static class SetupPrologueScene
    {
        private const string PROLOGUE_SCENE_PATH = "Assets/_Project/Scenes/Prologue.unity";
        private const string YARN_PROJECT_PATH = "Assets/_Project/Narrative/CC_Narrative.yarnproject";
        private const string FONT_PROMPT_BOLD = "Assets/_Project/Art/Fonts/Prompt-Bold SDF.asset";
        private const string FONT_PROMPT_MED = "Assets/_Project/Art/Fonts/Prompt-Medium SDF.asset";
        private const string FONT_CHAKRA_BOLD = "Assets/_Project/Art/Fonts/ChakraPetch-Bold SDF.asset";

        private const string SPRITE_BG = "Assets/_Project/Art/Environment/Condo/Condo_MainInterior_F3_Evening.png";
        private const string SPRITE_HEROINE = "Assets/_Project/Art/Characters/Heroine/Sprites/1.Normal.png";
        private const string SPRITE_GRANDMA_BEDROOM = "Assets/_Project/Art/Environment/Rooms/CG_Grandma_Bedroom.png";
        private const string SPRITE_OFFICE_PANORAMA = "Assets/_Project/Art/Environment/Rooms/CG_Office_JavaCorp_Panorama.png";
        private const string SPRITE_SEALED_ENVELOPE = "Assets/_Project/Art/Environment/Props/Prop_Sealed_Envelope.png";
        private const string SPRITE_LETTER_PARCHMENT = "Assets/_Project/Art/Environment/Props/Prop_Letter_CrispyPork.png";
        private const string SPRITE_CASH_JAR = "Assets/_Project/Art/Environment/Props/Prop_Grandma_CashJar.png";
        private const string SPRITE_BUS_PHONE = "Assets/_Project/Art/Intro/Scene4.1.png";
        private const string SPRITE_BUS_NAVY = "Assets/_Project/Art/Intro/Scene4.2.png";
        private const string SPRITE_STUDIO_DOOR = "Assets/_Project/Art/CG/CG1.png";
        private const string SPRITE_STUDIO_INTERIOR = "Assets/_Project/Art/Intro/Scene5.1.png";

        private const string SPRITE_WINDOW_FRAME = "Assets/_Project/Art/UI/CreatorOS/creator_os_window_frame.png";
        private const string SPRITE_CARD_BUTTON = "Assets/_Project/Art/UI/CreatorOS/creator_card_button.png";
        private const string SPRITE_CAPSULE_PILL = "Assets/_Project/Art/UI/CreatorOS/creator_capsule_pill.png";
        private const string SPRITE_DIALOGUE_BOX = "Assets/_Project/Art/UI/Dialogue/dialogue_box_cc_canvas.png";
        private const string SPRITE_DIALOGUE_NAMETAG = "Assets/_Project/Art/UI/Dialogue/dialogue_nametag_cc.png";
        private const string SPRITE_ICON_BRUSH = "Assets/_Project/Art/UI/Dialogue/dialogue_icon_brush.png";
        private const string SPRITE_ICON_CHEVRON = "Assets/_Project/Art/UI/Dialogue/dialogue_icon_chevron.png";

        [MenuItem("Tools/C&C/Create & Setup Prologue Scene", priority = 2)]
        public static void CreateAndSetupScene()
        {
            string dir = Path.GetDirectoryName(PROLOGUE_SCENE_PATH);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            // 1. Create fresh new scene
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 2. Setup Camera
            var camGO = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            var cam = camGO.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.05f, 0.08f, 1f);
            cam.orthographic = true;
            cam.orthographicSize = 5f;

            // 3. Setup EventSystem
            var esGO = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            // 3.5 Setup AudioManager for Prologue BGM & SFX
            var audioGO = new GameObject("AudioManager", typeof(CC.Core.AudioManager));
            var audioMgr = audioGO.GetComponent<CC.Core.AudioManager>();
            var sAudio = new SerializedObject(audioMgr);
            sAudio.FindProperty("bgmDayWork").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/BGM/bgm_day_work.wav");
            sAudio.FindProperty("bgmNightChill").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/BGM/bgm_night_chill.wav");
            sAudio.FindProperty("sfxUiClick").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/sfx_ui_click.wav");
            sAudio.FindProperty("sfxNotify").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/sfx_notify.wav");
            sAudio.FindProperty("sfxPhoneVibrate").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/sfx_phone_vibrate.wav");
            sAudio.FindProperty("sfxBugGlitch").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/sfx_bug_glitch.wav");
            sAudio.FindProperty("sfxCoin").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/sfx_coin.wav");
            sAudio.ApplyModifiedProperties();

            // 4. Load Assets
            var promptBoldFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_PROMPT_BOLD);
            var promptMedFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_PROMPT_MED);
            var chakraBoldFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_CHAKRA_BOLD);

            var bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_BG);
            var heroineSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_HEROINE);
            var grandmaBedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_GRANDMA_BEDROOM);
            var officePannoSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_OFFICE_PANORAMA);
            var envelopeSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_SEALED_ENVELOPE);
            var letterParchmentSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_LETTER_PARCHMENT);
            var cashJarSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_CASH_JAR);
            var busPhoneSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_BUS_PHONE);
            var busNavySprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_BUS_NAVY);
            var studioDoorSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_STUDIO_DOOR);
            var studioInteriorSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_STUDIO_INTERIOR);

            var windowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_WINDOW_FRAME);
            var cardSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_CARD_BUTTON);
            var capsuleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_CAPSULE_PILL);
            var dialogueBoxSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_DIALOGUE_BOX);
            var dialogueNametagSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_DIALOGUE_NAMETAG);
            var brushIconSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_ICON_BRUSH);
            var chevronIconSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_ICON_CHEVRON);

            // 5. Setup Canvas
            var canvasGO = new GameObject("PrologueCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(PrologueController));
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var controller = canvasGO.GetComponent<PrologueController>();
            var serializedCtrl = new SerializedObject(controller);

            // 5.1 Setup Yarn Spinner DialogueRunner & VariableStorage
            var yarnProject = AssetDatabase.LoadAssetAtPath<YarnProject>(YARN_PROJECT_PATH);
            if (yarnProject == null || yarnProject.Program == null || yarnProject.Program.Nodes.Count == 0)
            {
                var compilerProject = new Yarn.Compiler.Project
                {
                    ExcludeFilePatterns = new[] { "**/*~/*", "./Samples/Yarn Spinner*/*" }
                };
                File.WriteAllText(Path.GetFullPath(YARN_PROJECT_PATH), compilerProject.GetJson(), System.Text.Encoding.UTF8);
                AssetDatabase.ImportAsset(YARN_PROJECT_PATH, ImportAssetOptions.ForceUpdate);
                yarnProject = AssetDatabase.LoadAssetAtPath<YarnProject>(YARN_PROJECT_PATH);
            }
            var yarnGO = new GameObject("YarnDialogueSystem", typeof(DialogueRunner), typeof(InMemoryVariableStorage), typeof(BuiltinLocalisedLineProvider));
            yarnGO.transform.SetParent(canvasGO.transform, false);

            var runner = yarnGO.GetComponent<DialogueRunner>();
            var varStorage = yarnGO.GetComponent<InMemoryVariableStorage>();
            var lineProvider = yarnGO.GetComponent<BuiltinLocalisedLineProvider>();

            var serializedRunner = new SerializedObject(runner);
            serializedRunner.FindProperty("yarnProject").objectReferenceValue = yarnProject;
            serializedRunner.FindProperty("variableStorage").objectReferenceValue = varStorage;
            serializedRunner.FindProperty("lineProvider").objectReferenceValue = lineProvider;
            serializedRunner.FindProperty("autoStart").boolValue = false;
            serializedRunner.FindProperty("startNode").stringValue = "Prologue_Start";
            var presentersProp = serializedRunner.FindProperty("dialoguePresenters");
            presentersProp.arraySize = 1;
            presentersProp.GetArrayElementAtIndex(0).objectReferenceValue = controller;
            serializedRunner.ApplyModifiedProperties();

            var serializedProvider = new SerializedObject(lineProvider);
            var lpProjectProp = serializedProvider.FindProperty("yarnProject");
            if (lpProjectProp != null) lpProjectProp.objectReferenceValue = yarnProject;
            serializedProvider.ApplyModifiedProperties();

            serializedCtrl.FindProperty("dialogueRunner").objectReferenceValue = runner;
            serializedCtrl.FindProperty("prologueYarnProject").objectReferenceValue = yarnProject;

            // 6. Fullscreen Backdrop Image
            var bgGO = new GameObject("BackdropImage", typeof(RectTransform), typeof(Image));
            bgGO.transform.SetParent(canvasGO.transform, false);
            SetStretch(bgGO.GetComponent<RectTransform>());
            var bgImg = bgGO.GetComponent<Image>();
            bgImg.color = new Color(0.08f, 0.08f, 0.12f, 1f);
            bgImg.raycastTarget = false;
            serializedCtrl.FindProperty("backdropImage").objectReferenceValue = bgImg;

            // 7. Scene Visual Overlays Root
            var overlaysRoot = new GameObject("VisualOverlaysRoot", typeof(RectTransform));
            overlaysRoot.transform.SetParent(canvasGO.transform, false);
            SetStretch(overlaysRoot.GetComponent<RectTransform>());

            // 7.1 Scene 1: Bedroom Overlay (Grandma's Bedroom Pixel CG)
            var bedOverlayGO = CreateOverlayGroup(overlaysRoot, "Scene1_BedroomOverlay");
            var envRT = CreateBedroomVisuals(bedOverlayGO, grandmaBedSprite, envelopeSprite);
            serializedCtrl.FindProperty("bedroomOverlayGroup").objectReferenceValue = bedOverlayGO.GetComponent<CanvasGroup>();
            serializedCtrl.FindProperty("bedroomEnvelopeRect").objectReferenceValue = envRT;

            // 7.2 Scene 2: Office Overlay (JAVA CORP Panorama)
            var officeOverlayGO = CreateOverlayGroup(overlaysRoot, "Scene2_OfficeOverlay");
            CreateOfficeVisuals(officeOverlayGO, officePannoSprite, envelopeSprite, out RectTransform officePannoRT, out RectTransform officeEnvRT);
            serializedCtrl.FindProperty("officeOverlayGroup").objectReferenceValue = officeOverlayGO.GetComponent<CanvasGroup>();
            serializedCtrl.FindProperty("officePanoramaRect").objectReferenceValue = officePannoRT;
            serializedCtrl.FindProperty("officeEnvelopeRect").objectReferenceValue = officeEnvRT;

            // 7.3 Scene 3: Letter Overlay
            var letterOverlayGO = CreateOverlayGroup(overlaysRoot, "Scene3_LetterOverlay");
            var letterText = CreateLetterModal(letterOverlayGO, letterParchmentSprite, envelopeSprite, cashJarSprite, promptBoldFont, promptMedFont);
            serializedCtrl.FindProperty("letterOverlayGroup").objectReferenceValue = letterOverlayGO.GetComponent<CanvasGroup>();
            serializedCtrl.FindProperty("letterContentText").objectReferenceValue = letterText;

            // 7.4 Scene 4: Bus Overlay (4.1 Phone Chat + 4.2 Navy on Bus)
            var busOverlayGO = CreateOverlayGroup(overlaysRoot, "Scene4_BusOverlay");
            CreateBusVisuals(busOverlayGO, busPhoneSprite, busNavySprite, cardSprite, promptBoldFont, promptMedFont, serializedCtrl);
            serializedCtrl.FindProperty("busOverlayGroup").objectReferenceValue = busOverlayGO.GetComponent<CanvasGroup>();

            // 7.5 Scene 5: Studio Arrival Overlay
            var studioOverlayGO = CreateOverlayGroup(overlaysRoot, "Scene5_StudioArrivalOverlay");
            var (studioBgImg, heroineImg) = CreateStudioArrivalVisuals(studioOverlayGO, studioDoorSprite, heroineSprite);
            serializedCtrl.FindProperty("studioArrivalOverlayGroup").objectReferenceValue = studioOverlayGO.GetComponent<CanvasGroup>();
            serializedCtrl.FindProperty("studioBgImage").objectReferenceValue = studioBgImg;
            serializedCtrl.FindProperty("studioDoorSprite").objectReferenceValue = studioDoorSprite;
            serializedCtrl.FindProperty("studioInteriorSprite").objectReferenceValue = studioInteriorSprite;
            serializedCtrl.FindProperty("heroineImage").objectReferenceValue = heroineImg;

            // 7.6 Title Card Overlay
            var titleOverlayGO = CreateOverlayGroup(overlaysRoot, "TitleCardOverlay");
            CreateTitleCardVisuals(titleOverlayGO, windowSprite, chakraBoldFont, promptBoldFont);
            serializedCtrl.FindProperty("titleCardOverlayGroup").objectReferenceValue = titleOverlayGO.GetComponent<CanvasGroup>();

            // 8. Dialogue Box UI (Option C: Full-Width Edge-to-Edge Clean Indie Canvas)
            var diagBoxGO = new GameObject("DialogueBoxContainer", typeof(RectTransform), typeof(CanvasGroup));
            diagBoxGO.transform.SetParent(canvasGO.transform, false);
            var diagRT = diagBoxGO.GetComponent<RectTransform>();
            diagRT.anchorMin = new Vector2(0f, 0f);
            diagRT.anchorMax = new Vector2(1f, 0f);
            diagRT.pivot = new Vector2(0.5f, 0f);
            diagRT.offsetMin = new Vector2(0f, 0f);
            diagRT.offsetMax = new Vector2(0f, 290f);

            var diagCG = diagBoxGO.GetComponent<CanvasGroup>();
            diagCG.blocksRaycasts = false;
            diagCG.interactable = false;
            serializedCtrl.FindProperty("dialogueBoxCanvasGroup").objectReferenceValue = diagCG;

            // Dialogue Box Frame (Frosted White-Slate 9-Slice)
            var diagFrameGO = new GameObject("FrameImage", typeof(RectTransform), typeof(Image));
            diagFrameGO.transform.SetParent(diagBoxGO.transform, false);
            SetStretch(diagFrameGO.GetComponent<RectTransform>());
            var dfImg = diagFrameGO.GetComponent<Image>();
            if (dialogueBoxSprite != null)
            {
                dfImg.sprite = dialogueBoxSprite;
                dfImg.type = Image.Type.Sliced;
                dfImg.color = Color.white;
            }
            else
            {
                dfImg.color = new Color(0.95f, 0.96f, 0.98f, 0.96f);
            }
            dfImg.raycastTarget = false;

            // Corner Accents: Paintbrush (Top-Left) & </> Code Brackets (Top-Right / Bottom-Left)
            if (brushIconSprite != null)
            {
                var brushGO = new GameObject("BrushAccent", typeof(RectTransform), typeof(Image));
                brushGO.transform.SetParent(diagBoxGO.transform, false);
                var brRT = brushGO.GetComponent<RectTransform>();
                brRT.anchorMin = new Vector2(0f, 1f);
                brRT.anchorMax = new Vector2(0f, 1f);
                brRT.pivot = new Vector2(0f, 1f);
                brRT.anchoredPosition = new Vector2(18f, -18f);
                brRT.sizeDelta = new Vector2(22f, 22f);
                var brImg = brushGO.GetComponent<Image>();
                brImg.sprite = brushIconSprite;
                brImg.color = new Color(0.32f, 0.42f, 0.58f, 0.65f);
                brImg.raycastTarget = false;
            }

            CreateCodeAccentLabel(diagBoxGO.transform, "CodeAccentTopRight", new Vector2(1f, 1f), new Vector2(-24f, -18f), chakraBoldFont ?? promptBoldFont);
            CreateCodeAccentLabel(diagBoxGO.transform, "CodeAccentBottomLeft", new Vector2(0f, 0f), new Vector2(22f, 16f), chakraBoldFont ?? promptBoldFont);

            // Floating Speaker Nameplate Pill (Overlapping Top-Left Edge)
            var spkPillGO = new GameObject("SpeakerNamePill", typeof(RectTransform), typeof(Image));
            spkPillGO.transform.SetParent(diagBoxGO.transform, false);
            var spkPillRT = spkPillGO.GetComponent<RectTransform>();
            spkPillRT.anchorMin = new Vector2(0f, 1f);
            spkPillRT.anchorMax = new Vector2(0f, 1f);
            spkPillRT.pivot = new Vector2(0f, 0.5f);
            spkPillRT.anchoredPosition = new Vector2(48f, 0f);
            spkPillRT.sizeDelta = new Vector2(360f, 58f);
            var spkPillImg = spkPillGO.GetComponent<Image>();
            spkPillImg.sprite = dialogueNametagSprite ?? cardSprite;
            spkPillImg.type = Image.Type.Sliced;
            spkPillImg.color = new Color(0.14f, 0.22f, 0.39f, 0.98f);
            spkPillImg.raycastTarget = false;
            serializedCtrl.FindProperty("speakerNamePillImage").objectReferenceValue = spkPillImg;

            var spkGO = new GameObject("SpeakerNameText", typeof(RectTransform), typeof(TextMeshProUGUI));
            spkGO.transform.SetParent(spkPillGO.transform, false);
            SetStretch(spkGO.GetComponent<RectTransform>());
            var spkTMP = spkGO.GetComponent<TextMeshProUGUI>();
            spkTMP.font = promptBoldFont;
            spkTMP.fontSize = 25f;
            spkTMP.alignment = TextAlignmentOptions.Center;
            spkTMP.color = Color.white;
            spkTMP.text = "ผู้พูด";
            spkTMP.raycastTarget = false;
            serializedCtrl.FindProperty("speakerNameText").objectReferenceValue = spkTMP;

            // Dialogue Content Text (Dark Navy-Charcoal on Frosted Card)
            var contentGO = new GameObject("DialogueContentText", typeof(RectTransform), typeof(TextMeshProUGUI));
            contentGO.transform.SetParent(diagBoxGO.transform, false);
            var cRT = contentGO.GetComponent<RectTransform>();
            cRT.anchorMin = new Vector2(0f, 0f);
            cRT.anchorMax = new Vector2(1f, 1f);
            cRT.offsetMin = new Vector2(64f, 68f);
            cRT.offsetMax = new Vector2(-100f, -44f);
            var cTMP = contentGO.GetComponent<TextMeshProUGUI>();
            cTMP.font = promptMedFont;
            cTMP.fontSize = 30f;
            cTMP.lineSpacing = 14f;
            cTMP.color = new Color(0.11f, 0.14f, 0.22f, 1f);
            cTMP.text = "บทสนทนาจะปรากฏขึ้นตรงนี้...";
            cTMP.raycastTarget = false;
            var pNurse = contentGO.AddComponent<PhEngine.ThaiTextCare.ThaiTextNurse>();
            pNurse.IsTokenize = true;
            serializedCtrl.FindProperty("dialogueContentText").objectReferenceValue = cTMP;

            // Click to Advance Indicator (Crisp ">" Chevron in Bottom-Right above utility bar)
            var promptGO = new GameObject("ClickPromptText", typeof(RectTransform), typeof(TextMeshProUGUI));
            promptGO.transform.SetParent(diagBoxGO.transform, false);
            var pRT = promptGO.GetComponent<RectTransform>();
            pRT.anchorMin = new Vector2(1f, 0f);
            pRT.anchorMax = new Vector2(1f, 0f);
            pRT.pivot = new Vector2(1f, 0f);
            pRT.anchoredPosition = new Vector2(-44f, 68f);
            pRT.sizeDelta = new Vector2(34f, 34f);
            var pTMP = promptGO.GetComponent<TextMeshProUGUI>();
            pTMP.font = promptMedFont;
            pTMP.fontSize = 15f;
            pTMP.text = "";
            pTMP.raycastTarget = false;
            serializedCtrl.FindProperty("clickToAdvanceText").objectReferenceValue = pTMP;

            if (chevronIconSprite != null)
            {
                var chevGO = new GameObject("ChevronIcon", typeof(RectTransform), typeof(Image));
                chevGO.transform.SetParent(promptGO.transform, false);
                SetStretch(chevGO.GetComponent<RectTransform>());
                var chevImg = chevGO.GetComponent<Image>();
                chevImg.sprite = chevronIconSprite;
                chevImg.preserveAspect = true;
                chevImg.color = new Color(0.14f, 0.22f, 0.39f, 0.9f);
                chevImg.raycastTarget = false;
            }

            // 9. Fullscreen Advance Button (Placed ON TOP of visual overlays and dialogue box)
            var advBtnGO = new GameObject("ScreenAdvanceButton", typeof(RectTransform), typeof(Image), typeof(Button));
            advBtnGO.transform.SetParent(canvasGO.transform, false);
            SetStretch(advBtnGO.GetComponent<RectTransform>());
            var advImg = advBtnGO.GetComponent<Image>();
            advImg.color = new Color(0f, 0f, 0f, 0.001f); // Transparent raycast target
            advImg.raycastTarget = true;
            serializedCtrl.FindProperty("screenAdvanceButton").objectReferenceValue = advBtnGO.GetComponent<Button>();

            // 10. Bottom Utility Bar (Auto / Skip / Log / Save / Load / Setting) - Placed ON TOP of ScreenAdvanceButton
            CreateBottomUtilityBar(canvasGO, dialogueNametagSprite ?? cardSprite, promptBoldFont, serializedCtrl);

            // 10.1 Log Modal, Setting Modal & Notice Toast
            CreateLogModal(canvasGO, dialogueBoxSprite ?? windowSprite, dialogueNametagSprite ?? cardSprite, promptBoldFont, promptMedFont, serializedCtrl);
            CreateSettingModal(canvasGO, dialogueBoxSprite ?? windowSprite, dialogueNametagSprite ?? cardSprite, promptBoldFont, promptMedFont, serializedCtrl);
            CreateNoticeToast(canvasGO, dialogueNametagSprite ?? cardSprite, promptBoldFont, serializedCtrl);

            // 11. Fullscreen Fade Curtain (Topmost layer)
            var curtainGO = new GameObject("FadeCurtain", typeof(RectTransform), typeof(Image));
            curtainGO.transform.SetParent(canvasGO.transform, false);
            SetStretch(curtainGO.GetComponent<RectTransform>());
            var cImg = curtainGO.GetComponent<Image>();
            cImg.color = Color.black;
            cImg.raycastTarget = false;
            serializedCtrl.FindProperty("fadeCurtain").objectReferenceValue = cImg;

            serializedCtrl.ApplyModifiedProperties();

            // 12. Save scene and configure EditorBuildSettings
            EditorSceneManager.SaveScene(scene, PROLOGUE_SCENE_PATH);
            UpdateBuildSettingsWithPrologue();

            Debug.Log("<color=#4ECCA3><b>[Prologue Setup]</b></color> ✔️ Successfully created & wired Prologue scene at: " + PROLOGUE_SCENE_PATH);
        }

        private static GameObject CreateOverlayGroup(GameObject parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(parent.transform, false);
            SetStretch(go.GetComponent<RectTransform>());
            var cg = go.GetComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;
            return go;
        }

        private static RectTransform CreateBedroomVisuals(GameObject parent, Sprite bedSprite, Sprite envelopeSprite)
        {
            var bgGO = new GameObject("GrandmaBedroomCG", typeof(RectTransform), typeof(Image));
            bgGO.transform.SetParent(parent.transform, false);
            SetStretch(bgGO.GetComponent<RectTransform>());
            var img = bgGO.GetComponent<Image>();
            img.sprite = bedSprite;
            img.preserveAspect = true;
            img.raycastTarget = false;

            // Envelope resting in Grandma's hand from the very start
            var envGO = new GameObject("GrandmaHandEnvelope", typeof(RectTransform), typeof(Image));
            envGO.transform.SetParent(parent.transform, false);
            var envRT = envGO.GetComponent<RectTransform>();
            envRT.anchorMin = new Vector2(0.5f, 0.5f);
            envRT.anchorMax = new Vector2(0.5f, 0.5f);
            envRT.pivot = new Vector2(0.5f, 0.5f);
            envRT.anchoredPosition = new Vector2(15f, -200f);
            envRT.sizeDelta = new Vector2(100f, 175f);
            envRT.localScale = new Vector3(0.7f, 0.7f, 1f);
            envRT.localEulerAngles = new Vector3(0f, 0f, -12f);

            var envImg = envGO.GetComponent<Image>();
            envImg.sprite = envelopeSprite;
            envImg.preserveAspect = true;
            envImg.raycastTarget = false;

            return envRT;
        }

        private static void CreateOfficeVisuals(GameObject parent, Sprite panoramaSprite, Sprite envelopeSprite, out RectTransform pannoRT, out RectTransform envRT)
        {
            // Viewport container with mask
            var containerGO = new GameObject("OfficePanoramaContainer", typeof(RectTransform), typeof(RectMask2D));
            containerGO.transform.SetParent(parent.transform, false);
            SetStretch(containerGO.GetComponent<RectTransform>());

            // Panorama Image Strip (3840 x 1080)
            var pannoGO = new GameObject("OfficePanoramaStrip", typeof(RectTransform), typeof(Image));
            pannoGO.transform.SetParent(containerGO.transform, false);
            pannoRT = pannoGO.GetComponent<RectTransform>();
            pannoRT.anchorMin = new Vector2(0.5f, 0.5f);
            pannoRT.anchorMax = new Vector2(0.5f, 0.5f);
            pannoRT.pivot = new Vector2(0.5f, 0.5f);
            pannoRT.anchoredPosition = new Vector2(960f, 0f); // Starts at the far left
            pannoRT.sizeDelta = new Vector2(3840f, 1080f);

            var pannoImg = pannoGO.GetComponent<Image>();
            pannoImg.sprite = panoramaSprite;
            pannoImg.preserveAspect = true;
            pannoImg.raycastTarget = false;

            // Office Drawer Envelope (starts hidden, pops up at step 15)
            var envGO = new GameObject("OfficeDrawerEnvelope", typeof(RectTransform), typeof(Image));
            envGO.transform.SetParent(parent.transform, false);
            envRT = envGO.GetComponent<RectTransform>();
            envRT.anchorMin = new Vector2(0.5f, 0.5f);
            envRT.anchorMax = new Vector2(0.5f, 0.5f);
            envRT.pivot = new Vector2(0.5f, 0.5f);
            envRT.anchoredPosition = new Vector2(250f, -450f);
            envRT.sizeDelta = new Vector2(100f, 175f);
            envRT.localScale = new Vector3(0.5f, 0.5f, 1f);

            var envImg = envGO.GetComponent<Image>();
            envImg.sprite = envelopeSprite;
            envImg.preserveAspect = true;
            envImg.raycastTarget = false;
            envGO.SetActive(false);
        }

        private static TextMeshProUGUI CreateLetterModal(GameObject parent, Sprite letterSprite, Sprite envelopeSprite, Sprite cashJarSprite, TMP_FontAsset boldFont, TMP_FontAsset medFont)
        {
            // Vertical Parchment Letter Modal (Center)
            var modal = new GameObject("LetterModal", typeof(RectTransform), typeof(Image));
            modal.transform.SetParent(parent.transform, false);
            var rt = modal.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, 15f);
            rt.sizeDelta = new Vector2(650f, 960f);

            var img = modal.GetComponent<Image>();
            img.sprite = letterSprite;
            img.preserveAspect = true;
            img.raycastTarget = false;

            // Sealed Envelope Graphic on Left
            if (envelopeSprite != null)
            {
                var envGO = new GameObject("SealedEnvelopeGraphic", typeof(RectTransform), typeof(Image));
                envGO.transform.SetParent(parent.transform, false);
                var eRT = envGO.GetComponent<RectTransform>();
                eRT.anchorMin = new Vector2(0.5f, 0.5f);
                eRT.anchorMax = new Vector2(0.5f, 0.5f);
                eRT.pivot = new Vector2(0.5f, 0.5f);
                eRT.anchoredPosition = new Vector2(-460f, -60f);
                eRT.sizeDelta = new Vector2(140f, 245f);
                eRT.localEulerAngles = new Vector3(0f, 0f, -12f);
                var eImg = envGO.GetComponent<Image>();
                eImg.sprite = envelopeSprite;
                eImg.preserveAspect = true;
                eImg.raycastTarget = false;
            }

            // Letter Body Text inside the vertical parchment
            var contentGO = new GameObject("LetterBody", typeof(RectTransform), typeof(TextMeshProUGUI));
            contentGO.transform.SetParent(modal.transform, false);
            var cRT = contentGO.GetComponent<RectTransform>();
            cRT.anchorMin = new Vector2(0f, 0f);
            cRT.anchorMax = new Vector2(1f, 1f);
            cRT.offsetMin = new Vector2(65f, 45f);
            cRT.offsetMax = new Vector2(-65f, -270f); // Below the Crispy Pork Belly header!
            var cTMP = contentGO.GetComponent<TextMeshProUGUI>();
            cTMP.font = medFont;
            cTMP.fontSize = 19.5f;
            cTMP.enableAutoSizing = true;
            cTMP.fontSizeMin = 13f;
            cTMP.fontSizeMax = 19.5f;
            cTMP.lineSpacing = 6f;
            cTMP.color = new Color(0.22f, 0.14f, 0.08f); // Rich dark antique ink
            cTMP.text = "ข้อความในจดหมาย...";
            cTMP.raycastTarget = false;

            // Subtle click prompt at the bottom of parchment
            var promptGO = new GameObject("LetterClickPrompt", typeof(RectTransform), typeof(TextMeshProUGUI));
            promptGO.transform.SetParent(modal.transform, false);
            var pRT = promptGO.GetComponent<RectTransform>();
            pRT.anchorMin = new Vector2(0.5f, 0f);
            pRT.anchorMax = new Vector2(0.5f, 0f);
            pRT.pivot = new Vector2(0.5f, 0f);
            pRT.anchoredPosition = new Vector2(0f, 15f);
            pRT.sizeDelta = new Vector2(400f, 25f);
            var pTMP = promptGO.GetComponent<TextMeshProUGUI>();
            pTMP.font = medFont;
            pTMP.fontSize = 15f;
            pTMP.alignment = TextAlignmentOptions.Center;
            pTMP.color = new Color(0.55f, 0.38f, 0.22f, 0.85f);
            pTMP.text = "[ คลิกเพื่อไปต่อ / เก็บจดหมาย > ]";
            pTMP.raycastTarget = false;

            return cTMP;
        }

        private static void CreateBusVisuals(GameObject parent, Sprite busPhoneSprite, Sprite busNavySprite, Sprite cardSprite, TMP_FontAsset boldFont, TMP_FontAsset medFont, SerializedObject serializedCtrl)
        {
            // --- 4.1: Navy's Hands Holding Smartphone on Bus ---
            var phoneViewGO = CreateOverlayGroup(parent, "BusPhoneView");
            serializedCtrl.FindProperty("busPhoneViewGroup").objectReferenceValue = phoneViewGO.GetComponent<CanvasGroup>();

            var phoneCG = new GameObject("BusPhoneCG", typeof(RectTransform), typeof(Image));
            phoneCG.transform.SetParent(phoneViewGO.transform, false);
            SetStretch(phoneCG.GetComponent<RectTransform>());
            var phoneImg = phoneCG.GetComponent<Image>();
            phoneImg.sprite = busPhoneSprite;
            phoneImg.preserveAspect = true;
            phoneImg.raycastTarget = false;

            // Phone Screen Chat Area (aligned inside the smartphone bezel of Scene4.1.png)
            var screenGO = new GameObject("PhoneScreenArea", typeof(RectTransform), typeof(RectMask2D));
            screenGO.transform.SetParent(phoneViewGO.transform, false);
            var screenRT = screenGO.GetComponent<RectTransform>();
            screenRT.anchorMin = new Vector2(0.405f, 0.055f);
            screenRT.anchorMax = new Vector2(0.635f, 0.935f);
            screenRT.offsetMin = Vector2.zero;
            screenRT.offsetMax = Vector2.zero;

            // Chat Header Bar
            var headerGO = new GameObject("ChatHeader", typeof(RectTransform), typeof(Image));
            headerGO.transform.SetParent(screenGO.transform, false);
            var hRT = headerGO.GetComponent<RectTransform>();
            hRT.anchorMin = new Vector2(0f, 1f);
            hRT.anchorMax = new Vector2(1f, 1f);
            hRT.pivot = new Vector2(0.5f, 1f);
            hRT.anchoredPosition = Vector2.zero;
            hRT.sizeDelta = new Vector2(0f, 64f);
            var hImg = headerGO.GetComponent<Image>();
            hImg.color = new Color(0.14f, 0.16f, 0.24f, 0.94f);
            hImg.raycastTarget = false;

            var hTextGO = new GameObject("HeaderText", typeof(RectTransform), typeof(TextMeshProUGUI));
            hTextGO.transform.SetParent(headerGO.transform, false);
            var htRT = hTextGO.GetComponent<RectTransform>();
            SetStretch(htRT);
            htRT.offsetMin = new Vector2(18f, 4f);
            htRT.offsetMax = new Vector2(-18f, -4f);
            var hTMP = hTextGO.GetComponent<TextMeshProUGUI>();
            hTMP.font = boldFont;
            hTMP.fontSize = 21f;
            hTMP.alignment = TextAlignmentOptions.MidlineLeft;
            hTMP.color = Color.white;
            hTMP.text = "Dev";
            hTMP.raycastTarget = false;
            serializedCtrl.FindProperty("phoneChatHeaderText").objectReferenceValue = hTMP;

            // Chat Messages Container (VerticalLayoutGroup)
            var msgContainerGO = new GameObject("ChatMessagesContainer", typeof(RectTransform), typeof(VerticalLayoutGroup));
            msgContainerGO.transform.SetParent(screenGO.transform, false);
            var mcRT = msgContainerGO.GetComponent<RectTransform>();
            SetStretch(mcRT);
            mcRT.offsetMin = new Vector2(14f, 52f);
            mcRT.offsetMax = new Vector2(-14f, -74f);
            var vlg = msgContainerGO.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(0, 0, 12, 12);
            vlg.spacing = 12f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            serializedCtrl.FindProperty("chatMessageContainer").objectReferenceValue = msgContainerGO.transform;

            // Subtle Phone Click Prompt at Bottom of Screen
            var promptGO = new GameObject("PhoneClickPrompt", typeof(RectTransform), typeof(TextMeshProUGUI));
            promptGO.transform.SetParent(screenGO.transform, false);
            var pRT = promptGO.GetComponent<RectTransform>();
            pRT.anchorMin = new Vector2(0f, 0f);
            pRT.anchorMax = new Vector2(1f, 0f);
            pRT.pivot = new Vector2(0.5f, 0f);
            pRT.anchoredPosition = new Vector2(0f, 10f);
            pRT.sizeDelta = new Vector2(0f, 32f);
            var pTMP = promptGO.GetComponent<TextMeshProUGUI>();
            pTMP.font = medFont;
            pTMP.fontSize = 15f;
            pTMP.alignment = TextAlignmentOptions.Center;
            pTMP.color = new Color(0.75f, 0.85f, 1f, 0.78f);
            pTMP.text = "[ คลิกเพื่อดูข้อความถัดไป > ]";
            pTMP.raycastTarget = false;

            // Chat Bubble Templates (Inactive)
            var devTemplate = CreateChatBubbleTemplate(parent, "ChatBubbleDevTemplate", cardSprite, medFont, isNavy: false);
            var navyTemplate = CreateChatBubbleTemplate(parent, "ChatBubbleNavyTemplate", cardSprite, medFont, isNavy: true);
            serializedCtrl.FindProperty("chatBubbleDevPrefab").objectReferenceValue = devTemplate;
            serializedCtrl.FindProperty("chatBubbleNavyPrefab").objectReferenceValue = navyTemplate;

            // --- 4.2: Navy Sitting on the Bus with Suitcase ---
            var navyViewGO = CreateOverlayGroup(parent, "BusNavyView");
            serializedCtrl.FindProperty("busNavyViewGroup").objectReferenceValue = navyViewGO.GetComponent<CanvasGroup>();

            var navyCG = new GameObject("BusNavyCG", typeof(RectTransform), typeof(Image));
            navyCG.transform.SetParent(navyViewGO.transform, false);
            SetStretch(navyCG.GetComponent<RectTransform>());
            var navyImg = navyCG.GetComponent<Image>();
            navyImg.sprite = busNavySprite;
            navyImg.preserveAspect = true;
            navyImg.raycastTarget = false;
        }

        private static GameObject CreateChatBubbleTemplate(GameObject parent, string name, Sprite cardSprite, TMP_FontAsset font, bool isNavy)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            root.transform.SetParent(parent.transform, false);
            var hlg = root.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = isNavy ? new RectOffset(68, 4, 0, 0) : new RectOffset(4, 68, 0, 0);
            hlg.childAlignment = isNavy ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = false;

            var bgGO = new GameObject("BubbleBG", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            bgGO.transform.SetParent(root.transform, false);
            var bgImg = bgGO.GetComponent<Image>();
            bgImg.sprite = cardSprite;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = isNavy ? new Color(0.76f, 0.30f, 0.56f, 0.96f) : new Color(0.22f, 0.27f, 0.38f, 0.96f);
            bgImg.raycastTarget = false;

            var vlg = bgGO.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(16, 16, 11, 11);
            vlg.childAlignment = TextAnchor.MiddleLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var textGO = new GameObject("MessageText", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGO.transform.SetParent(bgGO.transform, false);
            var tmp = textGO.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSize = 18.5f;
            tmp.lineSpacing = 4f;
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.color = Color.white;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.text = "...";
            tmp.raycastTarget = false;

            root.SetActive(false);
            return root;
        }

        private static (Image studioBgImg, Image heroineImg) CreateStudioArrivalVisuals(GameObject parent, Sprite bgSprite, Sprite heroineSprite)
        {
            // Studio Artwork Background
            var bgGO = new GameObject("StudioBG", typeof(RectTransform), typeof(Image));
            bgGO.transform.SetParent(parent.transform, false);
            SetStretch(bgGO.GetComponent<RectTransform>());
            var bgImg = bgGO.GetComponent<Image>();
            bgImg.sprite = bgSprite;
            bgImg.preserveAspect = true;
            bgImg.color = Color.white;
            bgImg.raycastTarget = false;

            // Heroine Half-Body Portrait Centered (VN-style waist-up framing above dialogue box)
            var heroineGO = new GameObject("HeroinePortrait", typeof(RectTransform), typeof(Image));
            heroineGO.transform.SetParent(parent.transform, false);
            var hRT = heroineGO.GetComponent<RectTransform>();
            hRT.anchorMin = new Vector2(0.22f, -0.45f);
            hRT.anchorMax = new Vector2(0.78f, 0.96f);
            hRT.pivot = new Vector2(0.5f, 0.5f);
            hRT.offsetMin = Vector2.zero;
            hRT.offsetMax = Vector2.zero;
            var hImg = heroineGO.GetComponent<Image>();
            hImg.sprite = heroineSprite;
            hImg.preserveAspect = true;
            hImg.raycastTarget = false;

            return (bgImg, hImg);
        }

        private static void CreateTitleCardVisuals(GameObject parent, Sprite frameSprite, TMP_FontAsset chakraFont, TMP_FontAsset boldFont)
        {
            // Solid black backdrop behind logo so background fades cleanly to black
            var blackBg = new GameObject("TitleBlackBackdrop", typeof(RectTransform), typeof(Image));
            blackBg.transform.SetParent(parent.transform, false);
            SetStretch(blackBg.GetComponent<RectTransform>());
            var bImg = blackBg.GetComponent<Image>();
            bImg.color = Color.black;
            bImg.raycastTarget = false;

            var card = new GameObject("TitleCard", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            card.transform.SetParent(parent.transform, false);
            var cardCG = card.GetComponent<CanvasGroup>();
            cardCG.alpha = 0f;
            var rt = card.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(980f, 320f);
            var img = card.GetComponent<Image>();
            img.sprite = frameSprite;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.12f, 0.08f, 0.22f, 0.96f);
            img.raycastTarget = false;

            var tGO = new GameObject("TitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
            tGO.transform.SetParent(card.transform, false);
            var tRT = tGO.GetComponent<RectTransform>();
            tRT.anchoredPosition = new Vector2(0f, 30f);
            tRT.sizeDelta = new Vector2(900f, 100f);
            var tTMP = tGO.GetComponent<TextMeshProUGUI>();
            tTMP.font = chakraFont ?? boldFont;
            tTMP.fontSize = 54f;
            tTMP.alignment = TextAlignmentOptions.Center;
            tTMP.color = new Color(1f, 0.85f, 0.35f);
            tTMP.text = "C&C : CODE & CANVAS";
            tTMP.raycastTarget = false;

            var subGO = new GameObject("TaglineText", typeof(RectTransform), typeof(TextMeshProUGUI));
            subGO.transform.SetParent(card.transform, false);
            var sRT = subGO.GetComponent<RectTransform>();
            sRT.anchoredPosition = new Vector2(0f, -40f);
            sRT.sizeDelta = new Vector2(900f, 60f);
            var sTMP = subGO.GetComponent<TextMeshProUGUI>();
            sTMP.font = boldFont;
            sTMP.fontSize = 24f;
            sTMP.alignment = TextAlignmentOptions.Center;
            sTMP.color = new Color(0.75f, 0.9f, 1f, 0.9f);
            sTMP.text = "สัญญาใต้ชายคาเดียวกันกำลังจะเริ่มต้นขึ้น ณ บัดนี้...";
            sTMP.raycastTarget = false;
        }

        private static void UpdateBuildSettingsWithPrologue()
        {
            var scenes = EditorBuildSettings.scenes;
            bool exists = false;
            foreach (var s in scenes)
            {
                if (s.path == PROLOGUE_SCENE_PATH)
                {
                    exists = true;
                    break;
                }
            }

            if (!exists)
            {
                var newScenes = new EditorBuildSettingsScene[scenes.Length + 1];
                newScenes[0] = scenes[0]; // MainMenu
                newScenes[1] = new EditorBuildSettingsScene(PROLOGUE_SCENE_PATH, true);
                for (int i = 1; i < scenes.Length; i++)
                {
                    newScenes[i + 1] = scenes[i];
                }
                EditorBuildSettings.scenes = newScenes;
                Debug.Log("<color=#4ECCA3><b>[Build Settings]</b></color> Added Prologue scene to EditorBuildSettings!");
            }
        }

        private static void CreateBottomUtilityBar(GameObject canvasGO, Sprite pillSprite, TMP_FontAsset boldFont, SerializedObject serializedCtrl)
        {
            var barGO = new GameObject("BottomUtilityBar", typeof(RectTransform), typeof(CanvasGroup), typeof(HorizontalLayoutGroup));
            barGO.transform.SetParent(canvasGO.transform, false);
            var rt = barGO.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(48f, 14f);
            rt.offsetMax = new Vector2(-48f, 54f);

            var cg = barGO.GetComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;
            serializedCtrl.FindProperty("utilityBarCanvasGroup").objectReferenceValue = cg;

            var hlg = barGO.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childAlignment = TextAnchor.MiddleRight;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var (autoBtn, autoImg, autoTmp) = CreateUtilityButton(barGO.transform, "AutoButton", "AUTO", 116f, pillSprite, boldFont);
            var (skipBtn, _, _) = CreateUtilityButton(barGO.transform, "SkipButton", "SKIP", 96f, pillSprite, boldFont);
            var (logBtn, _, _) = CreateUtilityButton(barGO.transform, "LogButton", "LOG", 96f, pillSprite, boldFont);
            var (saveBtn, _, _) = CreateUtilityButton(barGO.transform, "SaveButton", "SAVE", 96f, pillSprite, boldFont);
            var (loadBtn, _, _) = CreateUtilityButton(barGO.transform, "LoadButton", "LOAD", 96f, pillSprite, boldFont);
            var (settingBtn, _, _) = CreateUtilityButton(barGO.transform, "SettingButton", "SETTING", 120f, pillSprite, boldFont);

            serializedCtrl.FindProperty("autoPlayButton").objectReferenceValue = autoBtn;
            serializedCtrl.FindProperty("autoPlayButtonImage").objectReferenceValue = autoImg;
            serializedCtrl.FindProperty("autoPlayButtonText").objectReferenceValue = autoTmp;
            serializedCtrl.FindProperty("skipPrologueButton").objectReferenceValue = skipBtn;
            serializedCtrl.FindProperty("logButton").objectReferenceValue = logBtn;
            serializedCtrl.FindProperty("saveButton").objectReferenceValue = saveBtn;
            serializedCtrl.FindProperty("loadButton").objectReferenceValue = loadBtn;
            serializedCtrl.FindProperty("settingButton").objectReferenceValue = settingBtn;
        }

        private static (Button btn, Image img, TextMeshProUGUI tmp) CreateUtilityButton(Transform parent, string name, string label, float width, Sprite pillSprite, TMP_FontAsset boldFont)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(width, 36f);

            var img = go.GetComponent<Image>();
            img.sprite = pillSprite;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.16f, 0.24f, 0.38f, 0.92f);
            img.raycastTarget = true;

            var txtGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGO.transform.SetParent(go.transform, false);
            SetStretch(txtGO.GetComponent<RectTransform>());
            var tmp = txtGO.GetComponent<TextMeshProUGUI>();
            tmp.font = boldFont;
            tmp.fontSize = 15f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.text = label;
            tmp.raycastTarget = false;

            return (go.GetComponent<Button>(), img, tmp);
        }

        private static void CreateLogModal(GameObject canvasGO, Sprite boxSprite, Sprite pillSprite, TMP_FontAsset boldFont, TMP_FontAsset medFont, SerializedObject serializedCtrl)
        {
            var root = new GameObject("LogModalRoot", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(canvasGO.transform, false);
            SetStretch(root.GetComponent<RectTransform>());
            var dimImg = root.GetComponent<Image>();
            dimImg.color = new Color(0.05f, 0.08f, 0.14f, 0.72f);
            dimImg.raycastTarget = true;

            var panel = new GameObject("LogPanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(root.transform, false);
            var pRT = panel.GetComponent<RectTransform>();
            pRT.anchorMin = new Vector2(0.5f, 0.5f);
            pRT.anchorMax = new Vector2(0.5f, 0.5f);
            pRT.sizeDelta = new Vector2(1080f, 700f);
            var pImg = panel.GetComponent<Image>();
            pImg.sprite = boxSprite;
            pImg.type = Image.Type.Sliced;
            pImg.color = Color.white;
            pImg.raycastTarget = true;

            var titleGO = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGO.transform.SetParent(panel.transform, false);
            var tRT = titleGO.GetComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0f, 1f);
            tRT.anchorMax = new Vector2(1f, 1f);
            tRT.pivot = new Vector2(0.5f, 1f);
            tRT.anchoredPosition = new Vector2(0f, -20f);
            tRT.sizeDelta = new Vector2(-80f, 44f);
            var tTMP = titleGO.GetComponent<TextMeshProUGUI>();
            tTMP.font = boldFont;
            tTMP.fontSize = 24f;
            tTMP.color = new Color(0.14f, 0.22f, 0.39f);
            tTMP.text = "ประวัติบทสนทนา (Dialogue Log)";
            tTMP.raycastTarget = false;

            // ScrollView (transparent raycast Image required for Mouse Wheel & Drag scrolling!)
            var scrollGO = new GameObject("LogScrollView", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
            scrollGO.transform.SetParent(panel.transform, false);
            var scImg = scrollGO.GetComponent<Image>();
            scImg.color = new Color(0f, 0f, 0f, 0.001f);
            scImg.raycastTarget = true;
            var scRT = scrollGO.GetComponent<RectTransform>();
            SetStretch(scRT);
            scRT.offsetMin = new Vector2(44f, 80f);
            scRT.offsetMax = new Vector2(-44f, -76f);

            var contentGO = new GameObject("Content", typeof(RectTransform), typeof(ContentSizeFitter), typeof(VerticalLayoutGroup));
            contentGO.transform.SetParent(scrollGO.transform, false);
            var cRT = contentGO.GetComponent<RectTransform>();
            cRT.anchorMin = new Vector2(0f, 1f);
            cRT.anchorMax = new Vector2(1f, 1f);
            cRT.pivot = new Vector2(0.5f, 1f);
            cRT.sizeDelta = new Vector2(0f, 0f);
            var csf = contentGO.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var vlg = contentGO.GetComponent<VerticalLayoutGroup>();
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;

            var logTxtGO = new GameObject("LogText", typeof(RectTransform), typeof(TextMeshProUGUI));
            logTxtGO.transform.SetParent(contentGO.transform, false);
            var lTMP = logTxtGO.GetComponent<TextMeshProUGUI>();
            lTMP.font = medFont;
            lTMP.fontSize = 21f;
            lTMP.lineSpacing = 8f;
            lTMP.color = new Color(0.12f, 0.16f, 0.24f);
            lTMP.text = "";
            lTMP.raycastTarget = false;

            var scrollRect = scrollGO.GetComponent<ScrollRect>();
            scrollRect.content = cRT;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.scrollSensitivity = 35f;

            var (closeBtn, _, _) = CreateUtilityButton(panel.transform, "CloseButton", "ปิด (CLOSE)", 160f, pillSprite, boldFont);
            var cbRT = closeBtn.GetComponent<RectTransform>();
            cbRT.anchorMin = new Vector2(0.5f, 0f);
            cbRT.anchorMax = new Vector2(0.5f, 0f);
            cbRT.pivot = new Vector2(0.5f, 0f);
            cbRT.anchoredPosition = new Vector2(0f, 22f);
            cbRT.sizeDelta = new Vector2(160f, 42f);

            serializedCtrl.FindProperty("logModalRoot").objectReferenceValue = root;
            serializedCtrl.FindProperty("logContentText").objectReferenceValue = lTMP;
            serializedCtrl.FindProperty("logScrollRect").objectReferenceValue = scrollRect;
            serializedCtrl.FindProperty("logCloseButton").objectReferenceValue = closeBtn;
            root.SetActive(false);
        }

        private static void CreateSettingModal(GameObject canvasGO, Sprite boxSprite, Sprite pillSprite, TMP_FontAsset boldFont, TMP_FontAsset medFont, SerializedObject serializedCtrl)
        {
            var root = new GameObject("SettingModalRoot", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(canvasGO.transform, false);
            SetStretch(root.GetComponent<RectTransform>());
            var dimImg = root.GetComponent<Image>();
            dimImg.color = new Color(0.05f, 0.08f, 0.14f, 0.72f);
            dimImg.raycastTarget = true;

            var panel = new GameObject("SettingPanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(root.transform, false);
            var pRT = panel.GetComponent<RectTransform>();
            pRT.anchorMin = new Vector2(0.5f, 0.5f);
            pRT.anchorMax = new Vector2(0.5f, 0.5f);
            pRT.sizeDelta = new Vector2(680f, 380f);
            var pImg = panel.GetComponent<Image>();
            pImg.sprite = boxSprite;
            pImg.type = Image.Type.Sliced;
            pImg.color = Color.white;
            pImg.raycastTarget = true;

            var titleGO = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGO.transform.SetParent(panel.transform, false);
            var tRT = titleGO.GetComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0f, 1f);
            tRT.anchorMax = new Vector2(1f, 1f);
            tRT.pivot = new Vector2(0.5f, 1f);
            tRT.anchoredPosition = new Vector2(0f, -24f);
            tRT.sizeDelta = new Vector2(-60f, 40f);
            var tTMP = titleGO.GetComponent<TextMeshProUGUI>();
            tTMP.font = boldFont;
            tTMP.fontSize = 24f;
            tTMP.alignment = TextAlignmentOptions.Center;
            tTMP.color = new Color(0.14f, 0.22f, 0.39f);
            tTMP.text = "ตั้งค่าข้อความ (Settings)";
            tTMP.raycastTarget = false;

            var (speedSlider, speedValTxt) = CreateSettingSliderRow(panel.transform, "TypingSpeedRow", "ความเร็วตัวอักษร (Typing Speed)", 45f, boldFont, medFont, pillSprite);
            var (autoSlider, autoValTxt) = CreateSettingSliderRow(panel.transform, "AutoDelayRow", "หน่วงเวลา Auto-Play (Auto Delay)", -45f, boldFont, medFont, pillSprite);

            var (closeBtn, _, _) = CreateUtilityButton(panel.transform, "CloseButton", "บันทึก & ปิด", 180f, pillSprite, boldFont);
            var cbRT = closeBtn.GetComponent<RectTransform>();
            cbRT.anchorMin = new Vector2(0.5f, 0f);
            cbRT.anchorMax = new Vector2(0.5f, 0f);
            cbRT.pivot = new Vector2(0.5f, 0f);
            cbRT.anchoredPosition = new Vector2(0f, 28f);
            cbRT.sizeDelta = new Vector2(180f, 44f);

            serializedCtrl.FindProperty("settingModalRoot").objectReferenceValue = root;
            serializedCtrl.FindProperty("typingSpeedSlider").objectReferenceValue = speedSlider;
            serializedCtrl.FindProperty("typingSpeedValueText").objectReferenceValue = speedValTxt;
            serializedCtrl.FindProperty("autoDelaySlider").objectReferenceValue = autoSlider;
            serializedCtrl.FindProperty("autoDelayValueText").objectReferenceValue = autoValTxt;
            serializedCtrl.FindProperty("settingCloseButton").objectReferenceValue = closeBtn;
            root.SetActive(false);
        }

        private static (Slider slider, TextMeshProUGUI valueText) CreateSettingSliderRow(Transform parent, string name, string title, float yOffset, TMP_FontAsset boldFont, TMP_FontAsset medFont, Sprite pillSprite)
        {
            var row = new GameObject(name, typeof(RectTransform));
            row.transform.SetParent(parent, false);
            var rRT = row.GetComponent<RectTransform>();
            rRT.anchorMin = new Vector2(0.5f, 0.5f);
            rRT.anchorMax = new Vector2(0.5f, 0.5f);
            rRT.anchoredPosition = new Vector2(0f, yOffset);
            rRT.sizeDelta = new Vector2(560f, 70f);

            var lblGO = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGO.transform.SetParent(row.transform, false);
            var lRT = lblGO.GetComponent<RectTransform>();
            lRT.anchorMin = new Vector2(0f, 1f);
            lRT.anchorMax = new Vector2(0.7f, 1f);
            lRT.pivot = new Vector2(0f, 1f);
            lRT.anchoredPosition = Vector2.zero;
            lRT.sizeDelta = new Vector2(0f, 28f);
            var lTMP = lblGO.GetComponent<TextMeshProUGUI>();
            lTMP.font = boldFont;
            lTMP.fontSize = 17f;
            lTMP.color = new Color(0.14f, 0.20f, 0.32f);
            lTMP.text = title;
            lTMP.raycastTarget = false;

            var valGO = new GameObject("Value", typeof(RectTransform), typeof(TextMeshProUGUI));
            valGO.transform.SetParent(row.transform, false);
            var vRT = valGO.GetComponent<RectTransform>();
            vRT.anchorMin = new Vector2(0.7f, 1f);
            vRT.anchorMax = new Vector2(1f, 1f);
            vRT.pivot = new Vector2(1f, 1f);
            vRT.anchoredPosition = Vector2.zero;
            vRT.sizeDelta = new Vector2(0f, 28f);
            var vTMP = valGO.GetComponent<TextMeshProUGUI>();
            vTMP.font = medFont;
            vTMP.fontSize = 16f;
            vTMP.alignment = TextAlignmentOptions.Right;
            vTMP.color = new Color(0.20f, 0.35f, 0.55f);
            vTMP.text = "0.028s";
            vTMP.raycastTarget = false;

            var sliderGO = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            sliderGO.transform.SetParent(row.transform, false);
            var sRT = sliderGO.GetComponent<RectTransform>();
            sRT.anchorMin = new Vector2(0f, 0f);
            sRT.anchorMax = new Vector2(1f, 0f);
            sRT.pivot = new Vector2(0.5f, 0f);
            sRT.anchoredPosition = new Vector2(0f, 6f);
            sRT.sizeDelta = new Vector2(0f, 24f);

            var bgGO = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgGO.transform.SetParent(sliderGO.transform, false);
            var bgRT = bgGO.GetComponent<RectTransform>();
            SetStretch(bgRT);
            bgRT.offsetMin = new Vector2(0f, 6f);
            bgRT.offsetMax = new Vector2(0f, -6f);
            var bgImg = bgGO.GetComponent<Image>();
            bgImg.sprite = pillSprite;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = new Color(0.75f, 0.80f, 0.88f, 1f);

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGO.transform, false);
            SetStretch(fillArea.GetComponent<RectTransform>());
            var fillGO = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGO.transform.SetParent(fillArea.transform, false);
            var fRT = fillGO.GetComponent<RectTransform>();
            SetStretch(fRT);
            fRT.offsetMin = new Vector2(0f, 6f);
            fRT.offsetMax = new Vector2(0f, -6f);
            var fImg = fillGO.GetComponent<Image>();
            fImg.sprite = pillSprite;
            fImg.type = Image.Type.Sliced;
            fImg.color = new Color(0.16f, 0.32f, 0.58f, 1f);

            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(sliderGO.transform, false);
            SetStretch(handleArea.GetComponent<RectTransform>());
            var handleGO = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleGO.transform.SetParent(handleArea.transform, false);
            var hRT = handleGO.GetComponent<RectTransform>();
            hRT.sizeDelta = new Vector2(22f, 22f);
            var hImg = handleGO.GetComponent<Image>();
            hImg.sprite = pillSprite;
            hImg.color = new Color(0.14f, 0.22f, 0.39f, 1f);

            var slider = sliderGO.GetComponent<Slider>();
            slider.fillRect = fRT;
            slider.handleRect = hRT;
            slider.targetGraphic = hImg;

            return (slider, vTMP);
        }

        private static void CreateNoticeToast(GameObject canvasGO, Sprite pillSprite, TMP_FontAsset boldFont, SerializedObject serializedCtrl)
        {
            var toastGO = new GameObject("NoticeToast", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            toastGO.transform.SetParent(canvasGO.transform, false);
            var rt = toastGO.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -40f);
            rt.sizeDelta = new Vector2(560f, 44f);

            var cg = toastGO.GetComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;

            var img = toastGO.GetComponent<Image>();
            img.sprite = pillSprite;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.14f, 0.22f, 0.39f, 0.94f);
            img.raycastTarget = false;

            var txtGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGO.transform.SetParent(toastGO.transform, false);
            SetStretch(txtGO.GetComponent<RectTransform>());
            var tmp = txtGO.GetComponent<TextMeshProUGUI>();
            tmp.font = boldFont;
            tmp.fontSize = 17f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.text = "";
            tmp.raycastTarget = false;

            serializedCtrl.FindProperty("noticeToastGroup").objectReferenceValue = cg;
            serializedCtrl.FindProperty("noticeToastText").objectReferenceValue = tmp;
        }

        private static void CreateCodeAccentLabel(Transform parent, string name, Vector2 anchor, Vector2 anchoredPos, TMP_FontAsset font)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(46f, 24f);

            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSize = 15f;
            tmp.alignment = anchor.x > 0.5f ? TextAlignmentOptions.Right : TextAlignmentOptions.Left;
            tmp.color = new Color(0.55f, 0.65f, 0.78f, 0.7f);
            tmp.text = "</>";
            tmp.raycastTarget = false;
        }

        private static void SetStretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
