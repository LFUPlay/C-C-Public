namespace CC.Core
{
    /// <summary>
    /// Cross-scene session launch context (replaces UI-coupled static fields on MainMenuController).
    /// Holds pending load slot, newly created protagonist profile, and prologue completion state.
    /// </summary>
    public static class GameSessionContext
    {
        /// <summary>
        /// -1 = Start New Game, 0 = Auto-Save, 1..3 = Manual Save Slots.
        /// </summary>
        public static int PendingLoadSlot { get; set; } = -1;

        public static string PendingPlayerName { get; set; } = "Dev";
        public static PlayerGender PendingPlayerGender { get; set; } = PlayerGender.Male;
        public static string PendingStudioName { get; set; } = "C&C Studio";
        public static bool PrologueCompleted { get; set; } = false;
        public static bool PendingTestMassageMinigame { get; set; } = false;

        public static void PrepareNewGame(string playerName, PlayerGender gender, string studioName)
        {
            PendingLoadSlot = -1;
            PendingPlayerName = string.IsNullOrWhiteSpace(playerName) ? "Dev" : playerName.Trim();
            PendingPlayerGender = gender;
            PendingStudioName = string.IsNullOrWhiteSpace(studioName) ? "C&C Studio" : studioName.Trim();
            PrologueCompleted = false;
            PendingTestMassageMinigame = false;
        }

        public static void PrepareLoadSlot(int slotIndex)
        {
            PendingLoadSlot = slotIndex;
            PendingPlayerName = "Dev";
            PendingPlayerGender = PlayerGender.Male;
            PendingStudioName = "C&C Studio";
            PrologueCompleted = false;
            PendingTestMassageMinigame = false;
        }

        public static void PrepareTestMassageMinigame()
        {
            PendingLoadSlot = -1;
            PendingPlayerName = "Dev";
            PendingPlayerGender = PlayerGender.Male;
            PendingStudioName = "C&C Studio";
            PrologueCompleted = true;
            PendingTestMassageMinigame = true;
        }

        public static bool ConsumePendingTestMassageMinigame()
        {
            bool val = PendingTestMassageMinigame;
            PendingTestMassageMinigame = false;
            return val;
        }

        public static int ConsumePendingLoadSlot()
        {
            int slot = PendingLoadSlot;
            PendingLoadSlot = -1;
            return slot;
        }
    }
}
