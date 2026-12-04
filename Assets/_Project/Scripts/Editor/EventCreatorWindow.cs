using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using CC.Core;
using CC.Systems.Events;
using CC.Systems.Character;
using CC.Systems.Project;
using CC.Systems.Room;

namespace CC.Editor
{
    public class EventCreatorWindow : EditorWindow
    {
        [MenuItem("Tools/C&C/Event Creator & Manager", priority = 10)]
        public static void OpenWindow()
        {
            var window = GetWindow<EventCreatorWindow>("Event Creator");
            window.minSize = new Vector2(880, 640);
            window.Show();
        }

        private const string EventFolder = "Assets/_Project/Resources/Events";

        // Navigation state & Catalogs
        private List<EventDefinitionSO> allEvents = new List<EventDefinitionSO>();
        private List<HeroineOutfitSO> allOutfits = new List<HeroineOutfitSO>();
        private List<RoomDefinitionSO> allRooms = new List<RoomDefinitionSO>();
        private List<ItemDefinitionSO> allItems = new List<ItemDefinitionSO>();

        private string searchFilter = "";
        private DayPhase filterPhase = DayPhase.Morning;
        private bool filterByPhase = false;
        private Vector2 sidebarScrollPos;
        private Vector2 mainScrollPos;

        // Currently selected/editing event
        private EventDefinitionSO selectedEvent;
        private SerializedObject serializedEvent;

        // Foldout states
        private bool showIdentity = true;
        private bool showConditions = true;
        private bool showScript = true;
        private bool showRewards = true;

        private void OnEnable()
        {
            RefreshCatalogs();
        }

        private void RefreshCatalogs()
        {
            // 1. Load Events
            allEvents.Clear();
            var evGuids = AssetDatabase.FindAssets("t:EventDefinitionSO");
            foreach (var guid in evGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var evt = AssetDatabase.LoadAssetAtPath<EventDefinitionSO>(path);
                if (evt != null) allEvents.Add(evt);
            }
            allEvents.Sort((a, b) => string.Compare(a.eventId, b.eventId, StringComparison.OrdinalIgnoreCase));

            // 2. Load Outfits
            allOutfits.Clear();
            var outGuids = AssetDatabase.FindAssets("t:HeroineOutfitSO");
            foreach (var guid in outGuids)
            {
                var o = AssetDatabase.LoadAssetAtPath<HeroineOutfitSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (o != null) allOutfits.Add(o);
            }

            // 3. Load Rooms
            allRooms.Clear();
            var rmGuids = AssetDatabase.FindAssets("t:RoomDefinitionSO");
            foreach (var guid in rmGuids)
            {
                var r = AssetDatabase.LoadAssetAtPath<RoomDefinitionSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (r != null) allRooms.Add(r);
            }

            // 4. Load Items
            allItems.Clear();
            var itGuids = AssetDatabase.FindAssets("t:ItemDefinitionSO");
            foreach (var guid in itGuids)
            {
                var it = AssetDatabase.LoadAssetAtPath<ItemDefinitionSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (it != null) allItems.Add(it);
            }
        }

