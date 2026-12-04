using System.Collections.Generic;
using UnityEngine;

namespace CC.Core
{
    /// <summary>
    /// Unified asset loader that uses Resources.LoadAll identically in Editor and Standalone Builds.
    /// Prevents Editor-only AssetDatabase discovery from hiding missing Resources placement before build.
    /// </summary>
    public static class ResourceDatabase
    {
        public static List<T> LoadAll<T>(string resourcesSubfolder) where T : Object
        {
            var result = new List<T>();
            if (string.IsNullOrEmpty(resourcesSubfolder)) return result;

            var loaded = Resources.LoadAll<T>(resourcesSubfolder);
            if (loaded != null && loaded.Length > 0)
            {
                for (int i = 0; i < loaded.Length; i++)
                {
                    if (loaded[i] != null && !result.Contains(loaded[i]))
                    {
                        result.Add(loaded[i]);
                    }
                }
            }

#if UNITY_EDITOR
            // Warn in Editor if any active asset of type T sits outside Resources/<subfolder> (ignoring _Archive~)
            string typeName = typeof(T).Name;
            var guids = UnityEditor.AssetDatabase.FindAssets($"t:{typeName}");
            string expectedMarker = $"/Resources/{resourcesSubfolder}/";
            foreach (var guid in guids)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path) || path.Contains("_Archive~")) continue;
                if (!path.Contains(expectedMarker))
                {
                    Debug.LogWarning($"[ResourceDatabase] Asset '{path}' is outside 'Resources/{resourcesSubfolder}/' and will NOT be loaded in builds!");
                }
            }
#endif

            return result;
        }
    }
}
