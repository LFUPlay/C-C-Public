using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

namespace CC.Editor
{
    /// <summary>
    /// Editor utility to fix Thai floating vowels (สระลอย) by enabling OpenType
    /// Mark-to-Base (mark) and Mark-to-Mark (mkmk) font features on TMP_Settings
    /// and all TextMeshProUGUI components across project scenes.
    /// </summary>
    public static class ThaiTextFixTool
    {
        private static readonly uint[] RequiredFeatures =
        {
            0x6B65726E, // 'kern'
            0x6D61726B, // 'mark'
            0x6D6B6D6B  // 'mkmk'
        };

        [MenuItem("C&C/Tools/Fix Thai Vowels (Enable Mark & Mkmk)")]
        public static void FixAllScenesAndSettings()
        {
            int updatedSettings = EnableFeaturesOnTMPSettings();
            int updatedTexts = EnableFeaturesInAllScenes();

            AssetDatabase.SaveAssets();
            Debug.Log($"<color=#4ECCA3><b>[ThaiTextFixTool]</b></color> Done! TMP_Settings updated: {updatedSettings}, TMP_Text components updated across scenes: {updatedTexts}.");
        }

        public static int EnableFeaturesOnTMPSettings()
        {
            var settings = TMP_Settings.instance;
            if (settings == null) return 0;

            var so = new SerializedObject(settings);
            var prop = so.FindProperty("m_ActiveFontFeatures");
            if (prop == null || !prop.isArray) return 0;

            bool changed = EnsureRequiredFeatureTags(prop);
            if (changed)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(settings);
                return 1;
            }
            return 0;
        }

        private static int EnableFeaturesInAllScenes()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return 0;

            string originalScenePath = SceneManager.GetActiveScene().path;
            string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/_Project/Scenes" });
            int totalUpdated = 0;

            foreach (string guid in sceneGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path)) continue;

                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                bool sceneDirty = false;

                var texts = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var tmp in texts)
                {
                    if (tmp == null) continue;
                    var so = new SerializedObject(tmp);
                    var prop = so.FindProperty("m_ActiveFontFeatures");
                    if (prop != null && prop.isArray && EnsureRequiredFeatureTags(prop))
                    {
                        so.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(tmp);
                        totalUpdated++;
                        sceneDirty = true;
                    }
                }

                if (sceneDirty)
                {
                    EditorSceneManager.SaveScene(scene);
                }
            }

            if (!string.IsNullOrEmpty(originalScenePath))
            {
                EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
            }

            return totalUpdated;
        }

        private static bool EnsureRequiredFeatureTags(SerializedProperty arrayProp)
        {
            var existing = new HashSet<uint>();
            for (int i = 0; i < arrayProp.arraySize; i++)
            {
                existing.Add((uint)arrayProp.GetArrayElementAtIndex(i).longValue);
            }

            bool changed = false;
            foreach (var tag in RequiredFeatures)
            {
                uint val = (uint)tag;
                if (!existing.Contains(val))
                {
                    int idx = arrayProp.arraySize;
                    arrayProp.InsertArrayElementAtIndex(idx);
                    arrayProp.GetArrayElementAtIndex(idx).longValue = val;
                    existing.Add(val);
                    changed = true;
                }
            }

            return changed;
        }
    }
}