        private void OnGUI()
        {
            DrawToolbar();

            EditorGUILayout.BeginHorizontal();

            // Left Pane: Event Sidebar / Browser
            DrawSidebar(280);

            // Right Pane: Editor Content
            DrawMainEditor();

            EditorGUILayout.EndHorizontal();
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            if (GUILayout.Button("🔄 Refresh List & Catalogs", EditorStyles.toolbarButton, GUILayout.Width(170)))
            {
                RefreshCatalogs();
                EventManager.Instance?.ReloadAllEvents();
            }

            GUILayout.Space(10);
            GUILayout.Label($"Total Events: {allEvents.Count} | Outfits: {allOutfits.Count} | Items: {allItems.Count}", EditorStyles.miniLabel);

            GUILayout.FlexibleSpace();

            if (GUILayout.Button("📂 Open Events Folder", EditorStyles.toolbarButton, GUILayout.Width(140)))
            {
                if (!Directory.Exists(EventFolder)) Directory.CreateDirectory(EventFolder);
                var obj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(EventFolder);
                Selection.activeObject = obj;
                EditorGUIUtility.PingObject(obj);
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawSidebar(float width)
        {
            EditorGUILayout.BeginVertical(GUI.skin.box, GUILayout.Width(width), GUILayout.ExpandHeight(true));

            // Create New Event Buttons
            GUI.backgroundColor = new Color(0.4f, 0.85f, 0.5f);
            if (GUILayout.Button("➕ สร้าง Event ใหม่", GUILayout.Height(32)))
            {
                CreateNewEventDialog();
            }
            GUI.backgroundColor = Color.white;

            GUILayout.Space(6);

            // Search Filter
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("🔍", GUILayout.Width(20));
            searchFilter = EditorGUILayout.TextField(searchFilter);
            if (GUILayout.Button("✕", GUILayout.Width(20))) searchFilter = "";
            EditorGUILayout.EndHorizontal();

            // Phase Filter
            EditorGUILayout.BeginHorizontal();
            filterByPhase = EditorGUILayout.ToggleLeft("กรองตามช่วงเวลา:", filterByPhase, GUILayout.Width(120));
            if (filterByPhase)
            {
                filterPhase = (DayPhase)EditorGUILayout.EnumPopup(filterPhase);
            }
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.Box("", GUILayout.ExpandWidth(true), GUILayout.Height(1));

            // Scrollable List of Events
            sidebarScrollPos = EditorGUILayout.BeginScrollView(sidebarScrollPos);

            foreach (var evt in allEvents)
            {
                if (evt == null) continue;

                if (!string.IsNullOrEmpty(searchFilter))
                {
                    bool match = (evt.eventId != null && evt.eventId.IndexOf(searchFilter, StringComparison.OrdinalIgnoreCase) >= 0)
                              || (evt.title != null && evt.title.IndexOf(searchFilter, StringComparison.OrdinalIgnoreCase) >= 0);
                    if (!match) continue;
                }

                if (filterByPhase && !evt.anyPhase && evt.triggerPhase != filterPhase)
                {
                    continue;
                }

                bool isSelected = (selectedEvent == evt);
                GUI.backgroundColor = isSelected ? new Color(0.35f, 0.65f, 1f) : Color.white;

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.BeginHorizontal();

                string phaseTag = evt.anyPhase ? "🌟 All" : $"🕒 {evt.triggerPhase}";
                string titleDisplay = string.IsNullOrEmpty(evt.title) ? evt.eventId : evt.title;

                if (GUILayout.Button(new GUIContent(titleDisplay, $"{evt.eventId} ({phaseTag})"), EditorStyles.boldLabel))
                {
                    SelectEvent(evt);
                }

                EditorGUILayout.EndHorizontal();

                EditorGUILayout.BeginHorizontal();
                GUILayout.Label(evt.eventId, EditorStyles.miniLabel);
                GUILayout.FlexibleSpace();
                GUILayout.Label(phaseTag, EditorStyles.miniLabel);
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.EndVertical();
                GUI.backgroundColor = Color.white;
            }

            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void SelectEvent(EventDefinitionSO evt)
        {
            selectedEvent = evt;
            if (selectedEvent != null)
            {
                serializedEvent = new SerializedObject(selectedEvent);
            }
            else
            {
                serializedEvent = null;
            }
            GUI.FocusControl(null);
        }

        private void DrawMainEditor()
        {
            EditorGUILayout.BeginVertical(GUI.skin.box, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));

            if (selectedEvent == null || serializedEvent == null)
            {
                GUILayout.FlexibleSpace();
                EditorGUILayout.BeginHorizontal();
                GUILayout.FlexibleSpace();
                GUILayout.Label("👈 เลือก Event จากแถบด้านซ้าย หรือกด '➕ สร้าง Event ใหม่' เพื่อเริ่มเขียนบท", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                EditorGUILayout.EndHorizontal();
                GUILayout.FlexibleSpace();
                EditorGUILayout.EndVertical();
                return;
            }

            serializedEvent.Update();

            mainScrollPos = EditorGUILayout.BeginScrollView(mainScrollPos);

            // Header Banner
            DrawHeaderBanner();

            GUILayout.Space(8);

            // Preset Template Bar
            DrawPresetTemplateBar();

            GUILayout.Space(8);

            // 1. Identity & Rules
            DrawIdentitySection();

            GUILayout.Space(8);

            // 2. Trigger Conditions (Time, Deadline, Outfits, Rooms, Items, Stats, Flags with Dropdowns!)
            DrawConditionsSection();

            GUILayout.Space(8);

            // 3. Dynamic Dialogue Script (Unrestricted lines + Per-line CG & Emotion & SFX)
            DrawDialogueScriptSection();

            GUILayout.Space(8);

            // 4. Rewards & Outcomes (Up to 10 entries with item dropdowns!)
            DrawRewardsSection();

            GUILayout.Space(12);

            EditorGUILayout.EndScrollView();

            // Bottom Actions Bar
            DrawBottomActions();

            EditorGUILayout.EndVertical();

            if (serializedEvent.hasModifiedProperties)
            {
                serializedEvent.ApplyModifiedProperties();
                EditorUtility.SetDirty(selectedEvent);
            }
        }

        private void DrawHeaderBanner()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            GUILayout.Label("📖", GUILayout.Width(30), GUILayout.Height(30));
            EditorGUILayout.BeginVertical();
            GUILayout.Label(string.IsNullOrEmpty(selectedEvent.title) ? selectedEvent.eventId : selectedEvent.title, EditorStyles.boldLabel);
            GUILayout.Label($"Asset File: {AssetDatabase.GetAssetPath(selectedEvent)}", EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();

            GUILayout.FlexibleSpace();

            // Test Button in Play Mode
            GUI.enabled = Application.isPlaying;
            GUI.backgroundColor = Application.isPlaying ? new Color(0.3f, 0.9f, 0.4f) : Color.gray;
            string playBtnText = Application.isPlaying ? "▶ ทดสอบเล่นทันที (Play Mode)" : "▶ เล่นทดสอบ (ต้องกด Play ก่อน)";
            if (GUILayout.Button(playBtnText, GUILayout.Height(36), GUILayout.Width(220)))
            {
                EventManager.Instance?.ForceTriggerEvent(selectedEvent);
            }
            GUI.backgroundColor = Color.white;
            GUI.enabled = true;

            EditorGUILayout.EndHorizontal();
        }

        private void DrawPresetTemplateBar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            GUILayout.Label("✨ แม่แบบสำเร็จรูป:", EditorStyles.boldLabel, GUILayout.Width(110));

            if (GUILayout.Button("📸 Full CG Cutscene", EditorStyles.miniButton))
            {
                ApplyTemplateFullCG();
            }
            if (GUILayout.Button("☕ Daily Slice-of-Life", EditorStyles.miniButton))
            {
                ApplyTemplateDailyLife();
            }
            if (GUILayout.Button("🏆 Milestone Progress", EditorStyles.miniButton))
            {
                ApplyTemplateMilestone();
            }
            if (GUILayout.Button("💖 Romance / Date", EditorStyles.miniButton))
            {
                ApplyTemplateRomance();
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawIdentitySection()
        {
            showIdentity = EditorGUILayout.Foldout(showIdentity, "🏷️ ข้อมูลพื้นฐาน (Identity & Lifetime)", true, EditorStyles.foldoutHeader);
            if (!showIdentity) return;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.PropertyField(serializedEvent.FindProperty("eventId"), new GUIContent("Event ID (รหัสอ้างอิง)"));
            EditorGUILayout.PropertyField(serializedEvent.FindProperty("title"), new GUIContent("ชื่ออีเวนต์ (Title)"));
            EditorGUILayout.PropertyField(serializedEvent.FindProperty("description"), new GUIContent("คำอธิบายฉาก (Description)"));

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(serializedEvent.FindProperty("priority"), new GUIContent("ลำดับความสำคัญ (Priority 0-100)"));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            var isRepProp = serializedEvent.FindProperty("isRepeatable");
            EditorGUILayout.PropertyField(isRepProp, new GUIContent("เล่นซ้ำได้หรือไม่ (Is Repeatable)"));

            if (isRepProp.boolValue)
            {
                EditorGUILayout.PropertyField(serializedEvent.FindProperty("repeatCooldownDays"), new GUIContent("คูลดาวน์ (วัน)"));
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void DrawConditionsSection()
        {
            showConditions = EditorGUILayout.Foldout(showConditions, "🕒 เงื่อนไขการเกิด (Trigger Conditions จากระบบ Save)", true, EditorStyles.foldoutHeader);
            if (!showConditions) return;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            // 1. Phase & Time
            EditorGUILayout.LabelField("1. ช่วงเวลา & ชั่วโมง (Time & Phase)", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            var anyPhaseProp = serializedEvent.FindProperty("anyPhase");
            EditorGUILayout.PropertyField(anyPhaseProp, new GUIContent("เกิดได้ทุกช่วง (Any Phase)"), GUILayout.Width(180));
            if (!anyPhaseProp.boolValue)
            {
                EditorGUILayout.PropertyField(serializedEvent.FindProperty("triggerPhase"), new GUIContent("ช่วงเวลา"));
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(serializedEvent.FindProperty("minDay"), new GUIContent("วันต่ำสุด (Min Day)"));
            EditorGUILayout.PropertyField(serializedEvent.FindProperty("maxDay"), new GUIContent("วันสูงสุด (Max Day)"));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(serializedEvent.FindProperty("minHour"), new GUIContent("ชั่วโมงเริ่ม (Min Hour, 0=ไม่เช็ค, บ่าย=13)"));
            EditorGUILayout.PropertyField(serializedEvent.FindProperty("maxHour"), new GUIContent("ชั่วโมงสิ้นสุด (Max Hour, 24=ไม่เช็ค)"));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.PropertyField(serializedEvent.FindProperty("minMorningWorkHours"), new GUIContent("ชั่วโมงทำงานช่วงเช้า (Morning Work Hours, เช่น 4 ชม.)"));

            // 2. Deadline Remaining (From SaveData)
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(serializedEvent.FindProperty("minDaysRemaining"), new GUIContent("วันเดดไลน์คงเหลือต่ำสุด"));
            EditorGUILayout.PropertyField(serializedEvent.FindProperty("maxDaysRemaining"), new GUIContent("วันเดดไลน์คงเหลือสูงสุด (เช่น <=5)"));
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(6);

            // 3. Player & Heroine State (Outfits, Rooms, Gender with DROPDOWNS!)
            EditorGUILayout.LabelField("2. สถานะตัวละคร คอสตูม และห้อง (Character, Outfit & Room)", EditorStyles.boldLabel);

            // Outfit Dropdown
            var outfitProp = serializedEvent.FindProperty("requiredOutfit");
            var currentOutfit = outfitProp.objectReferenceValue as HeroineOutfitSO;

            string[] outfitNames = new string[allOutfits.Count + 1];
            outfitNames[0] = "👗 (ไม่จำกัดชุด / ใส่ชุดใดก็ได้)";
            int selectedOutfitIdx = 0;
            for (int i = 0; i < allOutfits.Count; i++)
            {
                outfitNames[i + 1] = $"👗 {allOutfits[i].outfitName} ({allOutfits[i].outfitId})";
                if (currentOutfit == allOutfits[i]) selectedOutfitIdx = i + 1;
            }

            int newOutfitIdx = EditorGUILayout.Popup("ชุดที่เนวี่ต้องใส่ (Outfit)", selectedOutfitIdx, outfitNames);
            if (newOutfitIdx != selectedOutfitIdx)
            {
                outfitProp.objectReferenceValue = newOutfitIdx == 0 ? null : allOutfits[newOutfitIdx - 1];
            }

            // Room Dropdown
            var roomProp = serializedEvent.FindProperty("requiredRoom");
            var currentRoom = roomProp.objectReferenceValue as RoomDefinitionSO;

            string[] roomNames = new string[allRooms.Count + 1];
            roomNames[0] = "🏠 (ไม่จำกัดห้อง / อยู่ห้องใดก็ได้)";
            int selectedRoomIdx = 0;
            for (int i = 0; i < allRooms.Count; i++)
            {
                roomNames[i + 1] = $"🏠 {allRooms[i].roomName} ({allRooms[i].roomId})";
                if (currentRoom == allRooms[i]) selectedRoomIdx = i + 1;
            }

            int newRoomIdx = EditorGUILayout.Popup("ห้องที่ต้องอยู่ (Room)", selectedRoomIdx, roomNames);
            if (newRoomIdx != selectedRoomIdx)
            {
                roomProp.objectReferenceValue = newRoomIdx == 0 ? null : allRooms[newRoomIdx - 1];
            }

            // Player Gender Dropdown
            EditorGUILayout.BeginHorizontal();
            var checkGenderProp = serializedEvent.FindProperty("checkPlayerGender");
            EditorGUILayout.PropertyField(checkGenderProp, new GUIContent("กำหนดเพศคนเล่น"), GUILayout.Width(160));
            if (checkGenderProp.boolValue)
            {
                EditorGUILayout.PropertyField(serializedEvent.FindProperty("requiredPlayerGender"), GUIContent.none);
            }
            else
            {
                GUILayout.Label("👥 (ทุกเพศ / Any Gender)", EditorStyles.miniLabel);
            }
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(6);

            // 4. Required Owned Items (with Item Dropdown!)
            EditorGUILayout.LabelField("3. ไอเทมที่ต้องครอบครองในเซฟ (Required Owned Items):", EditorStyles.boldLabel);
            var itemsProp = serializedEvent.FindProperty("requiredOwnedItems");

            for (int i = 0; i < itemsProp.arraySize; i++)
            {
                var elem = itemsProp.GetArrayElementAtIndex(i);
                var itObj = elem.objectReferenceValue as ItemDefinitionSO;

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                string itName = itObj != null ? $"📦 {itObj.itemName} ({itObj.itemId})" : "[ว่าง / Missing Item]";
                GUILayout.Label(itName, EditorStyles.boldLabel);

                GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);
                if (GUILayout.Button("✕ ลบ", EditorStyles.miniButton, GUILayout.Width(50)))
                {
                    itemsProp.DeleteArrayElementAtIndex(i);
                    GUI.backgroundColor = Color.white;
                    break;
                }
                GUI.backgroundColor = Color.white;
                EditorGUILayout.EndHorizontal();
            }

            // Dropdown to Add an Item
            string[] itemDropdownNames = new string[allItems.Count + 1];
            itemDropdownNames[0] = "➕ [คลิก Dropdown เพื่อเลือกเพิ่มไอเทมที่ต้องมี...]";
            for (int i = 0; i < allItems.Count; i++)
            {
                itemDropdownNames[i + 1] = $"📦 {allItems[i].itemName} ({allItems[i].itemId})";
            }

            int addItIdx = EditorGUILayout.Popup(0, itemDropdownNames);
            if (addItIdx > 0)
            {
                var chosenItem = allItems[addItIdx - 1];
                bool alreadyIn = false;
                for (int i = 0; i < itemsProp.arraySize; i++)
                {
                    if (itemsProp.GetArrayElementAtIndex(i).objectReferenceValue == chosenItem)
                    {
                        alreadyIn = true;
                        break;
                    }
                }
                if (!alreadyIn)
                {
                    itemsProp.arraySize++;
                    itemsProp.GetArrayElementAtIndex(itemsProp.arraySize - 1).objectReferenceValue = chosenItem;
                }
            }

            GUILayout.Space(6);

            // 5. Prerequisite Events (with Event Dropdown!)
            EditorGUILayout.LabelField("4. อีเวนต์ที่ต้องเคยดูก่อน (Prerequisite Events จาก Save seenEventIds):", EditorStyles.boldLabel);
            var prereqsProp = serializedEvent.FindProperty("prerequisiteEvents");

            for (int i = 0; i < prereqsProp.arraySize; i++)
            {
                var elem = prereqsProp.GetArrayElementAtIndex(i);
                var evObj = elem.objectReferenceValue as EventDefinitionSO;

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                string evName = evObj != null ? $"🎬 {evObj.title} ({evObj.eventId})" : "[ว่าง / Missing Event]";
                GUILayout.Label(evName, EditorStyles.boldLabel);

                GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);
                if (GUILayout.Button("✕ ลบ", EditorStyles.miniButton, GUILayout.Width(50)))
                {
                    prereqsProp.DeleteArrayElementAtIndex(i);
                    GUI.backgroundColor = Color.white;
                    break;
                }
                GUI.backgroundColor = Color.white;
                EditorGUILayout.EndHorizontal();
            }

            // Dropdown to Add Prerequisite Event
            var availableEvents = new List<EventDefinitionSO>();
            foreach (var e in allEvents)
            {
                if (e != selectedEvent) availableEvents.Add(e);
            }

            string[] prereqNames = new string[availableEvents.Count + 1];
            prereqNames[0] = "➕ [คลิก Dropdown เพื่อเลือกเพิ่มอีเวนต์ที่ต้องดูก่อน...]";
            for (int i = 0; i < availableEvents.Count; i++)
            {
                prereqNames[i + 1] = $"🎬 {availableEvents[i].title} ({availableEvents[i].eventId})";
            }

            int addEvIdx = EditorGUILayout.Popup(0, prereqNames);
            if (addEvIdx > 0)
            {
                var chosenEv = availableEvents[addEvIdx - 1];
                bool alreadyIn = false;
                for (int i = 0; i < prereqsProp.arraySize; i++)
                {
                    if (prereqsProp.GetArrayElementAtIndex(i).objectReferenceValue == chosenEv)
                    {
                        alreadyIn = true;
                        break;
                    }
                }
                if (!alreadyIn)
                {
                    prereqsProp.arraySize++;
                    prereqsProp.GetArrayElementAtIndex(prereqsProp.arraySize - 1).objectReferenceValue = chosenEv;
                }
            }

            GUILayout.Space(6);

            // 6. Project & Stats
            EditorGUILayout.LabelField("5. ความคืบหน้า & สเตตัส (Project & Stats)", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(serializedEvent.FindProperty("minProjectProgress"), new GUIContent("Progress ต่ำสุด %"));
            EditorGUILayout.PropertyField(serializedEvent.FindProperty("maxProjectProgress"), new GUIContent("Progress สูงสุด %"));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(serializedEvent.FindProperty("minAffection"), new GUIContent("ความชอบขั้นต่ำ (Affection)"));
            EditorGUILayout.PropertyField(serializedEvent.FindProperty("minTrust"), new GUIContent("ความไว้ใจขั้นต่ำ (Trust)"));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(serializedEvent.FindProperty("minPlayerFatigue"), new GUIContent("ความเหนื่อยคนเล่นต่ำสุด"));
            EditorGUILayout.PropertyField(serializedEvent.FindProperty("maxPlayerFatigue"), new GUIContent("ความเหนื่อยคนเล่นสูงสุด"));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(serializedEvent.FindProperty("minHeroineFatigue"), new GUIContent("ความเหนื่อยเนวี่ต่ำสุด"));
            EditorGUILayout.PropertyField(serializedEvent.FindProperty("maxHeroineFatigue"), new GUIContent("ความเหนื่อยเนวี่สูงสุด"));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(serializedEvent.FindProperty("minMoney"), new GUIContent("เงินขั้นต่ำ"));
            EditorGUILayout.PropertyField(serializedEvent.FindProperty("triggerChance"), new GUIContent("โอกาสเกิด (0.0 - 1.0, 1.0=100%)"));
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(6);

            // 7. Story Flags Condition (with quick preset buttons!)
            EditorGUILayout.LabelField("6. ธงเหตุการณ์ (Story Flags Condition ในเซฟ):", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("ธงยอดฮิต:", GUILayout.Width(75));
            if (GUILayout.Button("+ ทำงานเช้า 4 ชม.", EditorStyles.miniButton))
            {
                AddFlagConditionQuick("morning_work_hours", FlagCompareType.GreaterThanOrEqual, 4);
            }
            if (GUILayout.Button("+ สกิลโค้ด Lv.2+", EditorStyles.miniButton))
            {
                AddFlagConditionQuick("coding_skill_level", FlagCompareType.GreaterThanOrEqual, 2);
            }
            if (GUILayout.Button("+ เคยดูกาแฟ", EditorStyles.miniButton))
            {
                AddFlagConditionQuick("seen_flushed_cg", FlagCompareType.Equal, 1);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.PropertyField(serializedEvent.FindProperty("flagConditions"), new GUIContent("รายการเงื่อนไข Story Flags"), true);

            EditorGUILayout.EndVertical();
        }

        private void AddFlagConditionQuick(string key, FlagCompareType comp, int val)
        {
            var flagsProp = serializedEvent.FindProperty("flagConditions");
            flagsProp.arraySize++;
            var newElem = flagsProp.GetArrayElementAtIndex(flagsProp.arraySize - 1);
            newElem.FindPropertyRelative("flagKey").stringValue = key;
            newElem.FindPropertyRelative("comparison").enumValueIndex = (int)comp;
            newElem.FindPropertyRelative("expectedValue").intValue = val;
        }

        private void DrawDialogueScriptSection()
        {
            var yarnNodeProp = serializedEvent.FindProperty("yarnNodeName");

            showScript = EditorGUILayout.Foldout(showScript, "🎬 บทสนทนา Yarn & ภาพประกอบ (Yarn Narrative & CG)", true, EditorStyles.foldoutHeader);
            if (!showScript) return;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.PropertyField(yarnNodeProp, new GUIContent("ชื่อ Yarn Node (Yarn Node Name)"));
            EditorGUILayout.HelpBox("กำหนดชื่อ Node ในไฟล์ .yarn ภายใต้ CC_Narrative.yarnproject เช่น Event_Day1_Briefing", MessageType.Info);

            GUILayout.Space(4);

            // Default Fallback Illustration
            EditorGUILayout.BeginHorizontal();
            var defaultIllustrationProp = serializedEvent.FindProperty("eventIllustration");
            EditorGUILayout.PropertyField(defaultIllustrationProp, new GUIContent("ภาพ CG หลักเริ่มต้น (Default CG)"));
            if (defaultIllustrationProp.objectReferenceValue != null)
            {
                var sprite = (Sprite)defaultIllustrationProp.objectReferenceValue;
                if (sprite != null && sprite.texture != null)
                {
                    GUILayout.Label(new GUIContent(sprite.texture), GUILayout.Width(45), GUILayout.Height(45));
                }
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void DrawRewardsSection()
        {
            var rewardsProp = serializedEvent.FindProperty("eventRewards");
            int count = rewardsProp.arraySize;

            showRewards = EditorGUILayout.Foldout(showRewards, $"🎁 ของรางวัล & ผลลัพธ์หลังดูจบ (Rewards & Outcomes: {count}/10)", true, EditorStyles.foldoutHeader);
            if (!showRewards) return;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            for (int i = 0; i < rewardsProp.arraySize; i++)
            {
                var rElem = rewardsProp.GetArrayElementAtIndex(i);
                var typeProp = rElem.FindPropertyRelative("rewardType");
                var statProp = rElem.FindPropertyRelative("targetStat");
                var amountProp = rElem.FindPropertyRelative("statAmount");
                var itemProp = rElem.FindPropertyRelative("targetItem");
                var keyProp = rElem.FindPropertyRelative("flagKey");
                var valProp = rElem.FindPropertyRelative("flagValue");

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label($"#{i + 1}", EditorStyles.boldLabel, GUILayout.Width(25));
                EditorGUILayout.PropertyField(typeProp, GUIContent.none, GUILayout.Width(130));

                var rType = (EventRewardType)typeProp.enumValueIndex;
                switch (rType)
                {
                    case EventRewardType.Stat:
                        EditorGUILayout.PropertyField(statProp, GUIContent.none, GUILayout.Width(130));
                        EditorGUILayout.PropertyField(amountProp, GUIContent.none, GUILayout.Width(90));
                        GUILayout.Label("แต้ม", GUILayout.Width(30));
                        break;

                    case EventRewardType.ProjectProgress:
                        EditorGUILayout.PropertyField(amountProp, GUIContent.none, GUILayout.Width(90));
                        GUILayout.Label("% Progress", GUILayout.Width(80));
                        break;

                    case EventRewardType.GrantItem:
                        // Item Dropdown Picker!
                        var currentIt = itemProp.objectReferenceValue as ItemDefinitionSO;
                        string[] itOptions = new string[allItems.Count + 1];
                        itOptions[0] = "(เลือกไอเทมที่จะมอบให้...)";
                        int curItIdx = 0;
                        for (int k = 0; k < allItems.Count; k++)
                        {
                            itOptions[k + 1] = $"🎁 {allItems[k].itemName} ({allItems[k].itemId})";
                            if (currentIt == allItems[k]) curItIdx = k + 1;
                        }
                        int chosenIt = EditorGUILayout.Popup(curItIdx, itOptions);
                        if (chosenIt != curItIdx)
                        {
                            itemProp.objectReferenceValue = chosenIt == 0 ? null : allItems[chosenIt - 1];
                        }
                        break;

                    case EventRewardType.StoryFlag:
                        EditorGUILayout.PropertyField(keyProp, GUIContent.none, GUILayout.Width(150));
                        GUILayout.Label("=", GUILayout.Width(15));
                        EditorGUILayout.PropertyField(valProp, GUIContent.none, GUILayout.Width(60));
                        break;
                }

                GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);
                if (GUILayout.Button("✕", EditorStyles.miniButton, GUILayout.Width(25)))
                {
                    rewardsProp.DeleteArrayElementAtIndex(i);
                    GUI.backgroundColor = Color.white;
                    break;
                }
                GUI.backgroundColor = Color.white;

                EditorGUILayout.EndHorizontal();
            }

            if (rewardsProp.arraySize < 10)
            {
                GUI.backgroundColor = new Color(0.5f, 0.9f, 0.5f);
                if (GUILayout.Button("➕ เพิ่มของรางวัล/ผลลัพธ์ (Add Reward)", GUILayout.Height(24)))
                {
                    rewardsProp.arraySize++;
                    var newR = rewardsProp.GetArrayElementAtIndex(rewardsProp.arraySize - 1);
                    newR.FindPropertyRelative("rewardType").enumValueIndex = (int)EventRewardType.Stat;
                    newR.FindPropertyRelative("targetStat").enumValueIndex = (int)StatType.Affection;
                    newR.FindPropertyRelative("statAmount").floatValue = 10f;
                    newR.FindPropertyRelative("targetItem").objectReferenceValue = null;
                    newR.FindPropertyRelative("flagKey").stringValue = "";
                    newR.FindPropertyRelative("flagValue").intValue = 1;
                }
                GUI.backgroundColor = Color.white;
            }
            else
            {
                EditorGUILayout.HelpBox("ครบจำนวนสูงสุด 10 รายการแล้ว", MessageType.Info);
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawBottomActions()
        {
            EditorGUILayout.BeginHorizontal();

            GUI.backgroundColor = new Color(0.4f, 0.85f, 0.5f);
            if (GUILayout.Button("💾 บันทึก Event (Save Changes)", GUILayout.Height(34)))
            {
                serializedEvent.ApplyModifiedProperties();
                EditorUtility.SetDirty(selectedEvent);
                AssetDatabase.SaveAssets();
                EventManager.Instance?.ReloadAllEvents();
                ShowNotification(new GUIContent("✅ บันทึก Event เรียบร้อยแล้ว!"));
            }
            GUI.backgroundColor = Color.white;

            GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);
            if (GUILayout.Button("🗑️ ลบ Event นี้", GUILayout.Height(34), GUILayout.Width(120)))
            {
                if (EditorUtility.DisplayDialog("ยืนยันการลบ Event", $"คุณแน่ใจหรือไม่ที่จะลบ {selectedEvent.eventId} ({selectedEvent.title})?", "ลบถาวร", "ยกเลิก"))
                {
                    string path = AssetDatabase.GetAssetPath(selectedEvent);
                    AssetDatabase.DeleteAsset(path);
                    RefreshCatalogs();
                    SelectEvent(allEvents.Count > 0 ? allEvents[0] : null);
                    EventManager.Instance?.ReloadAllEvents();
                }
            }
            GUI.backgroundColor = Color.white;

            EditorGUILayout.EndHorizontal();
        }

        private void CreateNewEventDialog()
        {
            if (!Directory.Exists(EventFolder)) Directory.CreateDirectory(EventFolder);

            string defaultId = $"event_new_{DateTime.Now:yyyyMMdd_HHmm}";
            string path = EditorUtility.SaveFilePanelInProject("สร้าง Event ใหม่", defaultId, "asset", "เลือกที่บันทึกไฟล์ Event", EventFolder);
            if (string.IsNullOrEmpty(path)) return;

            var newEvt = CreateInstance<EventDefinitionSO>();
            string fileName = Path.GetFileNameWithoutExtension(path);
            newEvt.eventId = fileName;
            newEvt.title = "เหตุการณ์ใหม่";
            newEvt.description = "คำอธิบายเหตุการณ์...";
            newEvt.priority = 50;
            newEvt.isRepeatable = false;
            newEvt.repeatCooldownDays = 1;
            newEvt.triggerPhase = DayPhase.Work;
            newEvt.minHour = 13;
            newEvt.maxHour = 18;

            newEvt.yarnNodeName = $"Event_{fileName}";

            AssetDatabase.CreateAsset(newEvt, path);
            AssetDatabase.SaveAssets();

            RefreshCatalogs();
            SelectEvent(newEvt);
            EventManager.Instance?.ReloadAllEvents();
        }

        #region Templates
        private void ApplyTemplateFullCG()
        {
            serializedEvent.FindProperty("priority").intValue = 80;
            serializedEvent.FindProperty("isRepeatable").boolValue = false;
            serializedEvent.FindProperty("triggerPhase").enumValueIndex = (int)DayPhase.Work;
            serializedEvent.FindProperty("minHour").intValue = 13;
            serializedEvent.FindProperty("maxHour").intValue = 18;
            serializedEvent.FindProperty("minMorningWorkHours").intValue = 4;
            serializedEvent.ApplyModifiedProperties();
            ShowNotification(new GUIContent("✨ นำแม่แบบ Full CG Cutscene มาใช้แล้ว"));
        }

        private void ApplyTemplateDailyLife()
        {
            serializedEvent.FindProperty("priority").intValue = 20;
            serializedEvent.FindProperty("isRepeatable").boolValue = true;
            serializedEvent.FindProperty("repeatCooldownDays").intValue = 2;
            serializedEvent.FindProperty("anyPhase").boolValue = true;
            serializedEvent.FindProperty("triggerChance").floatValue = 0.5f;
            serializedEvent.ApplyModifiedProperties();
            ShowNotification(new GUIContent("✨ นำแม่แบบ Daily Slice-of-Life มาใช้แล้ว"));
        }

        private void ApplyTemplateMilestone()
        {
            serializedEvent.FindProperty("priority").intValue = 90;
            serializedEvent.FindProperty("isRepeatable").boolValue = false;
            serializedEvent.FindProperty("minProjectProgress").floatValue = 50f;
            serializedEvent.ApplyModifiedProperties();
            ShowNotification(new GUIContent("✨ นำแม่แบบ Milestone มาใช้แล้ว"));
        }

        private void ApplyTemplateRomance()
        {
            serializedEvent.FindProperty("priority").intValue = 70;
            serializedEvent.FindProperty("isRepeatable").boolValue = false;
            serializedEvent.FindProperty("triggerPhase").enumValueIndex = (int)DayPhase.Evening;
            serializedEvent.FindProperty("minAffection").floatValue = 60f;
            serializedEvent.ApplyModifiedProperties();
            ShowNotification(new GUIContent("✨ นำแม่แบบ Romance/Date มาใช้แล้ว"));
        }
        #endregion
    }
}
