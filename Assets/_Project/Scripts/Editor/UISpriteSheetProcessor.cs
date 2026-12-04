using UnityEngine;
using UnityEditor;
using System.IO;

namespace CC.Editor
{
    public static class UISpriteSheetProcessor
    {
        public static Texture2D KeyBlackBackground(Texture2D src, float blackThresh = 0.04f, float fade = 0.06f)
        {
            int w = src.width;
            int h = src.height;
            var outTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var srcPixels = src.GetPixels();
            var outPixels = new Color[srcPixels.Length];

            for (int i = 0; i < srcPixels.Length; i++)
            {
                var col = srcPixels[i];
                float br = (col.r + col.g + col.b) / 3f;
                float alpha = Mathf.Clamp01(Mathf.InverseLerp(blackThresh, blackThresh + fade, br));
                if (alpha > 0f && alpha < 1f)
                {
                    float inv = 1f / Mathf.Max(0.1f, alpha);
                    col.r = Mathf.Clamp01(col.r * inv);
                    col.g = Mathf.Clamp01(col.g * inv);
                    col.b = Mathf.Clamp01(col.b * inv);
                }
                col.a = alpha;
                outPixels[i] = col;
            }

            outTex.SetPixels(outPixels);
            outTex.Apply();
            return outTex;
        }

        public static Texture2D Crop(Texture2D src, int startX, int startY, int width, int height)
        {
            int w = Mathf.Clamp(width, 1, src.width - startX);
            int h = Mathf.Clamp(height, 1, src.height - startY);
            var outTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = src.GetPixels(startX, startY, w, h);
            outTex.SetPixels(pixels);
            outTex.Apply();
            return outTex;
        }

        public static RectInt FindBoundingBox(Texture2D tex, int startX, int startY, int w, int h, float threshold = 0.05f)
        {
            int minX = startX + w;
            int maxX = startX;
            int minY = startY + h;
            int maxY = startY;

            for (int y = startY; y < startY + h && y < tex.height; y++)
            {
                for (int x = startX; x < startX + w && x < tex.width; x++)
                {
                    var col = tex.GetPixel(x, y);
                    float br = (col.r + col.g + col.b) / 3f;
                    if (br > threshold)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            if (minX > maxX || minY > maxY)
            {
                return new RectInt(startX, startY, w, h);
            }

            return new RectInt(minX, minY, Mathf.Max(1, maxX - minX + 1), Mathf.Max(1, maxY - minY + 1));
        }

        public static void SliceAndSaveGrid(string sourceImagePath, int rows, int cols, string[] outputPaths, int padding = 12)
        {
            if (!File.Exists(sourceImagePath))
            {
                Debug.LogWarning($"[UISpriteSheetProcessor] Source file not found: {sourceImagePath}");
                return;
            }

            Texture2D src = null;
            Texture2D keyed = null;
            try
            {
                byte[] bytes = File.ReadAllBytes(sourceImagePath);
                src = new Texture2D(2, 2);
                src.LoadImage(bytes);

                keyed = KeyBlackBackground(src);

                int cellW = keyed.width / cols;
                int cellH = keyed.height / rows;

                int index = 0;
                for (int r = rows - 1; r >= 0; r--)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        if (index >= outputPaths.Length) break;
                        string outPath = outputPaths[index++];
                        if (string.IsNullOrEmpty(outPath)) continue;

                        int cellStartX = c * cellW;
                        int cellStartY = r * cellH;

                        var bbox = FindBoundingBox(keyed, cellStartX, cellStartY, cellW, cellH);

                        int px = Mathf.Max(cellStartX, bbox.x - padding);
                        int py = Mathf.Max(cellStartY, bbox.y - padding);
                        int pw = Mathf.Min(cellStartX + cellW - px, bbox.width + padding * 2);
                        int ph = Mathf.Min(cellStartY + cellH - py, bbox.height + padding * 2);

                        Texture2D cropped = null;
                        try
                        {
                            cropped = Crop(keyed, px, py, pw, ph);
                            string dir = Path.GetDirectoryName(outPath);
                            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

                            File.WriteAllBytes(outPath, cropped.EncodeToPNG());
                            Debug.Log($"[UISpriteSheetProcessor] Saved sliced asset: {outPath} ({pw}x{ph})");
                        }
                        finally
                        {
                            if (cropped != null) Object.DestroyImmediate(cropped);
                        }
                    }
                }
            }
            finally
            {
                if (keyed != null) Object.DestroyImmediate(keyed);
                if (src != null) Object.DestroyImmediate(src);
            }

            AssetDatabase.Refresh();
            UIAssetPostprocessor.ReimportAllUISprites();
        }
    }
}
