namespace CC.Core
{
    public enum DayPhase
    {
        Morning = 0,    // Planning & Task Assignment
        Work = 1,       // Task Execution & Progress Calculation
        Evening = 2,    // Housework, Caretaking & Shop
        Night = 3       // Intimacy, Conversation & Rest
    }

    public enum TaskTarget
    {
        Dev = 0,
        Artist = 1,
        Both = 2
    }

    public enum TaskCategory
    {
        MainProject = 0,
        Freelance = 1,
        Housework = 2,
        Rest = 3,
        Caretaking = 4
    }

    public enum StatType
    {
        Money,
        PlayerFatigue,
        HeroineFatigue,
        Affection,
        Trust,
        HouseworkSkill,
        ProjectProgress
    }

    public enum ClumsySeverity
    {
        Minor,
        Moderate,
        Major
    }

    public enum PlayerGender
    {
        Male = 0,
        Female = 1
    }

    public enum HourlyActionType
    {
        DevelopGame,    // พัฒนาเกมหลัก (+Progress, +Fatigue)
        Freelance,      // รับงานฟรีแลนซ์ด่วน (+Money, +Fatigue)
        RestAndTea,     // พักผ่อน / ชงชาร้อน (-Fatigue ทั้งคู่)
        Chat,           // พูดคุยสร้างความไว้ใจ (+Trust, Dialogue)
        Skinship,       // ลูบหัว / สกินชิพ (+Affection, Heart Reaction)
        SpecialNight,   // สกินชิพแนบชิดยามค่ำคืน (Tier-based intimate event)
        Sleep           // เข้านอนพักผ่อนข้ามวัน (Sleep transition)
    }
}
