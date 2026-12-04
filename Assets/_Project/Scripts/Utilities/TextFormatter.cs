using System;
using System.Text.RegularExpressions;
using UnityEngine;
using CC.Core;
using CC.Systems.SaveLoad;
using CC.Systems.Project;

namespace CC.Utilities
{
    public static class TextFormatter
    {
        private static readonly Regex TimePattern = new Regex(@"(?<!<nobr>)(?<!\d)(\d{1,2}:\d{2})(?!\d)(?!</nobr>)", RegexOptions.Compiled);

        /// <summary>
        /// Wraps HH:MM time tokens in &lt;nobr&gt; tags so TMP never splits "12:00" into "12:\n00".
        /// </summary>
        public static string PreventTimeLineBreak(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            return TimePattern.Replace(text, "<nobr>$1</nobr>");
        }

        /// <summary>
        /// Returns the active protagonist name from SaveManager or GameSessionContext.
        /// </summary>
        public static string GetActivePlayerName()
        {
            var saveMgr = SaveManager.Instance;
            if (saveMgr != null && saveMgr.Profile != null && !string.IsNullOrEmpty(saveMgr.Profile.playerName))
            {
                return saveMgr.Profile.playerName;
            }
            return string.IsNullOrWhiteSpace(GameSessionContext.PendingPlayerName)
                ? "Dev"
                : GameSessionContext.PendingPlayerName;
        }

        /// <summary>
        /// Formats any string by replacing dynamic tags with player profile and game info.
        /// Safely falls back to GameSessionContext in scenes without SaveManager (e.g. Prologue).
        /// </summary>
        public static string Format(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            var saveMgr = SaveManager.Instance;
            var projMgr = ProjectManager.Instance;

            bool hasSavedProfile = saveMgr != null && saveMgr.Profile != null && !string.IsNullOrEmpty(saveMgr.Profile.playerName);
            string playerName = hasSavedProfile ? saveMgr.Profile.playerName : GameSessionContext.PendingPlayerName;
            string studioName = hasSavedProfile ? saveMgr.Profile.studioName : GameSessionContext.PendingStudioName;
            PlayerGender gender = hasSavedProfile ? saveMgr.Profile.playerGender : GameSessionContext.PendingPlayerGender;
            string projectName = projMgr != null ? projMgr.ProjectName : "Indie Dream";

            if (string.IsNullOrWhiteSpace(playerName)) playerName = "Dev";
            if (string.IsNullOrWhiteSpace(studioName)) studioName = "C&C Studio";

            // 1. Identity & Branding Tags
            text = text.Replace("{PlayerName}", playerName)
                       .Replace("{playerName}", playerName)
                       .Replace("{StudioName}", studioName)
                       .Replace("{studioName}", studioName)
                       .Replace("{ProjectName}", projectName)
                       .Replace("{projectName}", projectName);

            // 2. Gender & Pronoun Tags (Strictly Male / Female, Locale-aware)
            bool isFemale = gender == PlayerGender.Female;
            string localeCode = PlayerPrefs.GetString("SelectedLocale", "th");
            bool isThai = string.IsNullOrEmpty(localeCode) || localeCode.StartsWith("th", StringComparison.OrdinalIgnoreCase);

            string politeEnding = isThai ? (isFemale ? "ค่ะ" : "ครับ") : string.Empty;
            text = text.Replace("{ครับ/ค่ะ}", politeEnding);

            string firstPronoun = isThai ? (isFemale ? "ฉัน" : "ผม") : "I";
            text = text.Replace("{ผม/ฉัน}", firstPronoun)
                       .Replace("{ฉัน/ผม}", firstPronoun);

            string siblingTitle = isThai ? (isFemale ? "พี่สาว" : "พี่ชาย") : (isFemale ? "big sis" : "big bro");
            text = text.Replace("{พี่ชาย/พี่สาว}", siblingTitle);

            string pronoun = isThai ? (isFemale ? "เธอ" : "นาย") : "you";
            text = text.Replace("{นาย/เธอ}", pronoun)
                       .Replace("{เธอ/นาย}", pronoun);

            string thirdPronoun = isThai ? (isFemale ? "เธอ" : "เขา") : (isFemale ? "she" : "he");
            text = text.Replace("{เขา/เธอ}", thirdPronoun);

            string youthTitle = isThai ? (isFemale ? "สาว" : "หนุ่ม") : (isFemale ? "girl" : "guy");
            text = text.Replace("{หนุ่ม/สาว}", youthTitle);

            string sexTitle = isThai ? (isFemale ? "หญิง" : "ชาย") : (isFemale ? "Female" : "Male");
            text = text.Replace("{ชาย/หญิง}", sexTitle);

            string adultTitle = isThai ? (isFemale ? "หญิงสาว" : "ชายหนุ่ม") : (isFemale ? "young woman" : "young man");
            text = text.Replace("{ชายหนุ่ม/หญิงสาว}", adultTitle);

            string symbol = isFemale ? "♀" : "♂";
            text = text.Replace("{GenderSymbol}", symbol)
                       .Replace("{GenderTitle}", sexTitle);

            return text;
        }
    }
}
