using System.IO;
using UnityEditor;
using UnityEngine;
using CC.Core;
using CC.Systems.Events;

namespace CC.Editor
{
    public static class SetupDemoEvents
    {
        private const string EVENTS_FOLDER = "Assets/_Project/Resources/Events";

        [MenuItem("Tools/C&C/Create Demo 7-Day Events", false, 30)]
        public static void CreateAllDemoEvents()
        {
            if (!Directory.Exists(EVENTS_FOLDER))
            {
                Directory.CreateDirectory(EVENTS_FOLDER);
            }

            CreateOrUpdateEvent(
                fileName: "Event_Day1_Briefing",
                eventId: "demo_day1_briefing",
                title: "บรีฟวันแรกในห้อง 1 เตียง",
                description: "ตื่นเช้าวันแรกในห้องเช่า 1 เตียง ตกลงกฎร่วมห้องและแบ่งหน้าที่สร้าง Prototype แรก",
                day: 1,
                phase: DayPhase.Morning,
                priority: 95,
                yarnNode: "Event_Day1_Briefing"
            );

            CreateOrUpdateEvent(
                fileName: "Event_Day1_BalconyTalk",
                eventId: "demo_day1_balcony",
                title: "คุยเปิดใจริมระเบียง (22:00 น.)",
                description: "คืนแรกใต้แสงดาว ทั้งคู่เปิดใจคุยถึงเหตุผลที่กล้าทุ่มเทเพื่อเกมในฝัน",
                day: 1,
                phase: DayPhase.Night,
                priority: 96,
                yarnNode: "Event_Day1_BalconyTalk",
                minHour: 22,
                maxHour: 24
            );

            CreateOrUpdateEvent(
                fileName: "Event_Day2_Caretaking",
                eventId: "demo_day2_caretaking",
                title: "เปิดระบบ Caretaking",
                description: "เนวี่วาดจนปวดหลังและตาปรือ ตัวเอกเข้ามาช่วยดูแลและชงเครื่องดื่มให้พัก",
                day: 2,
                phase: DayPhase.Work,
                priority: 90,
                yarnNode: "Event_Day2_Caretaking"
            );

            CreateOrUpdateEvent(
                fileName: "Event_Day3_ComedyService",
                eventId: "demo_day3_comedy_service",
                title: "มื้อดึกสายปั่น & สัญญาณอันตรายระยะประชิด",
                description: "ช่วงค่ำปั่นงานจนลืมกินข้าว เลยต้มบะหมี่กินด้วยกันจนเกิดโมเมนต์ชวนใจเต้น",
                day: 3,
                phase: DayPhase.Evening,
                priority: 95,
                yarnNode: "Event_Day3_ComedyService",
                minHour: 20,
                maxHour: 24,
                anyPhase: true
            );

            CreateOrUpdateEvent(
                fileName: "Event_Day4_Outing",
                eventId: "demo_day4_outing",
                title: "เปิดระบบไปข้างนอก (Outing)",
                description: "อุดอู้ในห้องมา 3 วันติด เนวี่เริ่มหัวตัน ตัวเอกจึงชวนออกไปเปลี่ยนบรรยากาศข้างนอกช่วงเช้า",
                day: 4,
                phase: DayPhase.Morning,
                priority: 95,
                yarnNode: "Event_Day4_Outing"
            );

            CreateOrUpdateEvent(
                fileName: "Event_Day5_ShoulderMassage",
                eventId: "demo_day5_shoulder_massage",
                title: "เซอร์วิสนวดไหล่",
                description: "เนวี่บ่นปวดไหล่ช่วงสาย ตัวเอกอาสานวดไหล่ให้จนบรรยากาศชวนใจเต้น",
                day: 5,
                phase: DayPhase.Morning,
                priority: 95,
                yarnNode: "Event_Day5_ShoulderMassage",
                minHour: 9,
                maxHour: 17,
                anyPhase: true
            );

            CreateOrUpdateEvent(
                fileName: "Event_Day6_NavySecret",
                eventId: "demo_day6_navy_secret",
                title: "เดิมพันครั้งสุดท้าย & ก่อนวันทดสอบระบบ",
                description: "สายเรียกเข้ายามดึกและคำสารภาพของเนวี่ว่าโปรเจกต์ 30 วันนี้คือเดิมพันครั้งสุดท้าย",
                day: 6,
                phase: DayPhase.Night,
                priority: 95,
                yarnNode: "Event_Day6_NavySecret"
            );

            CreateOrUpdateEvent(
                fileName: "Event_Day7_Playtest",
                eventId: "demo_day7_playtest",
                title: "วินาทีชี้ชะตา Prototype แรก (Playtest)",
                description: "ช่วงบ่ายรวมไฟล์โค้ดและอาร์ตเข้าด้วยกัน กด Playtest Prototype แรกของค่ายสำเร็จ!",
                day: 7,
                phase: DayPhase.Work,
                priority: 98,
                yarnNode: "Event_Day7_Playtest"
            );

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("<color=#4ECCA3><b>[Demo Events]</b></color> Created/updated all 7 Demo Day 1-7 EventDefinitionSO assets!");
        }

        private static void CreateOrUpdateEvent(
            string fileName,
            string eventId,
            string title,
            string description,
            int day,
            DayPhase phase,
            int priority,
            string yarnNode,
            int minHour = 0,
            int maxHour = 24,
            bool anyPhase = false)
        {
            string path = $"{EVENTS_FOLDER}/{fileName}.asset";
            var evt = AssetDatabase.LoadAssetAtPath<EventDefinitionSO>(path);
            bool isNew = evt == null;
            if (isNew)
            {
                evt = ScriptableObject.CreateInstance<EventDefinitionSO>();
            }

            evt.eventId = eventId;
            evt.title = title;
            evt.description = description;
            evt.priority = priority;
            evt.isRepeatable = false;
            evt.anyPhase = anyPhase;
            evt.triggerPhase = phase;
            evt.minDay = day;
            evt.maxDay = day;
            evt.minHour = minHour;
            evt.maxHour = maxHour;
            evt.triggerChance = 1f;
            evt.yarnNodeName = yarnNode;

            if (isNew)
            {
                AssetDatabase.CreateAsset(evt, path);
            }
            else
            {
                EditorUtility.SetDirty(evt);
            }
        }
    }
}
