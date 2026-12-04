using UnityEngine;
using UnityEditor;
using System.IO;

namespace CC.Editor
{
    /// <summary>
    /// Automatically configures TextureImporter settings and 9-slice sprite borders
    /// for UI textures imported into Assets/_Project/Art/UI/.
    /// </summary>
    public class UIAssetPostprocessor : AssetPostprocessor
    {
        private const string UI_ART_PATH = "Assets/_Project/Art/UI";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(UI_ART_PATH)) return;

            var importer = (TextureImporter)assetImporter;
            ConfigureImporter(importer, assetPath);
        }

        private static void ConfigureImporter(TextureImporter importer, string path)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.alphaIsTransparency = true;
            // CompressedHQ preserves crisp UI edges at ~1/4 the memory/build footprint of Uncompressed
            importer.textureCompression = TextureImporterCompression.CompressedHQ;

            if (path.Contains("frame_modal_window"))
            {
                importer.spriteBorder = new Vector4(64, 64, 64, 64);
            }
            else if (path.Contains("frame_dialogue_box"))
            {
                importer.spriteBorder = new Vector4(80, 50, 80, 50);
            }
            else if (path.Contains("frame_dock_bar"))
            {
                importer.spriteBorder = new Vector4(60, 40, 60, 40);
            }
            else if (path.Contains("btn_action_"))
            {
                importer.spriteBorder = new Vector4(120, 25, 100, 25);
            }
            else if (path.Contains("btn_arrow_") || path.Contains("btn_close"))
            {
                importer.spriteBorder = Vector4.zero;
            }
            else if (path.Contains("cyber_card_header_"))
            {
                importer.spriteBorder = new Vector4(100, 30, 100, 30);
            }
            else if (path.Contains("btn_primary"))
            {
                importer.spriteBorder = new Vector4(40, 30, 40, 30);
            }
            else if (path.Contains("/Frames/"))
            {
                importer.spriteBorder = new Vector4(64, 64, 64, 64);
            }
            else if (path.Contains("/Buttons/"))
            {
                importer.spriteBorder = new Vector4(80, 80, 80, 80);
            }
        }

        [MenuItem("C&C/UI/Re-import and Setup All UI Sprites")]
        public static void ReimportAllUISprites()
        {
            if (!Directory.Exists(UI_ART_PATH)) return;

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { UI_ART_PATH });
            int count = 0;
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null)
                {
                    ConfigureImporter(importer, path);
                    EditorUtility.SetDirty(importer);
                    importer.SaveAndReimport();
                    count++;
                }
            }

            Debug.Log($"[UIAssetPostprocessor] Successfully re-imported and configured {count} UI sprites in {UI_ART_PATH}");
        }
    }
}
