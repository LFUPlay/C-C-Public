using System.IO;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using Yarn.Unity;
using Yarn.Unity.UnityLocalization;

namespace CC.Editor
{
    /// <summary>
    /// One-click / automated setup for Unity Localization + Yarn Spinner 3:
    /// - Creates LocalizationSettings, Thai (th) & English (en) Locales
    /// - Creates CC_Dialogue StringTableCollection
    /// - Links CC_Narrative.yarnproject to Unity Localization
    /// - Switches DialogueRunners in Prologue & Gameplay scenes to UnityLocalisedLineProvider
    /// </summary>
    public static class LocalizationSetupTool
    {
        private const string LocRoot = "Assets/_Project/Localization";
        private const string LocalesDir = LocRoot + "/Locales";
        private const string TablesDir = LocRoot + "/Tables";
        private const string SettingsPath = LocRoot + "/LocalizationSettings.asset";
        private const string YarnProjectPath = "Assets/_Project/Narrative/CC_Narrative.yarnproject";

        [MenuItem("C&C/Tools/Setup Unity Localization & Yarn")]
        public static void SetupAll()
        {
            Directory.CreateDirectory(LocRoot);
            Directory.CreateDirectory(LocalesDir);
            Directory.CreateDirectory(TablesDir);

            // 1. LocalizationSettings
            var settings = LocalizationEditorSettings.ActiveLocalizationSettings;
            if (settings == null)
            {
                settings = AssetDatabase.LoadAssetAtPath<LocalizationSettings>(SettingsPath);
                if (settings == null)
                {
                    settings = ScriptableObject.CreateInstance<LocalizationSettings>();
                    AssetDatabase.CreateAsset(settings, SettingsPath);
                }
                LocalizationEditorSettings.ActiveLocalizationSettings = settings;
            }

            // 2. Locales (th default, en secondary)
            var thLocale = EnsureLocale(settings, new LocaleIdentifier("th"), "Thai (th)");
            EnsureLocale(settings, new LocaleIdentifier("en"), "English (en)");

            if (thLocale != null)
            {
                LocalizationSettings.ProjectLocale = thLocale;
                EditorUtility.SetDirty(settings);
            }

            // 3. StringTableCollection for Yarn
            var tableCollection = LocalizationEditorSettings.GetStringTableCollection("CC_Dialogue");
            if (tableCollection == null)
            {
                tableCollection = LocalizationEditorSettings.CreateStringTableCollection("CC_Dialogue", TablesDir);
            }

            AssetDatabase.SaveAssets();

            // 4. Link CC_Narrative.yarnproject
            var importer = AssetImporter.GetAtPath(YarnProjectPath) as Yarn.Unity.Editor.YarnProjectImporter;
            if (importer != null && tableCollection != null)
            {
                string tableGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(tableCollection));
                var so = new SerializedObject(importer);
                var useLocProp = so.FindProperty(nameof(Yarn.Unity.Editor.YarnProjectImporter.UseUnityLocalisationSystem));
                var guidProp = so.FindProperty(nameof(Yarn.Unity.Editor.YarnProjectImporter.unityLocalisationStringTableCollectionGUID));
                if (useLocProp != null) useLocProp.boolValue = true;
                if (guidProp != null) guidProp.stringValue = tableGuid;
                so.ApplyModifiedPropertiesWithoutUndo();
                importer.SaveAndReimport();
            }

            // 5. Switch DialogueRunners in scenes to UnityLocalisedLineProvider
            int updatedRunners = SwitchSceneLineProviders(tableCollection);

            AssetDatabase.SaveAssets();
            Debug.Log($"<color=#4ECCA3><b>[LocalizationSetupTool]</b></color> Setup complete! Locales: th, en | Table: CC_Dialogue | DialogueRunners updated: {updatedRunners}");
        }

        private static Locale EnsureLocale(LocalizationSettings settings, LocaleIdentifier id, string assetName)
        {
            var existing = LocalizationEditorSettings.GetLocale(id);
            if (existing != null) return existing;

            var locale = Locale.CreateLocale(id);
            string path = $"{LocalesDir}/{assetName}.asset";
            AssetDatabase.CreateAsset(locale, path);
            LocalizationEditorSettings.AddLocale(locale, false);
            EditorUtility.SetDirty(settings);
            return locale;
        }

        private static int SwitchSceneLineProviders(StringTableCollection tableCollection)
        {
            if (tableCollection == null) return 0;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return 0;

            string originalScene = SceneManager.GetActiveScene().path;
            string[] scenePaths =
            {
                "Assets/_Project/Scenes/Prologue.unity",
                "Assets/_Project/Scenes/Gameplay.unity"
            };

            int count = 0;
            foreach (string path in scenePaths)
            {
                if (!File.Exists(path)) continue;
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                bool dirty = false;

                var runners = Object.FindObjectsByType<DialogueRunner>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var runner in runners)
                {
                    if (runner == null) continue;
                    var go = runner.gameObject;

                    var oldBuiltin = go.GetComponent<BuiltinLocalisedLineProvider>();
                    if (oldBuiltin != null)
                    {
                        Object.DestroyImmediate(oldBuiltin);
                        dirty = true;
                    }

                    var unityProvider = go.GetComponent<UnityLocalisedLineProvider>();
                    if (unityProvider == null)
                    {
                        unityProvider = go.AddComponent<UnityLocalisedLineProvider>();
                        dirty = true;
                    }

                    var spProvider = new SerializedObject(unityProvider);
                    var refProp = spProvider.FindProperty("stringsTable.m_TableReference.m_TableCollectionName");
                    string sharedGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(tableCollection.SharedData));
                    string targetRef = !string.IsNullOrEmpty(sharedGuid) ? $"GUID:{sharedGuid}" : tableCollection.TableCollectionName;
                    if (refProp != null && refProp.stringValue != targetRef)
                    {
                        refProp.stringValue = targetRef;
                        spProvider.ApplyModifiedPropertiesWithoutUndo();
                        dirty = true;
                    }

                    var spRunner = new SerializedObject(runner);
                    var lpProp = spRunner.FindProperty("lineProvider");
                    if (lpProp != null && lpProp.objectReferenceValue != unityProvider)
                    {
                        lpProp.objectReferenceValue = unityProvider;
                        spRunner.ApplyModifiedPropertiesWithoutUndo();
                        dirty = true;
                    }

                    EditorUtility.SetDirty(go);
                    count++;
                }

                if (dirty)
                {
                    EditorSceneManager.SaveScene(scene);
                }
            }

            if (!string.IsNullOrEmpty(originalScene))
            {
                EditorSceneManager.OpenScene(originalScene, OpenSceneMode.Single);
            }

            return count;
        }
    }
}
