using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using Yarn.Unity;
using CC.UI;
using PhEngine.ThaiTextCare;
using PhEngine.ThaiTextCare.Editor;

namespace CC.Editor
{
    public static class SetupCreatorOSUI
    {
        private const string ASSET_FOLDER = "Assets/_Project/Art/UI/CreatorOS";

        [MenuItem("Tools/C&C/Generate Creator OS Sprites & Apply UI", false, 10)]
        public static void GenerateAndApply()
        {
            GenerateAllSprites();
            AssetDatabase.Refresh();
            ConfigureSpriteImporters();
            AssetDatabase.Refresh();

            ApplyToActiveScene();
            Debug.Log("<color=#4ECCA3><b>[CreatorOS UI]</b></color> 🎉 Successfully generated and applied Creator OS UI style!");
        }

        #region 1. Procedural Texture Generation
        public static void GenerateAllSprites()
        {
            if (!Directory.Exists(ASSET_FOLDER))
            {
                Directory.CreateDirectory(ASSET_FOLDER);
            }

            File.WriteAllBytes(Path.Combine(ASSET_FOLDER, "creator_os_window_frame.png"), GenerateWindowFrame(512, 512, 36).EncodeToPNG());
            File.WriteAllBytes(Path.Combine(ASSET_FOLDER, "creator_card_button.png"), GenerateCardButton(512, 140, 20).EncodeToPNG());
            File.WriteAllBytes(Path.Combine(ASSET_FOLDER, "creator_capsule_pill.png"), GenerateCapsulePill(256, 80).EncodeToPNG());
            File.WriteAllBytes(Path.Combine(ASSET_FOLDER, "creator_candy_dots.png"), GenerateCandyDots(120, 36).EncodeToPNG());
            File.WriteAllBytes(Path.Combine(ASSET_FOLDER, "creator_arrow_left.png"), GenerateStepperArrow(72, 48, false).EncodeToPNG());
            File.WriteAllBytes(Path.Combine(ASSET_FOLDER, "creator_arrow_right.png"), GenerateStepperArrow(72, 48, true).EncodeToPNG());
            File.WriteAllBytes(Path.Combine(ASSET_FOLDER, "creator_code_block.png"), GenerateCodeBlockTexture(256, 64, 14).EncodeToPNG());
            File.WriteAllBytes(Path.Combine(ASSET_FOLDER, "creator_polaroid_card.png"), GeneratePolaroidCard(512, 640, 16).EncodeToPNG());
            File.WriteAllBytes(Path.Combine(ASSET_FOLDER, "stamp_day_complete.png"), GenerateRubberStamp(256).EncodeToPNG());
            File.WriteAllBytes(Path.Combine(ASSET_FOLDER, "choice_pill_bg.png"), GenerateChoicePill(512, 70, 20).EncodeToPNG());
            File.WriteAllBytes(Path.Combine(ASSET_FOLDER, "deco_postit_note.png"), GeneratePostitNote(180, 180).EncodeToPNG());
            File.WriteAllBytes(Path.Combine(ASSET_FOLDER, "deco_sticker_cat.png"), GenerateStickerCat(160, 160).EncodeToPNG());
            File.WriteAllBytes(Path.Combine(ASSET_FOLDER, "deco_sticker_brush.png"), GenerateStickerBrush(140, 160).EncodeToPNG());
            File.WriteAllBytes(Path.Combine(ASSET_FOLDER, "deco_sticker_sparkle_heart.png"), GenerateStickerHeart(140, 140).EncodeToPNG());
            File.WriteAllBytes(Path.Combine(ASSET_FOLDER, "gauge_capsule_bg.png"), GenerateCapsulePill(256, 48, new Color(0.10f, 0.12f, 0.18f, 0.80f), new Color(1f, 1f, 1f, 0.20f)).EncodeToPNG());
            File.WriteAllBytes(Path.Combine(ASSET_FOLDER, "gauge_capsule_fill.png"), GenerateCapsulePill(256, 48, Color.white, Color.clear).EncodeToPNG());
        }

        private static Texture2D GenerateWindowFrame(int width, int height, int radius)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var clear = new Color(0, 0, 0, 0);
            var fillColor = new Color(0.12f, 0.14f, 0.20f, 0.90f);
            var borderColor = new Color(1f, 1f, 1f, 0.30f);
            var titleBarBg = new Color(0.18f, 0.21f, 0.30f, 0.96f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float d = DistToRoundedRect(x, y, 0, 0, width, height, radius);
                    if (d > 0.5f)
                    {
                        tex.SetPixel(x, y, clear);
                    }
                    else if (d > -1.5f)
                    {
                        float alpha = Mathf.Clamp01(-d + 0.5f);
                        tex.SetPixel(x, y, Color.Lerp(clear, borderColor, alpha));
                    }
                    else
                    {
                        Color baseColor = (y > height - 68) ? titleBarBg : fillColor;
                        if (y == height - 69 || y == height - 70)
                        {
                            baseColor = new Color(1f, 1f, 1f, 0.16f);
                        }
                        tex.SetPixel(x, y, baseColor);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateCardButton(int width, int height, int radius)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var clear = new Color(0, 0, 0, 0);
            var fillColor = new Color(1f, 1f, 1f, 0.12f);
            var borderColor = new Color(1f, 1f, 1f, 0.40f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float d = DistToRoundedRect(x, y, 0, 0, width, height, radius);
                    if (d > 0.5f)
                    {
                        tex.SetPixel(x, y, clear);
                    }
                    else if (d > -1.5f)
                    {
                        float alpha = Mathf.Clamp01(-d + 0.5f);
                        tex.SetPixel(x, y, Color.Lerp(clear, borderColor, alpha));
                    }
                    else
                    {
                        tex.SetPixel(x, y, fillColor);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateCapsulePill(int width, int height, Color? customFill = null, Color? customBorder = null)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var clear = new Color(0, 0, 0, 0);
            var fillColor = customFill ?? new Color(1f, 1f, 1f, 0.32f);
            var borderColor = customBorder ?? new Color(1f, 1f, 1f, 0.96f);
            int radius = height / 2;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float d = DistToRoundedRect(x, y, 0, 0, width, height, radius);
                    if (d > 0.5f)
                    {
                        tex.SetPixel(x, y, clear);
                    }
                    else if (d > -2.6f)
                    {
                        float alpha = Mathf.Clamp01(-d + 0.5f);
                        tex.SetPixel(x, y, Color.Lerp(clear, borderColor, alpha));
                    }
                    else
                    {
                        tex.SetPixel(x, y, fillColor);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateCodeBlockTexture(int width, int height, int radius)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var clear = new Color(0, 0, 0, 0);
            var fillColor = new Color(0.16f, 0.20f, 0.30f, 0.96f);
            var borderColor = new Color(0.55f, 0.70f, 0.95f, 0.75f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float d = DistToRoundedRect(x, y, 0, 0, width, height, radius);
                    if (d > 0.5f)
                    {
                        tex.SetPixel(x, y, clear);
                    }
                    else if (d > -2.5f)
                    {
                        float alpha = Mathf.Clamp01(-d + 0.5f);
                        tex.SetPixel(x, y, Color.Lerp(clear, borderColor, alpha));
                    }
                    else
                    {
                        tex.SetPixel(x, y, fillColor);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GeneratePolaroidCard(int width, int height, int radius)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var clear = new Color(0, 0, 0, 0);
            var paperColor = new Color(0.98f, 0.97f, 0.95f, 1f);
            var edgeColor = new Color(0.86f, 0.84f, 0.80f, 1f);
            var shadowColor = new Color(0.08f, 0.06f, 0.05f, 0.22f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float d = DistToRoundedRect(x, y, 0, 0, width, height, radius);
                    if (d > 0.5f)
                    {
                        tex.SetPixel(x, y, clear);
                    }
                    else if (d > -1.5f)
                    {
                        float alpha = Mathf.Clamp01(-d + 0.5f);
                        tex.SetPixel(x, y, Color.Lerp(clear, shadowColor, alpha));
                    }
                    else if (d > -3.2f)
                    {
                        float alpha = Mathf.Clamp01(-d - 1.5f);
                        tex.SetPixel(x, y, Color.Lerp(shadowColor, edgeColor, alpha));
                    }
                    else
                    {
                        tex.SetPixel(x, y, paperColor);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateRubberStamp(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var clear = new Color(0, 0, 0, 0);
            var inkColor = new Color(0.85f, 0.22f, 0.26f, 0.90f);

            int cx = size / 2;
            int cy = size / 2;
            float rOuter = size * 0.46f;
            float rInner = size * 0.38f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    if (Mathf.Abs(dist - rOuter) < 2.5f || Mathf.Abs(dist - rInner) < 1.8f)
                    {
                        tex.SetPixel(x, y, inkColor);
                    }
                    else if (dist < rInner - 2f && Mathf.Abs(y - cy) < size * 0.14f)
                    {
                        if (Mathf.Abs(Mathf.Abs(y - cy) - size * 0.13f) < 1.8f)
                            tex.SetPixel(x, y, inkColor);
                        else
                            tex.SetPixel(x, y, clear);
                    }
                    else
                    {
                        tex.SetPixel(x, y, clear);
                    }
                }
            }

            DrawDoodleStar(tex, cx, (int)(cy + rInner * 0.55f), 8, inkColor);
            DrawDoodleStar(tex, cx, (int)(cy - rInner * 0.55f), 8, inkColor);

            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateDialogueBox(int width, int height, int radius)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var clear = new Color(0, 0, 0, 0);
            var fillColor = new Color(0.10f, 0.12f, 0.18f, 0.95f);
            var borderColor = new Color(0.92f, 0.90f, 1.00f, 0.90f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float d = DistToRoundedRect(x, y, 0, 0, width, height, radius);
                    if (d > 0.5f)
                    {
                        tex.SetPixel(x, y, clear);
                    }
                    else if (d > -3.5f)
                    {
                        float alpha = Mathf.Clamp01(-d + 0.5f);
                        tex.SetPixel(x, y, Color.Lerp(clear, borderColor, alpha));
                    }
                    else
                    {
                        tex.SetPixel(x, y, fillColor);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateWatercolorNametag(int width, int height, Color washColor)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var clear = new Color(0, 0, 0, 0);
            int radius = height / 2;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float d = DistToRoundedRect(x, y, 0, 0, width, height, radius);
                    if (d > 0.5f)
                    {
                        tex.SetPixel(x, y, clear);
                    }
                    else if (d > -2.2f)
                    {
                        float alpha = Mathf.Clamp01(-d + 0.5f);
                        tex.SetPixel(x, y, Color.white);
                    }
                    else
                    {
                        float noise = Mathf.PerlinNoise(x * 0.08f, y * 0.12f) * 0.25f;
                        Color c = Color.Lerp(washColor, Color.white, noise * 0.25f);
                        tex.SetPixel(x, y, c);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateChoicePill(int width, int height, int radius)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var clear = new Color(0, 0, 0, 0);
            var fillColor = new Color(0.12f, 0.15f, 0.24f, 0.96f);
            var borderColor = new Color(1.00f, 0.88f, 0.45f, 0.98f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float d = DistToRoundedRect(x, y, 0, 0, width, height, radius);
                    if (d > 0.5f)
                    {
                        tex.SetPixel(x, y, clear);
                    }
                    else if (d > -3.8f)
                    {
                        float alpha = Mathf.Clamp01(-d + 0.5f);
                        tex.SetPixel(x, y, Color.Lerp(clear, borderColor, alpha));
                    }
                    else
                    {
                        tex.SetPixel(x, y, fillColor);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateLeafIcon(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var clear = new Color(0, 0, 0, 0);
            var leafColor = new Color(0.40f, 0.85f, 0.55f, 0.95f);
            var veinColor = new Color(0.70f, 1f, 0.80f, 0.95f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    tex.SetPixel(x, y, clear);
                    float nx = (x - size * 0.5f) / (size * 0.42f);
                    float ny = (y - size * 0.5f) / (size * 0.42f);
                    float rx = (nx + ny) * 0.707f;
                    float ry = (ny - nx) * 0.707f;

                    if (rx * rx * 1.8f + ry * ry * 4.5f < 0.65f)
                    {
                        if (Mathf.Abs(ry) < 0.08f)
                            tex.SetPixel(x, y, veinColor);
                        else
                            tex.SetPixel(x, y, leafColor);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateStepperArrow(int width, int height, bool isRight)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var clear = new Color(0, 0, 0, 0);
            var fillColor = new Color(1f, 1f, 1f, 0.18f);
            var borderColor = new Color(1f, 1f, 1f, 0.38f);
            int radius = 12;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float d = DistToRoundedRect(x, y, 0, 0, width, height, radius);
                    if (d > 0.5f)
                    {
                        tex.SetPixel(x, y, clear);
                    }
                    else if (d > -1.5f)
                    {
                        float alpha = Mathf.Clamp01(-d + 0.5f);
                        tex.SetPixel(x, y, Color.Lerp(clear, borderColor, alpha));
                    }
                    else
                    {
                        tex.SetPixel(x, y, fillColor);
                    }
                }
            }

            int cx = width / 2;
            int cy = height / 2;
            for (int dy = -8; dy <= 8; dy++)
            {
                int rowWidth = 8 - Mathf.Abs(dy);
                for (int dx = 0; dx <= rowWidth; dx++)
                {
                    int px = isRight ? (cx - 4 + dx) : (cx + 4 - dx);
                    int py = cy + dy;
                    tex.SetPixel(px, py, Color.white);
                }
            }

            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateCandyDots(int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var clear = new Color(0, 0, 0, 0);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    tex.SetPixel(x, y, clear);

            int cy = height / 2;
            int r = 10;
            DrawGlossyCircle(tex, 20, cy, r, new Color(1.00f, 0.42f, 0.58f));
            DrawGlossyCircle(tex, 60, cy, r, new Color(0.98f, 0.78f, 0.32f));
            DrawGlossyCircle(tex, 100, cy, r, new Color(0.31f, 0.85f, 0.62f));

            tex.Apply();
            return tex;
        }

        private static void DrawGlossyCircle(Texture2D tex, int cx, int cy, int r, Color color)
        {
            for (int y = cy - r - 2; y <= cy + r + 2; y++)
            {
                for (int x = cx - r - 2; x <= cx + r + 2; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    if (dist <= r)
                    {
                        float shine = (y > cy + 2 && x < cx + 2) ? 0.35f : 0f;
                        Color c = Color.Lerp(color, Color.white, shine);
                        tex.SetPixel(x, y, c);
                    }
                    else if (dist <= r + 1f)
                    {
                        float alpha = 1f - (dist - r);
                        tex.SetPixel(x, y, new Color(color.r, color.g, color.b, alpha));
                    }
                }
            }
        }

        private static Texture2D GeneratePostitNote(int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var clear = new Color(0, 0, 0, 0);
            var noteColor = new Color(1.00f, 0.94f, 0.55f, 0.96f);
            var tapeColor = new Color(1.00f, 0.60f, 0.72f, 0.90f);
            var doodleColor = new Color(0.35f, 0.28f, 0.20f, 0.80f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int pad = 12;
                    if (x >= pad && x < width - pad && y >= pad && y < height - pad - 12)
                    {
                        tex.SetPixel(x, y, noteColor);
                    }
                    else
                    {
                        tex.SetPixel(x, y, clear);
                    }

                    if (x >= width / 2 - 36 && x <= width / 2 + 36 && y >= height - 34 && y <= height - 6)
                    {
                        bool stripe = ((x + y) / 6) % 2 == 0;
                        tex.SetPixel(x, y, stripe ? tapeColor : Color.Lerp(tapeColor, Color.white, 0.35f));
                    }
                }
            }

            DrawDoodleStar(tex, width / 2, height / 2 + 10, 18, doodleColor);
            DrawHorizontalLine(tex, 30, width - 30, height / 2 - 16, doodleColor);
            DrawHorizontalLine(tex, 36, width - 42, height / 2 - 30, doodleColor);

            tex.Apply();
            return tex;
        }

        private static void DrawDoodleStar(Texture2D tex, int cx, int cy, int size, Color color)
        {
            for (int i = -size; i <= size; i++)
            {
                tex.SetPixel(cx + i, cy, color);
                tex.SetPixel(cx, cy + i, color);
                if (Mathf.Abs(i) < size * 0.7f)
                {
                    tex.SetPixel(cx + i, cy + i, color);
                    tex.SetPixel(cx + i, cy - i, color);
                }
            }
        }

        private static void DrawHorizontalLine(Texture2D tex, int x1, int x2, int y, Color color)
        {
            for (int x = x1; x <= x2; x++)
            {
                tex.SetPixel(x, y, color);
            }
        }

        private static Texture2D GenerateStickerCat(int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var clear = new Color(0, 0, 0, 0);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    tex.SetPixel(x, y, clear);

            int cx = width / 2;
            int cy = height / 2 - 6;
            int r = 44;

            DrawFilledCircle(tex, cx, cy, r + 7, Color.white);
            DrawFilledCircle(tex, cx - 32, cy + 34, 20, Color.white);
            DrawFilledCircle(tex, cx + 32, cy + 34, 20, Color.white);

            var catCream = new Color(0.96f, 0.88f, 0.78f);
            var earPink = new Color(0.98f, 0.65f, 0.70f);
            var eyeBrown = new Color(0.25f, 0.18f, 0.15f);

            DrawFilledCircle(tex, cx, cy, r, catCream);
            DrawFilledCircle(tex, cx - 32, cy + 34, 15, catCream);
            DrawFilledCircle(tex, cx + 32, cy + 34, 15, catCream);
            DrawFilledCircle(tex, cx - 32, cy + 34, 9, earPink);
            DrawFilledCircle(tex, cx + 32, cy + 34, 9, earPink);

            DrawFilledCircle(tex, cx - 18, cy + 2, 6, eyeBrown);
            DrawFilledCircle(tex, cx + 18, cy + 2, 6, eyeBrown);
            tex.SetPixel(cx - 17, cy + 4, Color.white);
            tex.SetPixel(cx + 19, cy + 4, Color.white);

            DrawFilledCircle(tex, cx, cy - 5, 3, earPink);
            DrawFilledCircle(tex, cx - 26, cy - 9, 8, new Color(1f, 0.6f, 0.65f, 0.50f));
            DrawFilledCircle(tex, cx + 26, cy - 9, 8, new Color(1f, 0.6f, 0.65f, 0.50f));

            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateStickerBrush(int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var clear = new Color(0, 0, 0, 0);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    tex.SetPixel(x, y, clear);

            var handleColor = new Color(0.85f, 0.60f, 0.45f);
            var ferruleColor = new Color(0.75f, 0.78f, 0.85f);
            var bristleColor = new Color(0.35f, 0.75f, 0.95f);

            for (int i = 0; i < 100; i++)
            {
                int x = 20 + i;
                int y = 20 + i;
                DrawFilledCircle(tex, x, y, 10, Color.white);
            }
            for (int i = 0; i < 100; i++)
            {
                int x = 20 + i;
                int y = 20 + i;
                Color c = i < 50 ? handleColor : (i < 72 ? ferruleColor : bristleColor);
                DrawFilledCircle(tex, x, y, 7, c);
            }

            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateStickerHeart(int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var clear = new Color(0, 0, 0, 0);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    tex.SetPixel(x, y, clear);

            int cx = width / 2;
            int cy = height / 2;
            var heartPink = new Color(1.00f, 0.46f, 0.68f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float nx = (x - cx) / 44f;
                    float ny = (y - cy + 6) / 44f;
                    float f = Mathf.Pow(nx * nx + ny * ny - 1f, 3) - nx * nx * Mathf.Pow(ny, 3);
                    if (f <= 0.16f)
                    {
                        tex.SetPixel(x, y, Color.white);
                    }
                }
            }

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float nx = (x - cx) / 40f;
                    float ny = (y - cy + 6) / 40f;
                    float f = Mathf.Pow(nx * nx + ny * ny - 1f, 3) - nx * nx * Mathf.Pow(ny, 3);
                    if (f <= 0f)
                    {
                        float shine = (y > cy + 4 && x < cx) ? 0.30f : 0f;
                        tex.SetPixel(x, y, Color.Lerp(heartPink, Color.white, shine));
                    }
                }
            }

            DrawDoodleStar(tex, cx + 38, cy + 30, 9, Color.white);
            DrawDoodleStar(tex, cx - 36, cy - 22, 7, Color.white);

            tex.Apply();
            return tex;
        }

        private static void DrawFilledCircle(Texture2D tex, int cx, int cy, int r, Color color)
        {
            for (int y = cy - r; y <= cy + r; y++)
            {
                for (int x = cx - r; x <= cx + r; x++)
                {
                    if (Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) <= r)
                    {
                        tex.SetPixel(x, y, color);
                    }
                }
            }
        }

        private static float DistToRoundedRect(float px, float py, float rx, float ry, float rw, float rh, float radius)
        {
            float cx = Mathf.Clamp(px, rx + radius, rx + rw - radius);
            float cy = Mathf.Clamp(py, ry + radius, ry + rh - radius);
            return Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy)) - radius;
        }
        #endregion

        #region 2. Configure Sprite Importers
        public static void ConfigureSpriteImporters()
        {
            SetSpriteImporter($"{ASSET_FOLDER}/creator_os_window_frame.png", new Vector4(48, 48, 48, 76));
            SetSpriteImporter($"{ASSET_FOLDER}/creator_card_button.png", new Vector4(36, 30, 36, 30));
            SetSpriteImporter($"{ASSET_FOLDER}/creator_capsule_pill.png", new Vector4(40, 24, 40, 24));
            SetSpriteImporter($"{ASSET_FOLDER}/creator_arrow_left.png", Vector4.zero);
            SetSpriteImporter($"{ASSET_FOLDER}/creator_arrow_right.png", Vector4.zero);
            SetSpriteImporter($"{ASSET_FOLDER}/creator_code_block.png", new Vector4(20, 20, 20, 20));
            SetSpriteImporter($"{ASSET_FOLDER}/creator_polaroid_card.png", new Vector4(36, 160, 36, 36));
            SetSpriteImporter($"{ASSET_FOLDER}/stamp_day_complete.png", Vector4.zero);
            SetSpriteImporter($"{ASSET_FOLDER}/choice_pill_bg.png", new Vector4(24, 20, 24, 20));
            SetSpriteImporter($"{ASSET_FOLDER}/creator_candy_dots.png", Vector4.zero);
            SetSpriteImporter($"{ASSET_FOLDER}/deco_postit_note.png", Vector4.zero);
            SetSpriteImporter($"{ASSET_FOLDER}/deco_sticker_cat.png", Vector4.zero);
            SetSpriteImporter($"{ASSET_FOLDER}/deco_sticker_brush.png", Vector4.zero);
            SetSpriteImporter($"{ASSET_FOLDER}/deco_sticker_sparkle_heart.png", Vector4.zero);
            SetSpriteImporter($"{ASSET_FOLDER}/gauge_capsule_bg.png", new Vector4(24, 20, 24, 20));
            SetSpriteImporter($"{ASSET_FOLDER}/gauge_capsule_fill.png", new Vector4(24, 20, 24, 20));
        }

        private static void SetSpriteImporter(string path, Vector4 borders)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = borders;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }
        #endregion

        #region 3. Apply Style to Scene
        public static void ApplyToActiveScene()
        {
            var promptRegFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Art/Fonts/Prompt-Regular SDF.asset");
            var promptFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Art/Fonts/Prompt-Medium SDF.asset");
            var promptBoldFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Art/Fonts/Prompt-Bold SDF.asset");

            SetupThaiFontCareAndDefaults(promptRegFont, promptFont, promptBoldFont);

            var windowSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ASSET_FOLDER}/creator_os_window_frame.png");
            var cardSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ASSET_FOLDER}/creator_card_button.png");
            var capsuleSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ASSET_FOLDER}/creator_capsule_pill.png");
            var arrowLeft = AssetDatabase.LoadAssetAtPath<Sprite>($"{ASSET_FOLDER}/creator_arrow_left.png");
            var arrowRight = AssetDatabase.LoadAssetAtPath<Sprite>($"{ASSET_FOLDER}/creator_arrow_right.png");
            var dotsSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ASSET_FOLDER}/creator_candy_dots.png");
            var postitSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ASSET_FOLDER}/deco_postit_note.png");
            var catSticker = AssetDatabase.LoadAssetAtPath<Sprite>($"{ASSET_FOLDER}/deco_sticker_cat.png");
            var brushSticker = AssetDatabase.LoadAssetAtPath<Sprite>($"{ASSET_FOLDER}/deco_sticker_brush.png");
            var heartSticker = AssetDatabase.LoadAssetAtPath<Sprite>($"{ASSET_FOLDER}/deco_sticker_sparkle_heart.png");

            var taskIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/Icons/icon_task.png");
            var coinIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/Icons/icon_coin.png");
            var teaIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/Illustrations/illu_tea_mug.png");
            var chatIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/Illustrations/illu_chat.png");

            var energyIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/Icons/icon_energy.png");
            var heartIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/Icons/icon_heart.png");
            var progressIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/Icons/icon_progress.png");

            var polaroidCardSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ASSET_FOLDER}/creator_polaroid_card.png");
            var stampSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ASSET_FOLDER}/stamp_day_complete.png");
            var roomPhotoSprites = LoadCondoEveningNightSprites();
            var dialogueBoxSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/Dialogue/dialogue_box_cc_canvas.png");
            var pinkNametag = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/Dialogue/dialogue_nametag_cc.png");
            var choicePillSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ASSET_FOLDER}/choice_pill_bg.png");
            var leafIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/Dialogue/dialogue_icon_chevron.png");
            var gaugeFill = AssetDatabase.LoadAssetAtPath<Sprite>($"{ASSET_FOLDER}/gauge_capsule_fill.png");

            var hourly = GameObject.Find("--- GAME HUD CANVAS ---")?.transform.Find("HourlyActionContainer")?.GetComponent<HourlyActionUI>() ?? Object.FindAnyObjectByType<HourlyActionUI>(FindObjectsInactive.Include);
            if (hourly != null)
            {
                ApplyHourlyActionUI(hourly, windowSprite, cardSprite, capsuleSprite, arrowLeft, arrowRight, dotsSprite, postitSprite, catSticker, brushSticker, heartSticker, taskIcon, coinIcon, teaIcon, chatIcon, promptFont, promptBoldFont);
            }

            var topBar = GameObject.Find("--- GAME HUD CANVAS ---")?.transform.Find("TopBarContainer")?.gameObject ?? GameObject.Find("TopBarContainer");
            if (topBar != null)
            {
                ApplyTopBarUI(topBar, capsuleSprite, coinIcon, heartIcon, energyIcon, progressIcon, promptFont, promptBoldFont);
            }

            var minigameContainer = GameObject.Find("--- GAME HUD CANVAS ---")?.transform.Find("CodingMinigameModalContainer")?.gameObject;
            if (minigameContainer != null)
            {
                var codeBlockSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ASSET_FOLDER}/creator_code_block.png");
                ApplyCodingMinigameUI(minigameContainer, windowSprite, cardSprite, capsuleSprite, codeBlockSprite, gaugeFill, dotsSprite, postitSprite, promptFont, promptBoldFont);
            }

            var dailySummary = GameObject.Find("--- GAME HUD CANVAS ---")?.transform.Find("DailySummaryContainer")?.GetComponent<DailySummaryUI>() ?? Object.FindAnyObjectByType<DailySummaryUI>(FindObjectsInactive.Include);
            if (dailySummary != null)
            {
                ApplyDailySummaryUI(dailySummary, polaroidCardSprite, roomPhotoSprites, stampSprite, gaugeFill, promptFont, promptBoldFont);
            }

            var hudCanvasGO = GameObject.Find("--- GAME HUD CANVAS ---");
            var coreSysGO = GameObject.Find("--- CORE SYSTEMS ---");
            if (coreSysGO != null)
            {
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(coreSysGO);
            }
            if (hudCanvasGO != null)
            {
                var stageBg = hudCanvasGO.transform.Find("StageBackground")?.GetComponent<Image>();
                var introRoomSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Environment/Condo/Condo_MainInterior_F1_Morning.png");
                if (stageBg != null && introRoomSprite != null)
                {
                    stageBg.sprite = introRoomSprite;
                    EditorUtility.SetDirty(stageBg);
                }

                BuildPureYarnDialogueUI(hudCanvasGO.transform, dialogueBoxSprite, pinkNametag, leafIcon, promptFont, promptBoldFont);
                BuildDemoCompleteUI(hudCanvasGO.transform, windowSprite, cardSprite, capsuleSprite, promptFont, promptBoldFont);
                BuildStatusDrawerUI(hudCanvasGO.transform, topBar != null ? topBar.transform : null, windowSprite, capsuleSprite, gaugeFill, arrowLeft, progressIcon, heartIcon, energyIcon, promptFont, promptBoldFont);
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        private static void ApplyHourlyActionUI(HourlyActionUI hourly, Sprite windowSprite, Sprite cardSprite, Sprite capsuleSprite, Sprite arrowLeft, Sprite arrowRight, Sprite dotsSprite, Sprite postitSprite, Sprite catSticker, Sprite brushSticker, Sprite heartSticker, Sprite taskIcon, Sprite coinIcon, Sprite teaIcon, Sprite chatIcon, TMP_FontAsset font, TMP_FontAsset boldFont)
        {
            var containerGO = hourly.gameObject;
            var rt = containerGO.GetComponent<RectTransform>();

            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(460f, 650f);
            rt.anchoredPosition = new Vector2(65f, 0f);

            var containerImg = containerGO.GetComponent<Image>();
            if (containerImg == null) containerImg = containerGO.AddComponent<Image>();
            containerImg.sprite = windowSprite;
            containerImg.type = Image.Type.Sliced;
            containerImg.color = new Color(1f, 1f, 1f, 0.97f);
            containerImg.enabled = true;

            var vlg = containerGO.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
            {
                vlg.padding = new RectOffset(20, 20, 74, 16);
                vlg.spacing = 6f;
                vlg.childControlWidth = true;
                vlg.childForceExpandWidth = true;
                vlg.childControlHeight = false;
                vlg.childForceExpandHeight = false;
            }

            // 1. Header Title
            var headerTitle = containerGO.transform.Find("Header_Title");
            if (headerTitle != null)
            {
                EnsureIgnoreLayout(headerTitle.gameObject);
                var hRT = headerTitle.GetComponent<RectTransform>();
                hRT.anchorMin = new Vector2(0f, 1f);
                hRT.anchorMax = new Vector2(1f, 1f);
                hRT.pivot = new Vector2(0.5f, 1f);
                hRT.sizeDelta = new Vector2(0f, 64f);
                hRT.anchoredPosition = new Vector2(0f, 0f);

                var hImg = headerTitle.GetComponent<Image>();
                if (hImg != null) hImg.enabled = false;

                // Candy Dots (placed on right side next to close button)
                var dotsGO = headerTitle.Find("CandyDots")?.gameObject;
                if (dotsGO == null)
                {
                    dotsGO = new GameObject("CandyDots", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    dotsGO.transform.SetParent(headerTitle, false);
                }
                var dotsRT = dotsGO.GetComponent<RectTransform>();
                dotsRT.anchorMin = new Vector2(1f, 0.5f);
                dotsRT.anchorMax = new Vector2(1f, 0.5f);
                dotsRT.pivot = new Vector2(1f, 0.5f);
                dotsRT.sizeDelta = new Vector2(46f, 14f);
                dotsRT.anchoredPosition = new Vector2(-52f, 0f);
                var dotsImg = dotsGO.GetComponent<Image>();
                dotsImg.sprite = dotsSprite;
                dotsImg.preserveAspect = true;

                // Title Text (left aligned)
                var titleText = headerTitle.Find("PanelTitle")?.GetComponent<TextMeshProUGUI>();
                if (titleText != null)
                {
                    titleText.font = boldFont ?? titleText.font;
                    titleText.text = "<b>ระบบวางแผนงานของ C&C Studio</b>";
                    titleText.fontSize = 15f;
                    titleText.color = new Color(0.96f, 0.97f, 1.00f);
                    titleText.alignment = TextAlignmentOptions.MidlineLeft;
                    var tRT = titleText.GetComponent<RectTransform>();
                    tRT.anchorMin = new Vector2(0f, 0.5f);
                    tRT.anchorMax = new Vector2(1f, 0.5f);
                    tRT.pivot = new Vector2(0f, 0.5f);
                    tRT.anchoredPosition = new Vector2(22f, 0f);
                    tRT.sizeDelta = new Vector2(-130f, 32f);
                }

                // Close Button
                var closeBtn = headerTitle.Find("Btn_CloseMenu");
                if (closeBtn != null)
                {
                    var cRT = closeBtn.GetComponent<RectTransform>();
                    cRT.anchorMin = new Vector2(1f, 0.5f);
                    cRT.anchorMax = new Vector2(1f, 0.5f);
                    cRT.pivot = new Vector2(1f, 0.5f);
                    cRT.sizeDelta = new Vector2(26f, 26f);
                    cRT.anchoredPosition = new Vector2(-16f, 0f);
                }
            }

            // 2. Header Time Info
            var timeInfo = containerGO.transform.Find("Header_TimeInfo");
            if (timeInfo != null)
            {
                var tRT = timeInfo.GetComponent<RectTransform>();
                tRT.sizeDelta = new Vector2(tRT.sizeDelta.x, 40f);

                var le = timeInfo.GetComponent<LayoutElement>();
                if (le == null) le = timeInfo.gameObject.AddComponent<LayoutElement>();
                le.minHeight = 40f;
                le.preferredHeight = 40f;
                le.flexibleHeight = 0f;

                var tImg = timeInfo.GetComponent<Image>();
                if (tImg != null) tImg.enabled = false;

                var sessionText = timeInfo.Find("SessionInfoText")?.GetComponent<TextMeshProUGUI>();
                if (sessionText != null)
                {
                    sessionText.font = font ?? sessionText.font;
                    sessionText.fontSize = 13.5f;
                    sessionText.lineSpacing = 2f;
                    sessionText.color = new Color(0.86f, 0.94f, 1.00f, 1.00f);
                    sessionText.alignment = TextAlignmentOptions.MidlineLeft;
                    ApplyCleanShadow(sessionText);
                    var sRT = sessionText.GetComponent<RectTransform>();
                    sRT.anchorMin = Vector2.zero;
                    sRT.anchorMax = Vector2.one;
                    sRT.offsetMin = Vector2.zero;
                    sRT.offsetMax = Vector2.zero;
                }
            }

            // 3. Duration Selector
            var durationSelector = containerGO.transform.Find("DurationSelectorContainer");
            if (durationSelector != null)
            {
                var dRT = durationSelector.GetComponent<RectTransform>();
                dRT.sizeDelta = new Vector2(dRT.sizeDelta.x, 46f);

                var dImg = durationSelector.GetComponent<Image>();
                if (dImg != null)
                {
                    dImg.sprite = capsuleSprite;
                    dImg.type = Image.Type.Sliced;
                    dImg.color = new Color(1f, 1f, 1f, 0.12f);
                    dImg.enabled = true;
                }

                // Clean Stepper Arrows
                var minusBtn = durationSelector.Find("StepperRow/Btn_Minus");
                if (minusBtn != null)
                {
                    var mImg = minusBtn.GetComponent<Image>();
                    if (mImg != null && arrowLeft != null)
                    {
                        mImg.sprite = arrowLeft;
                        mImg.color = Color.white;
                    }
                    var mRT = minusBtn.GetComponent<RectTransform>();
                    mRT.sizeDelta = new Vector2(40f, 32f);
                }
                var plusBtn = durationSelector.Find("StepperRow/Btn_Plus");
                if (plusBtn != null)
                {
                    var pImg = plusBtn.GetComponent<Image>();
                    if (pImg != null && arrowRight != null)
                    {
                        pImg.sprite = arrowRight;
                        pImg.color = Color.white;
                    }
                    var pRT = plusBtn.GetComponent<RectTransform>();
                    pRT.sizeDelta = new Vector2(40f, 32f);
                }

                var durationText = durationSelector.Find("StepperRow/DurationDisplayText")?.GetComponent<TextMeshProUGUI>();
                if (durationText != null)
                {
                    durationText.font = boldFont ?? durationText.font;
                    durationText.fontSize = 16f;
                    durationText.color = Color.white;
                }
            }

            // 4. Action Buttons (Compact 48px height, solid readable tint, no icons)
            StyleActionButton(containerGO.transform.Find("Btn_WorkGame"), cardSprite, new Color(0.24f, 0.40f, 0.78f, 0.95f), null, font, 48f);
            StyleActionButton(containerGO.transform.Find("Btn_Freelance"), cardSprite, new Color(0.76f, 0.50f, 0.18f, 0.95f), null, font, 48f);
            StyleActionButton(containerGO.transform.Find("Btn_RestTea"), cardSprite, new Color(0.22f, 0.62f, 0.42f, 0.95f), null, font, 48f);
            StyleActionButton(containerGO.transform.Find("Btn_Chat"), cardSprite, new Color(0.52f, 0.38f, 0.78f, 0.95f), null, font, 48f);
            StyleActionButton(containerGO.transform.Find("Btn_Skinship"), cardSprite, new Color(0.84f, 0.36f, 0.58f, 0.95f), null, font, 48f);
            StyleActionButton(containerGO.transform.Find("Btn_SpecialNight"), cardSprite, new Color(0.74f, 0.28f, 0.66f, 0.95f), null, font, 48f);
            StyleActionButton(containerGO.transform.Find("Btn_Sleep"), cardSprite, new Color(0.30f, 0.34f, 0.60f, 0.95f), null, font, 48f);

            // 5. Remove decorative stickers from Planner
            RemoveChildIfExists(containerGO.transform, "Deco_Postit");
            RemoveChildIfExists(containerGO.transform, "Deco_StickerCat");
            RemoveChildIfExists(containerGO.transform, "Deco_StickerBrush");
        }

        private static void ApplyCodingMinigameUI(GameObject container, Sprite windowSprite, Sprite cardSprite, Sprite capsuleSprite, Sprite codeBlockSprite, Sprite gaugeFill, Sprite dotsSprite, Sprite postitSprite, TMP_FontAsset font, TMP_FontAsset boldFont)
        {
            // Reset scale (was erroneously set to 2.0 in legacy setup)
            container.transform.localScale = Vector3.one;

            // CRITICAL FIX: Ensure container is ACTIVE so OnEnable() subscribes to events
            container.SetActive(true);

            var cRT = container.GetComponent<RectTransform>();
            if (cRT != null)
            {
                cRT.anchorMin = Vector2.zero;
                cRT.anchorMax = Vector2.one;
                cRT.offsetMin = Vector2.zero;
                cRT.offsetMax = Vector2.zero;
            }

            var modalWindow = container.transform.Find("ModalWindow");
            if (modalWindow == null) return;

            // Start with modalWindow hidden
            modalWindow.gameObject.SetActive(false);

            var mRT = modalWindow.GetComponent<RectTransform>();
            if (mRT != null)
            {
                mRT.anchorMin = Vector2.zero;
                mRT.anchorMax = Vector2.one;
                mRT.offsetMin = Vector2.zero;
                mRT.offsetMax = Vector2.zero;
            }

            var mImg = modalWindow.GetComponent<Image>();
            if (mImg != null)
            {
                mImg.color = new Color(0.04f, 0.05f, 0.08f, 0.86f);
            }

            var card = modalWindow.Find("Card");
            if (card == null) return;

            var cardRT = card.GetComponent<RectTransform>();
            cardRT.anchorMin = new Vector2(0.5f, 0.5f);
            cardRT.anchorMax = new Vector2(0.5f, 0.5f);
            cardRT.pivot = new Vector2(0.5f, 0.5f);
            cardRT.sizeDelta = new Vector2(1040f, 660f);
            cardRT.anchoredPosition = Vector2.zero;

            var cardImg = card.GetComponent<Image>();
            if (cardImg != null)
            {
                cardImg.sprite = windowSprite;
                cardImg.type = Image.Type.Sliced;
                cardImg.color = Color.white;
            }

            // Candy Dots on top right
            var dotsGO = card.Find("CandyDots")?.gameObject;
            if (dotsGO == null)
            {
                dotsGO = new GameObject("CandyDots", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                dotsGO.transform.SetParent(card, false);
            }
            dotsGO.transform.SetAsFirstSibling();
            var dotsRT = dotsGO.GetComponent<RectTransform>();
            dotsRT.anchorMin = new Vector2(1f, 1f);
            dotsRT.anchorMax = new Vector2(1f, 1f);
            dotsRT.pivot = new Vector2(1f, 0.5f);
            dotsRT.sizeDelta = new Vector2(46f, 14f);
            dotsRT.anchoredPosition = new Vector2(-24f, -22f);
            var dotsImg = dotsGO.GetComponent<Image>();
            dotsImg.sprite = dotsSprite;
            dotsImg.preserveAspect = true;

            // Remove decorative post-it sticker
            RemoveChildIfExists(card, "Deco_Postit");

            // Title
            var title = card.Find("Title")?.GetComponent<TextMeshProUGUI>();
            if (title != null)
            {
                title.font = boldFont ?? title.font;
                title.fontSize = 16f;
                title.color = new Color(0.96f, 0.97f, 1.00f);
                var tRT = title.GetComponent<RectTransform>();
                tRT.anchorMin = new Vector2(0f, 1f);
                tRT.anchorMax = new Vector2(0f, 1f);
                tRT.pivot = new Vector2(0f, 0.5f);
                tRT.anchoredPosition = new Vector2(24f, -22f);
                tRT.sizeDelta = new Vector2(620f, 32f);
            }

            // Desc
            var desc = card.Find("Desc")?.GetComponent<TextMeshProUGUI>();
            if (desc != null)
            {
                desc.font = font ?? desc.font;
                desc.fontSize = 13.5f;
                desc.color = new Color(0.72f, 0.88f, 1.00f, 0.90f);
                var dRT = desc.GetComponent<RectTransform>();
                dRT.anchorMin = new Vector2(0f, 1f);
                dRT.anchorMax = new Vector2(0f, 1f);
                dRT.pivot = new Vector2(0f, 0.5f);
                dRT.anchoredPosition = new Vector2(24f, -48f);
                dRT.sizeDelta = new Vector2(760f, 24f);
            }

            // SkillBadge
            var badge = card.Find("SkillBadge");
            if (badge != null)
            {
                var bImg = badge.GetComponent<Image>();
                if (bImg != null)
                {
                    bImg.sprite = capsuleSprite;
                    bImg.type = Image.Type.Sliced;
                    bImg.color = new Color(0.35f, 0.52f, 0.90f, 0.85f);
                }
                var bRT = badge.GetComponent<RectTransform>();
                bRT.anchorMin = new Vector2(1f, 1f);
                bRT.anchorMax = new Vector2(1f, 1f);
                bRT.pivot = new Vector2(1f, 0.5f);
                bRT.anchoredPosition = new Vector2(-90f, -22f);
                bRT.sizeDelta = new Vector2(110f, 28f);

                var bTmp = badge.GetComponent<TextMeshProUGUI>();
                if (bTmp != null)
                {
                    bTmp.font = boldFont ?? bTmp.font;
                    bTmp.fontSize = 13f;
                    bTmp.alignment = TextAlignmentOptions.Center;
                }
            }

            // SlotsGroup (C# Code Editor Area)
            var slotsGroup = card.Find("SlotsGroup");
            if (slotsGroup != null)
            {
                // Remove legacy HorizontalLayoutGroup so slots can be stacked vertically
                var hlg = slotsGroup.GetComponent<HorizontalLayoutGroup>();
                if (hlg != null) Object.DestroyImmediate(hlg);

                var sRT = slotsGroup.GetComponent<RectTransform>();
                sRT.anchorMin = new Vector2(0.5f, 0.5f);
                sRT.anchorMax = new Vector2(0.5f, 0.5f);
                sRT.pivot = new Vector2(0.5f, 0.5f);
                sRT.anchoredPosition = new Vector2(0f, 115f);
                sRT.sizeDelta = new Vector2(960f, 126f);

                var sImg = slotsGroup.GetComponent<Image>();
                if (sImg == null) sImg = slotsGroup.gameObject.AddComponent<Image>();
                sImg.sprite = cardSprite;
                sImg.type = Image.Type.Sliced;
                sImg.color = new Color(0.08f, 0.10f, 0.15f, 0.90f);
                sImg.enabled = true;

                // Remove Arrow
                var arrow = slotsGroup.Find("Arrow");
                if (arrow != null) arrow.gameObject.SetActive(false);

                // Slot1_Card (Condition Row - Line 01)
                var slot1Card = slotsGroup.Find("Slot1_Card");
                if (slot1Card != null)
                {
                    var s1RT = slot1Card.GetComponent<RectTransform>();
                    s1RT.anchorMin = new Vector2(0.5f, 0.5f);
                    s1RT.anchorMax = new Vector2(0.5f, 0.5f);
                    s1RT.pivot = new Vector2(0.5f, 0.5f);
                    s1RT.anchoredPosition = new Vector2(0f, 26f);
                    s1RT.sizeDelta = new Vector2(920f, 46f);

                    var img = slot1Card.GetComponent<Image>();
                    if (img != null)
                    {
                        img.sprite = capsuleSprite;
                        img.type = Image.Type.Sliced;
                        img.color = new Color(0.12f, 0.18f, 0.30f, 0.90f);
                    }

                    var text = slot1Card.Find("Slot1")?.GetComponent<TextMeshProUGUI>();
                    if (text != null)
                    {
                        text.font = font ?? text.font;
                        text.fontSize = 14f;
                        text.alignment = TextAlignmentOptions.MidlineLeft;
                        var tRT = text.GetComponent<RectTransform>();
                        tRT.offsetMin = new Vector2(20f, 0f);
                        tRT.offsetMax = new Vector2(-20f, 0f);
                    }
                }

                // Slot2_Card (Action Row - Line 02)
                var slot2Card = slotsGroup.Find("Slot2_Card");
                if (slot2Card != null)
                {
                    var s2RT = slot2Card.GetComponent<RectTransform>();
                    s2RT.anchorMin = new Vector2(0.5f, 0.5f);
                    s2RT.anchorMax = new Vector2(0.5f, 0.5f);
                    s2RT.pivot = new Vector2(0.5f, 0.5f);
                    s2RT.anchoredPosition = new Vector2(0f, -26f);
                    s2RT.sizeDelta = new Vector2(920f, 46f);

                    var img = slot2Card.GetComponent<Image>();
                    if (img != null)
                    {
                        img.sprite = capsuleSprite;
                        img.type = Image.Type.Sliced;
                        img.color = new Color(0.12f, 0.25f, 0.20f, 0.90f);
                    }

                    var text = slot2Card.Find("Slot2")?.GetComponent<TextMeshProUGUI>();
                    if (text != null)
                    {
                        text.font = font ?? text.font;
                        text.fontSize = 14f;
                        text.alignment = TextAlignmentOptions.MidlineLeft;
                        var tRT = text.GetComponent<RectTransform>();
                        tRT.offsetMin = new Vector2(20f, 0f);
                        tRT.offsetMax = new Vector2(-20f, 0f);
                    }
                }
            }

            // BlocksGroup
            var blocksGroup = card.Find("BlocksGroup");
            if (blocksGroup != null)
            {
                var bRT = blocksGroup.GetComponent<RectTransform>();
                bRT.anchorMin = new Vector2(0.5f, 0.5f);
                bRT.anchorMax = new Vector2(0.5f, 0.5f);
                bRT.pivot = new Vector2(0.5f, 0.5f);
                bRT.anchoredPosition = new Vector2(0f, -42f);
                bRT.sizeDelta = new Vector2(960f, 180f);

                var grid = blocksGroup.GetComponent<GridLayoutGroup>();
                if (grid != null)
                {
                    grid.cellSize = new Vector2(460f, 64f);
                    grid.spacing = new Vector2(16f, 10f);
                    grid.childAlignment = TextAnchor.MiddleCenter;
                }
            }

            // ActionsGroup
            var actionsGroup = card.Find("ActionsGroup");
            if (actionsGroup != null)
            {
                var aRT = actionsGroup.GetComponent<RectTransform>();
                aRT.anchorMin = new Vector2(0.5f, 0.5f);
                aRT.anchorMax = new Vector2(0.5f, 0.5f);
                aRT.pivot = new Vector2(0.5f, 0.5f);
                aRT.anchoredPosition = new Vector2(0f, -195f);
                aRT.sizeDelta = new Vector2(960f, 50f);

                // BtnSubmit (Compile)
                var btnSubmit = actionsGroup.Find("BtnSubmit");
                if (btnSubmit != null)
                {
                    var bRT = btnSubmit.GetComponent<RectTransform>();
                    bRT.sizeDelta = new Vector2(280f, 46f);
                    var img = btnSubmit.GetComponent<Image>();
                    if (img != null)
                    {
                        img.sprite = capsuleSprite;
                        img.type = Image.Type.Sliced;
                        img.color = new Color(0.18f, 0.85f, 0.55f, 1f);
                    }
                    var tmp = btnSubmit.GetComponentInChildren<TextMeshProUGUI>();
                    if (tmp != null)
                    {
                        tmp.font = boldFont ?? tmp.font;
                        tmp.text = "<b>▶ COMPILE & RUN</b>";
                        tmp.fontSize = 15f;
                        tmp.color = new Color(0.04f, 0.18f, 0.10f, 1f);
                    }
                }

                // BtnClear
                var btnClear = actionsGroup.Find("BtnClear");
                if (btnClear != null)
                {
                    var bRT = btnClear.GetComponent<RectTransform>();
                    bRT.sizeDelta = new Vector2(180f, 46f);
                    var img = btnClear.GetComponent<Image>();
                    if (img != null)
                    {
                        img.sprite = capsuleSprite;
                        img.type = Image.Type.Sliced;
                        img.color = new Color(0.22f, 0.26f, 0.35f, 0.85f);
                    }
                    var tmp = btnClear.GetComponentInChildren<TextMeshProUGUI>();
                    if (tmp != null)
                    {
                        tmp.font = font ?? tmp.font;
                        tmp.text = "ล้างการเลือก (Reset)";
                        tmp.fontSize = 14f;
                        tmp.color = Color.white;
                    }
                }

                // BtnHint
                var btnHint = actionsGroup.Find("BtnHint");
                if (btnHint != null)
                {
                    var bRT = btnHint.GetComponent<RectTransform>();
                    bRT.sizeDelta = new Vector2(180f, 46f);
                    var img = btnHint.GetComponent<Image>();
                    if (img != null)
                    {
                        img.sprite = capsuleSprite;
                        img.type = Image.Type.Sliced;
                        img.color = new Color(0.92f, 0.68f, 0.28f, 0.85f);
                    }
                    var tmp = btnHint.GetComponentInChildren<TextMeshProUGUI>();
                    if (tmp != null)
                    {
                        tmp.font = font ?? tmp.font;
                        tmp.text = "คำใบ้ Hint (Lv.2)";
                        tmp.fontSize = 14f;
                        tmp.color = Color.white;
                    }
                }

                // BtnAuto
                var btnAuto = actionsGroup.Find("BtnAuto");
                if (btnAuto != null)
                {
                    var bRT = btnAuto.GetComponent<RectTransform>();
                    bRT.sizeDelta = new Vector2(190f, 46f);
                    var img = btnAuto.GetComponent<Image>();
                    if (img != null)
                    {
                        img.sprite = capsuleSprite;
                        img.type = Image.Type.Sliced;
                        img.color = new Color(0.62f, 0.52f, 0.92f, 0.85f);
                    }
                    var tmp = btnAuto.GetComponentInChildren<TextMeshProUGUI>();
                    if (tmp != null)
                    {
                        tmp.font = font ?? tmp.font;
                        tmp.text = "AI Copilot (Lv.3)";
                        tmp.fontSize = 14f;
                        tmp.color = Color.white;
                    }
                }
            }

            // Feedback
            var feedback = card.Find("Feedback")?.GetComponent<TextMeshProUGUI>();
            if (feedback != null)
            {
                feedback.font = font ?? feedback.font;
                feedback.fontSize = 14f;
                feedback.color = new Color(0.85f, 0.88f, 0.95f, 0.90f);
                var fRT = feedback.GetComponent<RectTransform>();
                fRT.anchorMin = new Vector2(0.5f, 0.5f);
                fRT.anchorMax = new Vector2(0.5f, 0.5f);
                fRT.pivot = new Vector2(0.5f, 0.5f);
                fRT.anchoredPosition = new Vector2(0f, -260f);
                fRT.sizeDelta = new Vector2(960f, 26f);
            }

            // Assign wordBlockSprite on CodingMinigameUI
            var minigameComp = container.GetComponent<CodingMinigameUI>();
            if (minigameComp != null)
            {
                var so = new SerializedObject(minigameComp);
                so.FindProperty("wordBlockSprite").objectReferenceValue = codeBlockSprite ?? cardSprite;
                so.FindProperty("fontAsset").objectReferenceValue = font;
                so.ApplyModifiedProperties();
            }
        }

        private static void EnsureIgnoreLayout(GameObject go)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.ignoreLayout = true;
        }

        private static void SetupDecorSticker(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, float rotationZ)
        {
            var go = parent.Find(name)?.gameObject;
            if (go == null)
            {
                go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(parent, false);
            }
            EnsureIgnoreLayout(go);
            go.transform.SetAsLastSibling();

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            rt.localEulerAngles = new Vector3(0, 0, rotationZ);

            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        private static void RemoveChildIfExists(Transform parent, string childName)
        {
            if (parent == null) return;
            var child = parent.Find(childName);
            if (child != null) Object.DestroyImmediate(child.gameObject);
        }

        private static void StyleActionButton(Transform btnTrans, Sprite cardSprite, Color tint, Sprite iconSprite, TMP_FontAsset font, float height)
        {
            if (btnTrans == null) return;

            var rt = btnTrans.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);

            var le = btnTrans.GetComponent<LayoutElement>();
            if (le == null) le = btnTrans.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            le.flexibleHeight = 0f;

            var img = btnTrans.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = cardSprite;
                img.type = Image.Type.Sliced;
                img.color = tint;
                img.enabled = true;
            }

            var label = btnTrans.Find("Label")?.GetComponent<TextMeshProUGUI>();
            if (label != null)
            {
                label.font = font ?? label.font;
                label.fontSize = 15f;
                label.color = Color.white;
                label.alignment = TextAlignmentOptions.MidlineLeft;
                ApplyCleanShadow(label);
                var lRT = label.GetComponent<RectTransform>();
                lRT.anchorMin = Vector2.zero;
                lRT.anchorMax = Vector2.one;
                lRT.offsetMin = new Vector2(20f, 0f);
                lRT.offsetMax = new Vector2(iconSprite != null ? -60f : -20f, 0f);
            }

            if (iconSprite != null)
            {
                var iconGO = btnTrans.Find("ActionIconBadge")?.gameObject;
                if (iconGO == null)
                {
                    iconGO = new GameObject("ActionIconBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    iconGO.transform.SetParent(btnTrans, false);
                }
                var iRT = iconGO.GetComponent<RectTransform>();
                iRT.anchorMin = new Vector2(1f, 0.5f);
                iRT.anchorMax = new Vector2(1f, 0.5f);
                iRT.pivot = new Vector2(1f, 0.5f);
                iRT.anchoredPosition = new Vector2(-16f, 0f);
                iRT.sizeDelta = new Vector2(36f, 36f);

                var iImg = iconGO.GetComponent<Image>();
                iImg.sprite = iconSprite;
                iImg.preserveAspect = true;
                iImg.raycastTarget = false;
                iImg.color = Color.white;
            }
            else
            {
                RemoveChildIfExists(btnTrans, "ActionIconBadge");
            }
        }

        private static void ApplyTopBarUI(GameObject topBar, Sprite capsuleSprite, Sprite coinIcon, Sprite heartIcon, Sprite energyIcon, Sprite progressIcon, TMP_FontAsset font, TMP_FontAsset boldFont)
        {
            var tbRT = topBar.GetComponent<RectTransform>();
            tbRT.anchorMin = new Vector2(0f, 1f);
            tbRT.anchorMax = new Vector2(1f, 1f);
            tbRT.pivot = new Vector2(0.5f, 1f);
            tbRT.anchoredPosition = new Vector2(0f, 0f);
            tbRT.sizeDelta = new Vector2(0f, 60f);

            var topBarImg = topBar.GetComponent<Image>();
            if (topBarImg != null)
            {
                topBarImg.color = new Color(0.05f, 0.07f, 0.12f, 0.74f);
            }

            // Day & Clock (clean text directly on TopBar, no capsule)
            var dayClockTrans = topBar.transform.Find("DayAndClockText");
            if (dayClockTrans != null)
            {
                var dcRT = dayClockTrans.GetComponent<RectTransform>();
                dcRT.anchorMin = new Vector2(0f, 0.5f);
                dcRT.anchorMax = new Vector2(0f, 0.5f);
                dcRT.pivot = new Vector2(0f, 0.5f);
                dcRT.anchoredPosition = new Vector2(28f, 0f);
                dcRT.sizeDelta = new Vector2(230f, 38f);

                var oldTmp = dayClockTrans.GetComponent<TextMeshProUGUI>();
                if (oldTmp != null) Object.DestroyImmediate(oldTmp);

                var dcImg = dayClockTrans.GetComponent<Image>();
                if (dcImg != null)
                {
                    dcImg.enabled = false;
                    dcImg.raycastTarget = false;
                }

                var labelGO = dayClockTrans.Find("Label")?.gameObject;
                if (labelGO == null)
                {
                    labelGO = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                    labelGO.transform.SetParent(dayClockTrans, false);
                }
                var lRT = labelGO.GetComponent<RectTransform>();
                lRT.anchorMin = Vector2.zero;
                lRT.anchorMax = Vector2.one;
                lRT.offsetMin = Vector2.zero;
                lRT.offsetMax = Vector2.zero;

                var labelTmp = labelGO.GetComponent<TextMeshProUGUI>();
                labelTmp.font = boldFont ?? labelTmp.font;
                labelTmp.fontSize = 15f;
                labelTmp.color = new Color(0.96f, 0.97f, 1f);
                labelTmp.alignment = TextAlignmentOptions.MidlineLeft;
                labelTmp.text = "DAY 01 • 08:00 AM";
                ApplyCleanShadow(labelTmp);

                var hudCtrl = Object.FindAnyObjectByType<HUDController>();
                if (hudCtrl != null)
                {
                    var so = new SerializedObject(hudCtrl);
                    so.FindProperty("dayLabel").objectReferenceValue = labelTmp;
                    so.ApplyModifiedProperties();
                }

                var oldBg = dayClockTrans.Find("Bg");
                if (oldBg != null) Object.DestroyImmediate(oldBg.gameObject);
            }

            // PhaseBadge next to Day & Clock (clean text directly on TopBar, no capsule)
            var phaseBadgeTrans = topBar.transform.Find("PhaseBadge");
            if (phaseBadgeTrans != null)
            {
                var pbRT = phaseBadgeTrans.GetComponent<RectTransform>();
                pbRT.anchorMin = new Vector2(0f, 0.5f);
                pbRT.anchorMax = new Vector2(0f, 0.5f);
                pbRT.pivot = new Vector2(0f, 0.5f);
                pbRT.anchoredPosition = new Vector2(250f, 0f);
                pbRT.sizeDelta = new Vector2(130f, 38f);

                var oldTmp = phaseBadgeTrans.GetComponent<TextMeshProUGUI>();
                if (oldTmp != null) Object.DestroyImmediate(oldTmp);

                var pbImg = phaseBadgeTrans.GetComponent<Image>();
                if (pbImg != null)
                {
                    pbImg.enabled = false;
                    pbImg.raycastTarget = false;
                }

                var labelGO = phaseBadgeTrans.Find("Label")?.gameObject;
                if (labelGO == null)
                {
                    labelGO = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                    labelGO.transform.SetParent(phaseBadgeTrans, false);
                }
                var lRT = labelGO.GetComponent<RectTransform>();
                lRT.anchorMin = Vector2.zero;
                lRT.anchorMax = Vector2.one;
                lRT.offsetMin = Vector2.zero;
                lRT.offsetMax = Vector2.zero;

                var labelTmp = labelGO.GetComponent<TextMeshProUGUI>();
                labelTmp.font = boldFont ?? labelTmp.font;
                labelTmp.fontSize = 15f;
                labelTmp.color = new Color(1.0f, 0.88f, 0.35f);
                labelTmp.alignment = TextAlignmentOptions.MidlineLeft;
                labelTmp.text = "MORNING";
                ApplyCleanShadow(labelTmp);

                var hudCtrl = Object.FindAnyObjectByType<HUDController>();
                if (hudCtrl != null)
                {
                    var so = new SerializedObject(hudCtrl);
                    so.FindProperty("phaseBadge").objectReferenceValue = labelTmp;
                    so.ApplyModifiedProperties();
                }

                var oldBg = phaseBadgeTrans.Find("Bg");
                if (oldBg != null) Object.DestroyImmediate(oldBg.gameObject);
            }

            // Stats Panel on right (Money text + Save/Load button; other stats live in StatusDrawer)
            var statsPanel = topBar.transform.Find("StatsPanel");
            if (statsPanel != null)
            {
                var spRT = statsPanel.GetComponent<RectTransform>();
                spRT.anchorMin = new Vector2(1f, 0.5f);
                spRT.anchorMax = new Vector2(1f, 0.5f);
                spRT.pivot = new Vector2(1f, 0.5f);
                spRT.anchoredPosition = new Vector2(-24f, 0f);
                spRT.sizeDelta = new Vector2(300f, 42f);

                var hlg = statsPanel.GetComponent<HorizontalLayoutGroup>();
                if (hlg == null) hlg = statsPanel.gameObject.AddComponent<HorizontalLayoutGroup>();
                hlg.spacing = 14f;
                hlg.childAlignment = TextAnchor.MiddleRight;
                hlg.childControlWidth = false;
                hlg.childControlHeight = false;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;

                StyleStatPill(statsPanel.Find("MoneyText"), null, null, Color.clear, new Color(1f, 0.86f, 0.38f), boldFont, 110f, "moneyLabel");

                // Dedicated Save/Load button on TopBar (cleanly accessible, out of StatusDrawer)
                var saveBtnGO = statsPanel.Find("Btn_TopSaveLoad")?.gameObject;
                if (saveBtnGO == null)
                {
                    saveBtnGO = new GameObject("Btn_TopSaveLoad", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                    saveBtnGO.transform.SetParent(statsPanel, false);
                }
                saveBtnGO.SetActive(true);
                saveBtnGO.transform.SetAsLastSibling();
                var sbRT = saveBtnGO.GetComponent<RectTransform>();
                sbRT.sizeDelta = new Vector2(128f, 36f);
                var sbImg = saveBtnGO.GetComponent<Image>();
                sbImg.sprite = capsuleSprite;
                sbImg.type = Image.Type.Sliced;
                sbImg.color = new Color(0.22f, 0.36f, 0.58f, 0.96f);
                var sbBtn = saveBtnGO.GetComponent<Button>();
                sbBtn.targetGraphic = sbImg;

                var sbLblGO = saveBtnGO.transform.Find("Label")?.gameObject;
                if (sbLblGO == null)
                {
                    sbLblGO = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                    sbLblGO.transform.SetParent(saveBtnGO.transform, false);
                }
                var sbLblRT = sbLblGO.GetComponent<RectTransform>();
                sbLblRT.anchorMin = Vector2.zero;
                sbLblRT.anchorMax = Vector2.one;
                sbLblRT.offsetMin = Vector2.zero;
                sbLblRT.offsetMax = Vector2.zero;
                var sbTmp = sbLblGO.GetComponent<TextMeshProUGUI>();
                sbTmp.font = boldFont ?? sbTmp.font;
                sbTmp.fontSize = 13.5f;
                sbTmp.color = Color.white;
                sbTmp.alignment = TextAlignmentOptions.Center;
                sbTmp.text = "เซฟ / โหลด";
                sbTmp.raycastTarget = false;

                var hudCtrlSave = Object.FindAnyObjectByType<HUDController>();
                if (hudCtrlSave != null)
                {
                    var soSave = new SerializedObject(hudCtrlSave);
                    soSave.FindProperty("saveLoadMenuButton").objectReferenceValue = sbBtn;
                    soSave.ApplyModifiedProperties();
                }

                string[] movedToDrawer = { "AffectionText", "DevFatigueText", "ProgressText", "TrustText", "HeroFatigueText" };
                foreach (var childName in movedToDrawer)
                {
                    var child = statsPanel.Find(childName);
                    if (child != null) child.gameObject.SetActive(false);
                }
            }
        }

        private static void StyleStatPill(Transform statTrans, Sprite capsuleSprite, Sprite iconSprite, Color borderTint, Color textColor, TMP_FontAsset font, float width, string hudPropName)
        {
            if (statTrans == null) return;
            statTrans.gameObject.SetActive(true);

            var rt = statTrans.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(width, 36f);

            var oldTmp = statTrans.GetComponent<TextMeshProUGUI>();
            string currentText = oldTmp != null ? oldTmp.text : "";
            if (oldTmp != null) Object.DestroyImmediate(oldTmp);

            var img = statTrans.GetComponent<Image>();
            if (capsuleSprite != null)
            {
                if (img == null) img = statTrans.gameObject.AddComponent<Image>();
                img.sprite = capsuleSprite;
                img.type = Image.Type.Sliced;
                img.color = borderTint;
                img.raycastTarget = false;
                img.enabled = true;
            }
            else if (img != null)
            {
                img.enabled = false;
                img.raycastTarget = false;
            }

            var labelGO = statTrans.Find("Label")?.gameObject;
            if (labelGO == null)
            {
                labelGO = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                labelGO.transform.SetParent(statTrans, false);
            }
            var lRT = labelGO.GetComponent<RectTransform>();
            lRT.anchorMin = Vector2.zero;
            lRT.anchorMax = Vector2.one;
            lRT.offsetMin = new Vector2(iconSprite != null ? 34f : 4f, 0f);
            lRT.offsetMax = new Vector2(iconSprite != null ? -6f : -4f, 0f);

            var labelTmp = labelGO.GetComponent<TextMeshProUGUI>();
            labelTmp.font = font ?? labelTmp.font;
            labelTmp.fontSize = capsuleSprite != null ? 13.5f : 16f;
            labelTmp.color = textColor;
            labelTmp.alignment = iconSprite != null ? TextAlignmentOptions.MidlineLeft : (capsuleSprite != null ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineRight);
            if (!string.IsNullOrEmpty(currentText)) labelTmp.text = currentText;
            ApplyCleanShadow(labelTmp);

            if (!string.IsNullOrEmpty(hudPropName))
            {
                var hudCtrl = Object.FindAnyObjectByType<HUDController>();
                if (hudCtrl != null)
                {
                    var so = new SerializedObject(hudCtrl);
                    var prop = so.FindProperty(hudPropName);
                    if (prop != null) prop.objectReferenceValue = labelTmp;
                    so.ApplyModifiedProperties();
                }
            }

            if (iconSprite != null)
            {
                var iconGO = statTrans.Find("StatIcon")?.gameObject;
                if (iconGO == null)
                {
                    iconGO = new GameObject("StatIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    iconGO.transform.SetParent(statTrans, false);
                }
                var iRT = iconGO.GetComponent<RectTransform>();
                iRT.anchorMin = new Vector2(0f, 0.5f);
                iRT.anchorMax = new Vector2(0f, 0.5f);
                iRT.pivot = new Vector2(0f, 0.5f);
                iRT.anchoredPosition = new Vector2(10f, 0f);
                iRT.sizeDelta = new Vector2(20f, 20f);

                var iImg = iconGO.GetComponent<Image>();
                iImg.sprite = iconSprite;
                iImg.preserveAspect = true;
                iImg.raycastTarget = false;
                iImg.color = Color.white;
            }
            else
            {
                RemoveChildIfExists(statTrans, "StatIcon");
            }

            var oldBg = statTrans.Find("Bg");
            if (oldBg != null) Object.DestroyImmediate(oldBg.gameObject);
        }

        private static Sprite[] LoadCondoEveningNightSprites()
        {
            var guids = AssetDatabase.FindAssets("t:Sprite", new[] { "Assets/_Project/Art/Environment/Condo" });
            var paths = new System.Collections.Generic.List<string>();
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.EndsWith("_F3_Evening.png", System.StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith("_F4_Night.png", System.StringComparison.OrdinalIgnoreCase))
                {
                    paths.Add(path);
                }
            }
            paths.Sort(System.StringComparer.OrdinalIgnoreCase);

            var sprites = new System.Collections.Generic.List<Sprite>(paths.Count);
            foreach (var path in paths)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite != null) sprites.Add(sprite);
            }
            return sprites.ToArray();
        }

        private static void ApplyDailySummaryUI(DailySummaryUI dailySummary, Sprite polaroidCardSprite, Sprite[] roomPhotoSprites, Sprite stampSprite, Sprite capsuleFillSprite, TMP_FontAsset font, TMP_FontAsset boldFont)
        {
            var modalBox = dailySummary.transform.Find("ModalBox");
            if (modalBox == null) return;

            var mRT = modalBox.GetComponent<RectTransform>();
            mRT.anchorMin = new Vector2(0.5f, 0.5f);
            mRT.anchorMax = new Vector2(0.5f, 0.5f);
            mRT.pivot = new Vector2(0.5f, 0.5f);
            mRT.anchoredPosition = new Vector2(0f, 30f);
            mRT.sizeDelta = new Vector2(490f, 630f);
            mRT.localEulerAngles = new Vector3(0, 0, -5f);

            var mImg = modalBox.GetComponent<Image>();
            if (mImg != null)
            {
                mImg.sprite = polaroidCardSprite;
                mImg.type = Image.Type.Sliced;
                mImg.color = Color.white;
            }

            // Masked Polaroid photo frame inside ModalBox
            var frameGO = modalBox.Find("PolaroidPhotoFrame")?.gameObject;
            if (frameGO == null)
            {
                frameGO = new GameObject("PolaroidPhotoFrame", typeof(RectTransform), typeof(RectMask2D));
                frameGO.transform.SetParent(modalBox, false);
            }
            frameGO.transform.SetAsFirstSibling();
            var fRT = frameGO.GetComponent<RectTransform>();
            fRT.anchorMin = new Vector2(0.5f, 1f);
            fRT.anchorMax = new Vector2(0.5f, 1f);
            fRT.pivot = new Vector2(0.5f, 1f);
            fRT.anchoredPosition = new Vector2(0f, -28f);
            fRT.sizeDelta = new Vector2(434f, 350f);
            if (frameGO.GetComponent<RectMask2D>() == null) frameGO.AddComponent<RectMask2D>();

            var legacyPhoto = modalBox.Find("PolaroidPhoto");
            var photoGO = frameGO.transform.Find("PolaroidPhoto")?.gameObject;
            if (photoGO == null && legacyPhoto != null)
            {
                legacyPhoto.SetParent(frameGO.transform, false);
                photoGO = legacyPhoto.gameObject;
            }
            else if (legacyPhoto != null)
            {
                Object.DestroyImmediate(legacyPhoto.gameObject);
            }
            if (photoGO == null)
            {
                photoGO = new GameObject("PolaroidPhoto", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(AspectRatioFitter));
                photoGO.transform.SetParent(frameGO.transform, false);
            }

            var defaultPhoto = (roomPhotoSprites != null && roomPhotoSprites.Length > 0) ? roomPhotoSprites[0] : null;
            var pRT = photoGO.GetComponent<RectTransform>();
            pRT.anchorMin = new Vector2(0.5f, 0.5f);
            pRT.anchorMax = new Vector2(0.5f, 0.5f);
            pRT.pivot = new Vector2(0.5f, 0.5f);
            pRT.anchoredPosition = Vector2.zero;
            pRT.sizeDelta = Vector2.zero;

            var pImg = photoGO.GetComponent<Image>();
            pImg.sprite = defaultPhoto;
            pImg.preserveAspect = true;

            var pFitter = photoGO.GetComponent<AspectRatioFitter>();
            if (pFitter == null) pFitter = photoGO.AddComponent<AspectRatioFitter>();
            pFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            pFitter.aspectRatio = (defaultPhoto != null && defaultPhoto.rect.height > 0f)
                ? defaultPhoto.rect.width / defaultPhoto.rect.height
                : 16f / 9f;

            var so = new SerializedObject(dailySummary);
            var photoProp = so.FindProperty("polaroidPhotoImage");
            if (photoProp != null) photoProp.objectReferenceValue = pImg;
            var roomSpritesProp = so.FindProperty("randomRoomSprites");
            if (roomSpritesProp != null && roomPhotoSprites != null)
            {
                roomSpritesProp.arraySize = roomPhotoSprites.Length;
                for (int i = 0; i < roomPhotoSprites.Length; i++)
                {
                    roomSpritesProp.GetArrayElementAtIndex(i).objectReferenceValue = roomPhotoSprites[i];
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            // Stamp object
            var stampGO = modalBox.Find("StampComplete")?.gameObject;
            if (stampGO == null)
            {
                stampGO = new GameObject("StampComplete", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                stampGO.transform.SetParent(modalBox, false);
            }
            stampGO.transform.SetAsLastSibling();
            stampGO.SetActive(false);
            var sRT = stampGO.GetComponent<RectTransform>();
            sRT.anchorMin = new Vector2(1f, 0f);
            sRT.anchorMax = new Vector2(1f, 0f);
            sRT.pivot = new Vector2(0.5f, 0.5f);
            sRT.anchoredPosition = new Vector2(-42f, 95f);
            sRT.sizeDelta = new Vector2(120f, 120f);
            sRT.localEulerAngles = new Vector3(0, 0, -12f);
            var sImg = stampGO.GetComponent<Image>();
            sImg.sprite = stampSprite;
            sImg.preserveAspect = true;
            sImg.raycastTarget = false;
            sImg.color = new Color(0.85f, 0.22f, 0.26f, 0.90f);

            var sTextGO = stampGO.transform.Find("StampText")?.gameObject;
            if (sTextGO == null)
            {
                sTextGO = new GameObject("StampText", typeof(RectTransform), typeof(TextMeshProUGUI));
                sTextGO.transform.SetParent(stampGO.transform, false);
            }
            var stRT = sTextGO.GetComponent<RectTransform>();
            stRT.anchorMin = Vector2.zero;
            stRT.anchorMax = Vector2.one;
            stRT.offsetMin = Vector2.zero;
            stRT.offsetMax = Vector2.zero;
            var stTmp = sTextGO.GetComponent<TextMeshProUGUI>();
            stTmp.font = boldFont ?? stTmp.font;
            stTmp.fontSize = 11f;
            stTmp.color = new Color(0.85f, 0.22f, 0.26f, 0.92f);
            stTmp.alignment = TextAlignmentOptions.Center;
            stTmp.text = "<b>DAY COMPLETED\nPASSED</b>";

            // TitleText - hide for clean polaroid
            var title = modalBox.Find("TitleText")?.GetComponent<TextMeshProUGUI>();
            if (title != null) title.gameObject.SetActive(false);

            // Close button
            var closeBtn = modalBox.Find("Btn_CloseX");
            if (closeBtn != null) closeBtn.gameObject.SetActive(false);

            // RowsContainer on bottom white margin
            var rowsContainer = modalBox.Find("RowsContainer");
            if (rowsContainer != null)
            {
                var rRT = rowsContainer.GetComponent<RectTransform>();
                rRT.anchorMin = new Vector2(0.5f, 0f);
                rRT.anchorMax = new Vector2(0.5f, 0f);
                rRT.pivot = new Vector2(0.5f, 0f);
                rRT.anchoredPosition = new Vector2(-18f, 28f);
                rRT.sizeDelta = new Vector2(390f, 205f);

                var rImg = rowsContainer.GetComponent<Image>();
                if (rImg != null) rImg.enabled = false;

                var vlg = rowsContainer.GetComponent<VerticalLayoutGroup>();
                if (vlg == null) vlg = rowsContainer.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.childControlWidth = true;
                vlg.childForceExpandWidth = true;
                vlg.childControlHeight = false;
                vlg.childForceExpandHeight = false;
                vlg.spacing = 6f;
                vlg.padding = new RectOffset(16, 16, 4, 4);

                foreach (Transform row in rowsContainer)
                {
                    var rowImg = row.GetComponent<Image>();
                    if (rowImg != null) rowImg.enabled = false;

                    var rowRT = row.GetComponent<RectTransform>();
                    if (rowRT != null) rowRT.sizeDelta = new Vector2(400f, 42f);

                    var le = row.GetComponent<LayoutElement>();
                    if (le == null) le = row.gameObject.AddComponent<LayoutElement>();
                    le.preferredHeight = 42f;
                    le.preferredWidth = 402f;

                    var label = row.Find("LeftLabel")?.GetComponent<TextMeshProUGUI>();
                    if (label != null)
                    {
                        var lRT = label.GetComponent<RectTransform>();
                        lRT.anchorMin = new Vector2(0f, 0f);
                        lRT.anchorMax = new Vector2(0.68f, 1f);
                        lRT.offsetMin = Vector2.zero;
                        lRT.offsetMax = Vector2.zero;

                        label.font = font ?? label.font;
                        label.fontSize = 13.5f;
                        label.color = new Color(0.20f, 0.22f, 0.28f);
                        label.alignment = TextAlignmentOptions.MidlineLeft;
                    }

                    var badge = row.Find("RightBadge")?.GetComponent<TextMeshProUGUI>();
                    if (badge != null)
                    {
                        var bRT = badge.GetComponent<RectTransform>();
                        bRT.anchorMin = new Vector2(0.68f, 0f);
                        bRT.anchorMax = new Vector2(1f, 1f);
                        bRT.offsetMin = Vector2.zero;
                        bRT.offsetMax = Vector2.zero;

                        badge.font = boldFont ?? badge.font;
                        badge.fontSize = 14f;
                        badge.alignment = TextAlignmentOptions.MidlineRight;
                    }
                }
            }

            // Btn_WakeUp
            var wakeUp = modalBox.Find("Btn_WakeUp");
            if (wakeUp != null)
            {
                var wRT = wakeUp.GetComponent<RectTransform>();
                wRT.anchorMin = new Vector2(0.5f, 0f);
                wRT.anchorMax = new Vector2(0.5f, 0f);
                wRT.pivot = new Vector2(0.5f, 1f);
                wRT.anchoredPosition = new Vector2(0f, -22f);
                wRT.sizeDelta = new Vector2(380f, 54f);
                wRT.localEulerAngles = Vector3.zero;

                var wImg = wakeUp.GetComponent<Image>();
                if (wImg != null)
                {
                    wImg.sprite = capsuleFillSprite;
                    wImg.type = Image.Type.Sliced;
                    wImg.color = new Color(1.00f, 0.85f, 0.42f, 1f);
                }

                var wTmp = wakeUp.GetComponentInChildren<TextMeshProUGUI>();
                if (wTmp != null)
                {
                    wTmp.font = boldFont ?? wTmp.font;
                    wTmp.text = "<b>WAKE UP & START NEXT DAY</b>";
                    wTmp.fontSize = 15f;
                    wTmp.color = new Color(0.38f, 0.18f, 0.02f, 1f);
                }
            }
        }

        private static void BuildPureYarnDialogueUI(Transform hudCanvas, Sprite dialogueBoxSprite, Sprite nametagSprite, Sprite chevronSprite, TMP_FontAsset font, TMP_FontAsset boldFont)
        {
            // Remove legacy DialogueContainer and old YarnDialogueOverlay if rebuilding
            var oldLegacy = hudCanvas.Find("DialogueContainer");
            if (oldLegacy != null) Object.DestroyImmediate(oldLegacy.gameObject);
            var oldOverlay = hudCanvas.Find("YarnDialogueOverlay");
            if (oldOverlay != null) Object.DestroyImmediate(oldOverlay.gameObject);

            // Root Overlay (Fullscreen)
            var rootGO = new GameObject("YarnDialogueOverlay", typeof(RectTransform), typeof(CanvasGroup), typeof(CCYarnDialogueUI));
            rootGO.transform.SetParent(hudCanvas, false);
            rootGO.transform.SetAsLastSibling();
            var rootRT = rootGO.GetComponent<RectTransform>();
            rootRT.anchorMin = Vector2.zero;
            rootRT.anchorMax = Vector2.one;
            rootRT.offsetMin = Vector2.zero;
            rootRT.offsetMax = Vector2.zero;

            var rootCG = rootGO.GetComponent<CanvasGroup>();
            rootCG.alpha = 0f;
            rootCG.blocksRaycasts = false;
            rootCG.interactable = false;

            // 1. Optional Event CG Overlay (Behind Dialogue Box)
            var cgRoot = new GameObject("EventIllustrationOverlay", typeof(RectTransform), typeof(Image));
            cgRoot.transform.SetParent(rootGO.transform, false);
            var cgRT = cgRoot.GetComponent<RectTransform>();
            cgRT.anchorMin = Vector2.zero;
            cgRT.anchorMax = Vector2.one;
            cgRT.offsetMin = Vector2.zero;
            cgRT.offsetMax = Vector2.zero;
            var cgDim = cgRoot.GetComponent<Image>();
            cgDim.color = new Color(0.03f, 0.05f, 0.1f, 0.72f);
            cgDim.raycastTarget = false;

            var cgImgGO = new GameObject("CGImage", typeof(RectTransform), typeof(Image));
            cgImgGO.transform.SetParent(cgRoot.transform, false);
            var cgImgRT = cgImgGO.GetComponent<RectTransform>();
            cgImgRT.anchorMin = Vector2.zero;
            cgImgRT.anchorMax = Vector2.one;
            cgImgRT.offsetMin = Vector2.zero;
            cgImgRT.offsetMax = Vector2.zero;
            var cgImg = cgImgGO.GetComponent<Image>();
            cgImg.preserveAspect = true;
            cgImg.raycastTarget = false;
            cgRoot.SetActive(false);

            // 2. Fullscreen ScreenAdvanceButton (Locks all clicks outside dialogue & advances text)
            var advGO = new GameObject("ScreenAdvanceButton", typeof(RectTransform), typeof(Image), typeof(Button));
            advGO.transform.SetParent(rootGO.transform, false);
            var advRT = advGO.GetComponent<RectTransform>();
            advRT.anchorMin = Vector2.zero;
            advRT.anchorMax = Vector2.one;
            advRT.offsetMin = Vector2.zero;
            advRT.offsetMax = Vector2.zero;
            var advImg = advGO.GetComponent<Image>();
            advImg.color = new Color(0f, 0f, 0f, 0.001f);
            advImg.raycastTarget = true;
            var advBtn = advGO.GetComponent<Button>();
            advBtn.transition = Selectable.Transition.None;

            // 3. Dialogue Box Container (Option C Full-Width Edge-to-Edge)
            var boxGO = new GameObject("DialogueBoxContainer", typeof(RectTransform), typeof(Image));
            boxGO.transform.SetParent(rootGO.transform, false);
            var bRT = boxGO.GetComponent<RectTransform>();
            bRT.anchorMin = new Vector2(0f, 0f);
            bRT.anchorMax = new Vector2(1f, 0f);
            bRT.pivot = new Vector2(0.5f, 0f);
            bRT.offsetMin = new Vector2(0f, 0f);
            bRT.offsetMax = new Vector2(0f, 290f);
            var bImg = boxGO.GetComponent<Image>();
            bImg.sprite = dialogueBoxSprite;
            bImg.type = Image.Type.Sliced;
            bImg.color = Color.white;
            bImg.raycastTarget = false;

            // Speaker Nameplate Pill
            var spkGO = new GameObject("SpeakerNamePill", typeof(RectTransform), typeof(Image));
            spkGO.transform.SetParent(boxGO.transform, false);
            var sRT = spkGO.GetComponent<RectTransform>();
            sRT.anchorMin = new Vector2(0f, 1f);
            sRT.anchorMax = new Vector2(0f, 1f);
            sRT.pivot = new Vector2(0f, 0.5f);
            sRT.anchoredPosition = new Vector2(48f, 0f);
            sRT.sizeDelta = new Vector2(360f, 58f);
            var sImg = spkGO.GetComponent<Image>();
            sImg.sprite = nametagSprite;
            sImg.type = Image.Type.Sliced;
            sImg.color = new Color(0.84f, 0.31f, 0.54f, 0.98f);
            sImg.raycastTarget = false;

            var spkTxtGO = new GameObject("SpeakerNameText", typeof(RectTransform), typeof(TextMeshProUGUI));
            spkTxtGO.transform.SetParent(spkGO.transform, false);
            var stRT = spkTxtGO.GetComponent<RectTransform>();
            stRT.anchorMin = Vector2.zero;
            stRT.anchorMax = Vector2.one;
            stRT.offsetMin = Vector2.zero;
            stRT.offsetMax = Vector2.zero;
            var spkTMP = spkTxtGO.GetComponent<TextMeshProUGUI>();
            spkTMP.font = boldFont ?? spkTMP.font;
            spkTMP.fontSize = 25f;
            spkTMP.color = Color.white;
            spkTMP.alignment = TextAlignmentOptions.Center;
            spkTMP.text = "เนวี่";
            spkTMP.raycastTarget = false;

            // Decorative Brush Icon (matches Prologue Option C)
            var brushSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/Dialogue/dialogue_icon_brush.png");
            if (brushSprite != null)
            {
                var brushGO = new GameObject("BrushIcon", typeof(RectTransform), typeof(Image));
                brushGO.transform.SetParent(boxGO.transform, false);
                var brRT = brushGO.GetComponent<RectTransform>();
                brRT.anchorMin = new Vector2(1f, 1f);
                brRT.anchorMax = new Vector2(1f, 1f);
                brRT.pivot = new Vector2(1f, 1f);
                brRT.anchoredPosition = new Vector2(-32f, -18f);
                brRT.sizeDelta = new Vector2(44f, 44f);
                var brImg = brushGO.GetComponent<Image>();
                brImg.sprite = brushSprite;
                brImg.preserveAspect = true;
                brImg.color = new Color(1f, 1f, 1f, 0.85f);
                brImg.raycastTarget = false;
            }

            // Dialogue Content Text
            var txtGO = new GameObject("DialogueContentText", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGO.transform.SetParent(boxGO.transform, false);
            var tRT = txtGO.GetComponent<RectTransform>();
            tRT.anchorMin = Vector2.zero;
            tRT.anchorMax = Vector2.one;
            tRT.offsetMin = new Vector2(64f, 64f);
            tRT.offsetMax = new Vector2(-100f, -44f);
            var contentTMP = txtGO.GetComponent<TextMeshProUGUI>();
            contentTMP.font = font ?? contentTMP.font;
            contentTMP.fontSize = 30f;
            contentTMP.lineSpacing = 14f;
            contentTMP.color = new Color(0.11f, 0.14f, 0.22f, 1f);
            contentTMP.alignment = TextAlignmentOptions.TopLeft;
            contentTMP.text = "";
            contentTMP.raycastTarget = false;
            var nurse = txtGO.AddComponent<ThaiTextNurse>();
            nurse.IsTokenize = true;

            // Chevron ">" Indicator
            var chevGO = new GameObject("ChevronIndicator", typeof(RectTransform), typeof(Image));
            chevGO.transform.SetParent(boxGO.transform, false);
            var cRT = chevGO.GetComponent<RectTransform>();
            cRT.anchorMin = new Vector2(1f, 0f);
            cRT.anchorMax = new Vector2(1f, 0f);
            cRT.pivot = new Vector2(1f, 0f);
            cRT.anchoredPosition = new Vector2(-44f, 68f);
            cRT.sizeDelta = new Vector2(34f, 34f);
            var chevImg = chevGO.GetComponent<Image>();
            chevImg.sprite = chevronSprite;
            chevImg.preserveAspect = true;
            chevImg.color = new Color(0.14f, 0.22f, 0.39f, 0.9f);
            chevImg.raycastTarget = false;

            // 4. Bottom Utility Bar (Exact match with Prologue: AUTO / SKIP / LOG / SAVE / LOAD / SETTING)
            var barGO = new GameObject("BottomUtilityBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            barGO.transform.SetParent(rootGO.transform, false);
            var barRT = barGO.GetComponent<RectTransform>();
            barRT.anchorMin = new Vector2(1f, 0f);
            barRT.anchorMax = new Vector2(1f, 0f);
            barRT.pivot = new Vector2(1f, 0f);
            barRT.anchoredPosition = new Vector2(-48f, 14f);
            barRT.sizeDelta = new Vector2(680f, 36f);
            var barHlg = barGO.GetComponent<HorizontalLayoutGroup>();
            barHlg.spacing = 8f;
            barHlg.childAlignment = TextAnchor.MiddleRight;
            barHlg.childControlWidth = true;
            barHlg.childControlHeight = true;
            barHlg.childForceExpandWidth = true;
            barHlg.childForceExpandHeight = true;

            var autoBtn = CreateDialogueUtilityButton(barGO.transform, "AutoButton", "AUTO", nametagSprite, boldFont, out var autoImg, out var autoTMP);
            var skipBtn = CreateDialogueUtilityButton(barGO.transform, "SkipButton", "SKIP", nametagSprite, boldFont, out _, out _);
            var logBtn = CreateDialogueUtilityButton(barGO.transform, "LogButton", "LOG", nametagSprite, boldFont, out _, out _);
            var saveBtn = CreateDialogueUtilityButton(barGO.transform, "SaveButton", "SAVE", nametagSprite, boldFont, out _, out _);
            var loadBtn = CreateDialogueUtilityButton(barGO.transform, "LoadButton", "LOAD", nametagSprite, boldFont, out _, out _);
            var settingBtn = CreateDialogueUtilityButton(barGO.transform, "SettingButton", "SETTING", nametagSprite, boldFont, out _, out _);

            // 4.1 Log Modal (matches Prologue)
            var logModalGO = CreateDialogueLogModal(rootGO.transform, dialogueBoxSprite, nametagSprite, font, boldFont, out var logContentTMP, out var logScrollRect, out var logCloseBtn);
            // 4.2 Setting Modal (matches Prologue)
            var settingModalGO = CreateDialogueSettingModal(rootGO.transform, dialogueBoxSprite, nametagSprite, font, boldFont, out var typingSlider, out var typingValTMP, out var autoSlider, out var autoValTMP, out var settingCloseBtn);

            // 5. Wire MainGameYarnSystem (DialogueRunner + CCYarnDialogueUI)
            var yarnProject = AssetDatabase.LoadAssetAtPath<YarnProject>("Assets/_Project/Narrative/CC_Narrative.yarnproject");
            var existingRunner = Object.FindAnyObjectByType<DialogueRunner>(FindObjectsInactive.Include);
            GameObject yarnGO = existingRunner != null ? existingRunner.gameObject : null;
            if (yarnGO == null)
            {
                yarnGO = new GameObject("MainGameYarnSystem", typeof(DialogueRunner), typeof(InMemoryVariableStorage), typeof(BuiltinLocalisedLineProvider));
                yarnGO.transform.SetParent(hudCanvas, false);
            }

            var runner = yarnGO.GetComponent<DialogueRunner>();
            if (!yarnGO.TryGetComponent<InMemoryVariableStorage>(out var varStorage))
                varStorage = yarnGO.AddComponent<InMemoryVariableStorage>();
            var lineProvider = yarnGO.GetComponent<LineProviderBehaviour>();
            if (lineProvider == null)
                lineProvider = yarnGO.AddComponent<BuiltinLocalisedLineProvider>();

            var yarnUI = rootGO.GetComponent<CCYarnDialogueUI>();
            var sRunner = new SerializedObject(runner);
            if (yarnProject != null) sRunner.FindProperty("yarnProject").objectReferenceValue = yarnProject;
            sRunner.FindProperty("variableStorage").objectReferenceValue = varStorage;
            sRunner.FindProperty("lineProvider").objectReferenceValue = lineProvider;
            sRunner.FindProperty("autoStart").boolValue = false;
            var presentersProp = sRunner.FindProperty("dialoguePresenters");
            if (presentersProp != null)
            {
                presentersProp.arraySize = 1;
                presentersProp.GetArrayElementAtIndex(0).objectReferenceValue = yarnUI;
            }
            sRunner.ApplyModifiedProperties();

            var sUI = new SerializedObject(yarnUI);
            sUI.FindProperty("dialogueRunner").objectReferenceValue = runner;
            if (yarnProject != null) sUI.FindProperty("yarnProject").objectReferenceValue = yarnProject;
            sUI.FindProperty("dialogueRootCanvasGroup").objectReferenceValue = rootCG;
            sUI.FindProperty("speakerNamePillImage").objectReferenceValue = sImg;
            sUI.FindProperty("speakerNameText").objectReferenceValue = spkTMP;
            sUI.FindProperty("dialogueContentText").objectReferenceValue = contentTMP;
            sUI.FindProperty("chevronIndicator").objectReferenceValue = chevGO;
            sUI.FindProperty("screenAdvanceButton").objectReferenceValue = advBtn;
            sUI.FindProperty("illustrationOverlayRoot").objectReferenceValue = cgRoot;
            sUI.FindProperty("illustrationImage").objectReferenceValue = cgImg;

            // Populate Story CG Library (CG1, CG2 M/F, CG3)
            var storyCGsProp = sUI.FindProperty("storyCGs");
            if (storyCGsProp != null)
            {
                storyCGsProp.arraySize = 3;
                var cg1 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/CG/CG1.png");
                var cg2m = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/CG/CG2M.png");
                var cg2f = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/CG/CG2F.png");
                var cg3 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/CG/CG3.png");

                var e0 = storyCGsProp.GetArrayElementAtIndex(0);
                e0.FindPropertyRelative("cgId").stringValue = "CG1";
                e0.FindPropertyRelative("maleSprite").objectReferenceValue = cg1;
                e0.FindPropertyRelative("femaleSprite").objectReferenceValue = cg1;

                var e1 = storyCGsProp.GetArrayElementAtIndex(1);
                e1.FindPropertyRelative("cgId").stringValue = "CG2";
                e1.FindPropertyRelative("maleSprite").objectReferenceValue = cg2m;
                e1.FindPropertyRelative("femaleSprite").objectReferenceValue = cg2f;

                var e2 = storyCGsProp.GetArrayElementAtIndex(2);
                e2.FindPropertyRelative("cgId").stringValue = "CG3";
                e2.FindPropertyRelative("maleSprite").objectReferenceValue = cg3;
                e2.FindPropertyRelative("femaleSprite").objectReferenceValue = cg3;
            }

            sUI.FindProperty("autoPlayButton").objectReferenceValue = autoBtn;
            sUI.FindProperty("autoPlayButtonImage").objectReferenceValue = autoImg;
            sUI.FindProperty("autoPlayButtonText").objectReferenceValue = autoTMP;
            sUI.FindProperty("skipDialogueButton").objectReferenceValue = skipBtn;
            sUI.FindProperty("logButton").objectReferenceValue = logBtn;
            sUI.FindProperty("saveButton").objectReferenceValue = saveBtn;
            sUI.FindProperty("loadButton").objectReferenceValue = loadBtn;
            sUI.FindProperty("settingButton").objectReferenceValue = settingBtn;
            sUI.FindProperty("logModalRoot").objectReferenceValue = logModalGO;
            sUI.FindProperty("logContentText").objectReferenceValue = logContentTMP;
            sUI.FindProperty("logScrollRect").objectReferenceValue = logScrollRect;
            sUI.FindProperty("logCloseButton").objectReferenceValue = logCloseBtn;
            sUI.FindProperty("settingModalRoot").objectReferenceValue = settingModalGO;
            sUI.FindProperty("typingSpeedSlider").objectReferenceValue = typingSlider;
            sUI.FindProperty("typingSpeedValueText").objectReferenceValue = typingValTMP;
            sUI.FindProperty("autoDelaySlider").objectReferenceValue = autoSlider;
            sUI.FindProperty("autoDelayValueText").objectReferenceValue = autoValTMP;
            sUI.FindProperty("settingCloseButton").objectReferenceValue = settingCloseBtn;
            sUI.ApplyModifiedProperties();
        }

        private static Button CreateDialogueUtilityButton(Transform parent, string name, string label, Sprite pillSprite, TMP_FontAsset boldFont, out Image btnImg, out TextMeshProUGUI btnTMP)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            btnImg = go.GetComponent<Image>();
            btnImg.sprite = pillSprite;
            btnImg.type = Image.Type.Sliced;
            btnImg.color = new Color(0.16f, 0.24f, 0.38f, 0.92f);
            btnImg.raycastTarget = true;

            var txtGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGO.transform.SetParent(go.transform, false);
            var tRT = txtGO.GetComponent<RectTransform>();
            tRT.anchorMin = Vector2.zero;
            tRT.anchorMax = Vector2.one;
            tRT.offsetMin = Vector2.zero;
            tRT.offsetMax = Vector2.zero;
            btnTMP = txtGO.GetComponent<TextMeshProUGUI>();
            btnTMP.font = boldFont ?? btnTMP.font;
            btnTMP.fontSize = 14f;
            btnTMP.color = Color.white;
            btnTMP.alignment = TextAlignmentOptions.Center;
            btnTMP.text = label;
            btnTMP.raycastTarget = false;
            return go.GetComponent<Button>();
        }

        private static GameObject CreateDialogueLogModal(Transform parent, Sprite frameSprite, Sprite pillSprite, TMP_FontAsset font, TMP_FontAsset boldFont, out TextMeshProUGUI contentTMP, out ScrollRect scrollRect, out Button closeBtn)
        {
            var modal = new GameObject("LogModal", typeof(RectTransform), typeof(Image));
            modal.transform.SetParent(parent, false);
            var mRT = modal.GetComponent<RectTransform>();
            mRT.anchorMin = Vector2.zero;
            mRT.anchorMax = Vector2.one;
            mRT.offsetMin = Vector2.zero;
            mRT.offsetMax = Vector2.zero;
            modal.GetComponent<Image>().color = new Color(0.04f, 0.06f, 0.12f, 0.78f);

            var card = new GameObject("LogCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(modal.transform, false);
            var cRT = card.GetComponent<RectTransform>();
            cRT.anchorMin = new Vector2(0.5f, 0.5f);
            cRT.anchorMax = new Vector2(0.5f, 0.5f);
            cRT.sizeDelta = new Vector2(1060f, 680f);
            var cImg = card.GetComponent<Image>();
            cImg.sprite = frameSprite;
            cImg.type = Image.Type.Sliced;
            cImg.color = Color.white;

            var titleGO = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGO.transform.SetParent(card.transform, false);
            var tRT = titleGO.GetComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0f, 1f);
            tRT.anchorMax = new Vector2(1f, 1f);
            tRT.pivot = new Vector2(0.5f, 1f);
            tRT.anchoredPosition = new Vector2(0f, -24f);
            tRT.sizeDelta = new Vector2(-120f, 44f);
            var tTMP = titleGO.GetComponent<TextMeshProUGUI>();
            tTMP.font = boldFont ?? tTMP.font;
            tTMP.fontSize = 26f;
            tTMP.color = new Color(0.11f, 0.21f, 0.34f, 1f);
            tTMP.text = "ประวัติบทสนทนา (Dialogue Log)";
            tTMP.raycastTarget = false;

            var closeGO = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
            closeGO.transform.SetParent(card.transform, false);
            var clRT = closeGO.GetComponent<RectTransform>();
            clRT.anchorMin = new Vector2(1f, 1f);
            clRT.anchorMax = new Vector2(1f, 1f);
            clRT.pivot = new Vector2(1f, 1f);
            clRT.anchoredPosition = new Vector2(-28f, -22f);
            clRT.sizeDelta = new Vector2(104f, 42f);
            var clImg = closeGO.GetComponent<Image>();
            clImg.sprite = pillSprite;
            clImg.type = Image.Type.Sliced;
            clImg.color = new Color(0.84f, 0.28f, 0.36f, 0.96f);
            closeBtn = closeGO.GetComponent<Button>();

            var clTxt = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            clTxt.transform.SetParent(closeGO.transform, false);
            var cltRT = clTxt.GetComponent<RectTransform>();
            cltRT.anchorMin = Vector2.zero;
            cltRT.anchorMax = Vector2.one;
            cltRT.offsetMin = Vector2.zero;
            cltRT.offsetMax = Vector2.zero;
            var clTMP = clTxt.GetComponent<TextMeshProUGUI>();
            clTMP.font = boldFont ?? clTMP.font;
            clTMP.fontSize = 17f;
            clTMP.color = Color.white;
            clTMP.alignment = TextAlignmentOptions.Center;
            clTMP.text = "ปิด (X)";
            clTMP.raycastTarget = false;

            var scrollGO = new GameObject("ScrollView", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
            scrollGO.transform.SetParent(card.transform, false);
            var sBg = scrollGO.GetComponent<Image>();
            sBg.color = new Color(0f, 0f, 0f, 0.001f);
            sBg.raycastTarget = true;
            var sRT = scrollGO.GetComponent<RectTransform>();
            sRT.anchorMin = Vector2.zero;
            sRT.anchorMax = Vector2.one;
            sRT.offsetMin = new Vector2(36f, 32f);
            sRT.offsetMax = new Vector2(-36f, -84f);
            scrollRect = scrollGO.GetComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 35f;
            scrollRect.viewport = sRT;

            var contentGO = new GameObject("Content", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(ContentSizeFitter));
            contentGO.transform.SetParent(scrollGO.transform, false);
            var ctRT = contentGO.GetComponent<RectTransform>();
            ctRT.anchorMin = new Vector2(0f, 1f);
            ctRT.anchorMax = new Vector2(1f, 1f);
            ctRT.pivot = new Vector2(0.5f, 1f);
            ctRT.anchoredPosition = Vector2.zero;
            ctRT.sizeDelta = new Vector2(0f, 200f);
            contentTMP = contentGO.GetComponent<TextMeshProUGUI>();
            contentTMP.font = font ?? contentTMP.font;
            contentTMP.fontSize = 22f;
            contentTMP.lineSpacing = 10f;
            contentTMP.color = new Color(0.14f, 0.18f, 0.28f, 1f);
            contentTMP.textWrappingMode = TextWrappingModes.Normal;
            contentTMP.raycastTarget = false;
            var logNurse = contentGO.AddComponent<ThaiTextNurse>();
            logNurse.IsTokenize = true;
            var csf = contentGO.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scrollRect.content = ctRT;

            modal.SetActive(false);
            return modal;
        }

        private static GameObject CreateDialogueSettingModal(Transform parent, Sprite frameSprite, Sprite pillSprite, TMP_FontAsset font, TMP_FontAsset boldFont, out Slider typingSlider, out TextMeshProUGUI typingValTMP, out Slider autoSlider, out TextMeshProUGUI autoValTMP, out Button closeBtn)
        {
            var modal = new GameObject("SettingModal", typeof(RectTransform), typeof(Image));
            modal.transform.SetParent(parent, false);
            var mRT = modal.GetComponent<RectTransform>();
            mRT.anchorMin = Vector2.zero;
            mRT.anchorMax = Vector2.one;
            mRT.offsetMin = Vector2.zero;
            mRT.offsetMax = Vector2.zero;
            modal.GetComponent<Image>().color = new Color(0.04f, 0.06f, 0.12f, 0.78f);

            var card = new GameObject("SettingCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(modal.transform, false);
            var cRT = card.GetComponent<RectTransform>();
            cRT.anchorMin = new Vector2(0.5f, 0.5f);
            cRT.anchorMax = new Vector2(0.5f, 0.5f);
            cRT.sizeDelta = new Vector2(640f, 380f);
            var cImg = card.GetComponent<Image>();
            cImg.sprite = frameSprite;
            cImg.type = Image.Type.Sliced;
            cImg.color = Color.white;

            var titleGO = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGO.transform.SetParent(card.transform, false);
            var tRT = titleGO.GetComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0f, 1f);
            tRT.anchorMax = new Vector2(1f, 1f);
            tRT.pivot = new Vector2(0.5f, 1f);
            tRT.anchoredPosition = new Vector2(0f, -26f);
            tRT.sizeDelta = new Vector2(-80f, 42f);
            var tTMP = titleGO.GetComponent<TextMeshProUGUI>();
            tTMP.font = boldFont ?? tTMP.font;
            tTMP.fontSize = 25f;
            tTMP.alignment = TextAlignmentOptions.Center;
            tTMP.color = new Color(0.11f, 0.21f, 0.34f, 1f);
            tTMP.text = "ตั้งค่าข้อความ (Dialogue Settings)";
            tTMP.raycastTarget = false;

            CreateDialogueSettingSliderRow(card.transform, "TypingSpeedRow", "ความเร็วตัวอักษร:", -104f, font, boldFont, out typingSlider, out typingValTMP);
            CreateDialogueSettingSliderRow(card.transform, "AutoDelayRow", "หน่วงเวลา Auto:", -196f, font, boldFont, out autoSlider, out autoValTMP);

            var closeGO = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
            closeGO.transform.SetParent(card.transform, false);
            var clRT = closeGO.GetComponent<RectTransform>();
            clRT.anchorMin = new Vector2(0.5f, 0f);
            clRT.anchorMax = new Vector2(0.5f, 0f);
            clRT.pivot = new Vector2(0.5f, 0f);
            clRT.anchoredPosition = new Vector2(0f, 28f);
            clRT.sizeDelta = new Vector2(180f, 44f);
            var clImg = closeGO.GetComponent<Image>();
            clImg.sprite = pillSprite;
            clImg.type = Image.Type.Sliced;
            clImg.color = new Color(0.16f, 0.55f, 0.48f, 0.98f);
            closeBtn = closeGO.GetComponent<Button>();

            var clTxt = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            clTxt.transform.SetParent(closeGO.transform, false);
            var cltRT = clTxt.GetComponent<RectTransform>();
            cltRT.anchorMin = Vector2.zero;
            cltRT.anchorMax = Vector2.one;
            cltRT.offsetMin = Vector2.zero;
            cltRT.offsetMax = Vector2.zero;
            var clTMP = clTxt.GetComponent<TextMeshProUGUI>();
            clTMP.font = boldFont ?? clTMP.font;
            clTMP.fontSize = 18f;
            clTMP.color = Color.white;
            clTMP.alignment = TextAlignmentOptions.Center;
            clTMP.text = "บันทึก & ปิด";
            clTMP.raycastTarget = false;

            modal.SetActive(false);
            return modal;
        }

        private static void CreateDialogueSettingSliderRow(Transform parent, string name, string label, float yPos, TMP_FontAsset font, TMP_FontAsset boldFont, out Slider slider, out TextMeshProUGUI valueTMP)
        {
            var row = new GameObject(name, typeof(RectTransform));
            row.transform.SetParent(parent, false);
            var rRT = row.GetComponent<RectTransform>();
            rRT.anchorMin = new Vector2(0f, 1f);
            rRT.anchorMax = new Vector2(1f, 1f);
            rRT.pivot = new Vector2(0.5f, 1f);
            rRT.anchoredPosition = new Vector2(0f, yPos);
            rRT.sizeDelta = new Vector2(-88f, 70f);

            var lblGO = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGO.transform.SetParent(row.transform, false);
            var lRT = lblGO.GetComponent<RectTransform>();
            lRT.anchorMin = new Vector2(0f, 1f);
            lRT.anchorMax = new Vector2(0.65f, 1f);
            lRT.pivot = new Vector2(0f, 1f);
            lRT.anchoredPosition = Vector2.zero;
            lRT.sizeDelta = new Vector2(0f, 28f);
            var lTMP = lblGO.GetComponent<TextMeshProUGUI>();
            lTMP.font = boldFont ?? font;
            lTMP.fontSize = 18f;
            lTMP.color = new Color(0.14f, 0.20f, 0.32f, 1f);
            lTMP.text = label;
            lTMP.raycastTarget = false;

            var valGO = new GameObject("ValueText", typeof(RectTransform), typeof(TextMeshProUGUI));
            valGO.transform.SetParent(row.transform, false);
            var vRT = valGO.GetComponent<RectTransform>();
            vRT.anchorMin = new Vector2(0.65f, 1f);
            vRT.anchorMax = new Vector2(1f, 1f);
            vRT.pivot = new Vector2(1f, 1f);
            vRT.anchoredPosition = Vector2.zero;
            vRT.sizeDelta = new Vector2(0f, 28f);
            valueTMP = valGO.GetComponent<TextMeshProUGUI>();
            valueTMP.font = font;
            valueTMP.fontSize = 17f;
            valueTMP.alignment = TextAlignmentOptions.Right;
            valueTMP.color = new Color(0.18f, 0.45f, 0.65f, 1f);
            valueTMP.raycastTarget = false;

            var sliderGO = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            sliderGO.transform.SetParent(row.transform, false);
            var slRT = sliderGO.GetComponent<RectTransform>();
            slRT.anchorMin = new Vector2(0f, 0f);
            slRT.anchorMax = new Vector2(1f, 0f);
            slRT.pivot = new Vector2(0.5f, 0f);
            slRT.anchoredPosition = new Vector2(0f, 6f);
            slRT.sizeDelta = new Vector2(0f, 26f);

            var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(sliderGO.transform, false);
            var bgRT = bg.GetComponent<RectTransform>();
            bgRT.anchorMin = new Vector2(0f, 0.35f);
            bgRT.anchorMax = new Vector2(1f, 0.65f);
            bgRT.offsetMin = Vector2.zero;
            bgRT.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().color = new Color(0.75f, 0.80f, 0.88f, 1f);

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGO.transform, false);
            var faRT = fillArea.GetComponent<RectTransform>();
            faRT.anchorMin = new Vector2(0f, 0.35f);
            faRT.anchorMax = new Vector2(1f, 0.65f);
            faRT.offsetMin = Vector2.zero;
            faRT.offsetMax = Vector2.zero;

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            var fRT = fill.GetComponent<RectTransform>();
            fRT.anchorMin = Vector2.zero;
            fRT.anchorMax = Vector2.one;
            fRT.offsetMin = Vector2.zero;
            fRT.offsetMax = Vector2.zero;
            fill.GetComponent<Image>().color = new Color(0.18f, 0.58f, 0.50f, 1f);

            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(sliderGO.transform, false);
            var haRT = handleArea.GetComponent<RectTransform>();
            haRT.anchorMin = Vector2.zero;
            haRT.anchorMax = Vector2.one;
            haRT.offsetMin = new Vector2(10f, 0f);
            haRT.offsetMax = new Vector2(-10f, 0f);

            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(handleArea.transform, false);
            var hRT = handle.GetComponent<RectTransform>();
            hRT.sizeDelta = new Vector2(22f, 22f);
            handle.GetComponent<Image>().color = new Color(0.14f, 0.22f, 0.39f, 1f);

            slider = sliderGO.GetComponent<Slider>();
            slider.fillRect = fRT;
            slider.handleRect = hRT;
            slider.targetGraphic = handle.GetComponent<Image>();
        }

        private static void BuildDemoCompleteUI(Transform hudCanvas, Sprite windowSprite, Sprite cardSprite, Sprite capsuleSprite, TMP_FontAsset font, TMP_FontAsset boldFont)
        {
            var old = hudCanvas.Find("DemoCompleteOverlay");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var rootGO = new GameObject("DemoCompleteOverlay", typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(DemoCompleteUI));
            rootGO.transform.SetParent(hudCanvas, false);
            rootGO.transform.SetAsLastSibling();
            var rRT = rootGO.GetComponent<RectTransform>();
            rRT.anchorMin = Vector2.zero;
            rRT.anchorMax = Vector2.one;
            rRT.offsetMin = Vector2.zero;
            rRT.offsetMax = Vector2.zero;

            var bgImg = rootGO.GetComponent<Image>();
            bgImg.color = new Color(0.05f, 0.08f, 0.16f, 0.90f);
            bgImg.raycastTarget = true;

            var cg = rootGO.GetComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;

            // Dark Translucent CreatorOS Window matching Activity Planner
            var panelGO = new GameObject("DemoCompleteCard", typeof(RectTransform), typeof(Image));
            panelGO.transform.SetParent(rootGO.transform, false);
            var pRT = panelGO.GetComponent<RectTransform>();
            pRT.anchorMin = new Vector2(0.5f, 0.5f);
            pRT.anchorMax = new Vector2(0.5f, 0.5f);
            pRT.sizeDelta = new Vector2(880f, 560f);
            var pImg = panelGO.GetComponent<Image>();
            var solidSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/CreatorOS/mainmenu_card_button_solid.png");
            var dotsSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/CreatorOS/creator_candy_dots.png");
            pImg.sprite = solidSprite ?? cardSprite;
            pImg.type = Image.Type.Sliced;
            pImg.color = new Color(0.08f, 0.11f, 0.19f, 0.94f);

            // Window Header Bar (Activity Planner style with 3 candy dots on top-right)
            var badgeGO = new GameObject("TopRibbonBadge", typeof(RectTransform));
            badgeGO.transform.SetParent(panelGO.transform, false);
            var bRT = badgeGO.GetComponent<RectTransform>();
            bRT.anchorMin = new Vector2(0f, 1f);
            bRT.anchorMax = new Vector2(1f, 1f);
            bRT.pivot = new Vector2(0.5f, 1f);
            bRT.anchoredPosition = new Vector2(0f, -14f);
            bRT.sizeDelta = new Vector2(0f, 44f);

            var titleGO = new GameObject("HeadlineText", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGO.transform.SetParent(badgeGO.transform, false);
            var tRT = titleGO.GetComponent<RectTransform>();
            tRT.anchorMin = Vector2.zero;
            tRT.anchorMax = Vector2.one;
            tRT.offsetMin = new Vector2(28f, 0f);
            tRT.offsetMax = new Vector2(-96f, 0f);
            var tTMP = titleGO.GetComponent<TextMeshProUGUI>();
            tTMP.font = boldFont ?? tTMP.font;
            tTMP.fontSize = 20f;
            tTMP.alignment = TextAlignmentOptions.MidlineLeft;
            tTMP.color = Color.white;
            tTMP.text = "DEMO COMPLETE — จบสัปดาห์ที่ 1 (Day 1–7)";
            tTMP.raycastTarget = false;

            if (dotsSprite != null)
            {
                var dotsGO = new GameObject("CandyDots", typeof(RectTransform), typeof(Image));
                dotsGO.transform.SetParent(badgeGO.transform, false);
                var dotsRT = dotsGO.GetComponent<RectTransform>();
                dotsRT.anchorMin = new Vector2(1f, 0.5f);
                dotsRT.anchorMax = new Vector2(1f, 0.5f);
                dotsRT.pivot = new Vector2(1f, 0.5f);
                dotsRT.anchoredPosition = new Vector2(-24f, 0f);
                dotsRT.sizeDelta = new Vector2(52f, 16f);
                var dotsImg = dotsGO.GetComponent<Image>();
                dotsImg.sprite = dotsSprite;
                dotsImg.preserveAspect = true;
                dotsImg.raycastTarget = false;
            }

            // Subtitle
            var subGO = new GameObject("SubtitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
            subGO.transform.SetParent(panelGO.transform, false);
            var sRT = subGO.GetComponent<RectTransform>();
            sRT.anchorMin = new Vector2(0f, 1f);
            sRT.anchorMax = new Vector2(1f, 1f);
            sRT.pivot = new Vector2(0.5f, 1f);
            sRT.anchoredPosition = new Vector2(0f, -90f);
            sRT.sizeDelta = new Vector2(-100f, 76f);
            var sTMP = subGO.GetComponent<TextMeshProUGUI>();
            sTMP.font = font ?? sTMP.font;
            sTMP.fontSize = 18.5f;
            sTMP.lineSpacing = 6f;
            sTMP.alignment = TextAlignmentOptions.Center;
            sTMP.color = new Color(0.85f, 0.90f, 0.98f, 1f);
            sTMP.text = "";
            sTMP.raycastTarget = false;

            // Dark Stats Box
            var statsBoxGO = new GameObject("StatsBox", typeof(RectTransform), typeof(Image));
            statsBoxGO.transform.SetParent(panelGO.transform, false);
            var sbRT = statsBoxGO.GetComponent<RectTransform>();
            sbRT.anchorMin = new Vector2(0.5f, 0.5f);
            sbRT.anchorMax = new Vector2(0.5f, 0.5f);
            sbRT.anchoredPosition = new Vector2(0f, -24f);
            sbRT.sizeDelta = new Vector2(760f, 250f);
            var sbImg = statsBoxGO.GetComponent<Image>();
            sbImg.sprite = solidSprite ?? cardSprite;
            sbImg.type = Image.Type.Sliced;
            sbImg.color = new Color(0.04f, 0.06f, 0.11f, 0.88f);

            // Milestone Header inside StatsBox
            var milestoneGO = new GameObject("MilestoneText", typeof(RectTransform), typeof(TextMeshProUGUI));
            milestoneGO.transform.SetParent(statsBoxGO.transform, false);
            var mRT = milestoneGO.GetComponent<RectTransform>();
            mRT.anchorMin = new Vector2(0f, 1f);
            mRT.anchorMax = new Vector2(1f, 1f);
            mRT.pivot = new Vector2(0.5f, 1f);
            mRT.anchoredPosition = new Vector2(0f, -16f);
            mRT.sizeDelta = new Vector2(-40f, 34f);
            var mTMP = milestoneGO.GetComponent<TextMeshProUGUI>();
            mTMP.font = boldFont ?? mTMP.font;
            mTMP.fontSize = 20f;
            mTMP.alignment = TextAlignmentOptions.Center;
            mTMP.color = new Color(1f, 0.62f, 0.41f, 1f);
            mTMP.raycastTarget = false;

            // 2x2 Stat Grid inside StatsBox
            var gridGO = new GameObject("StatsGrid", typeof(RectTransform), typeof(GridLayoutGroup));
            gridGO.transform.SetParent(statsBoxGO.transform, false);
            var gRT = gridGO.GetComponent<RectTransform>();
            gRT.anchorMin = new Vector2(0f, 0f);
            gRT.anchorMax = new Vector2(1f, 1f);
            gRT.offsetMin = new Vector2(24f, 18f);
            gRT.offsetMax = new Vector2(-24f, -58f);
            var grid = gridGO.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(346f, 78f);
            grid.spacing = new Vector2(20f, 14f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.MiddleCenter;

            var progressValTMP = CreateDemoStatCell(gridGO.transform, "ProgressCell", "ความคืบหน้าเกม (Progress)", "0.0% / 100%", new Color(0.49f, 0.77f, 1f, 1f), cardSprite, font, boldFont);
            var affectionValTMP = CreateDemoStatCell(gridGO.transform, "AffectionCell", "ความสนิทสนม (Affection)", "0", new Color(1f, 0.49f, 0.70f, 1f), cardSprite, font, boldFont);
            var trustValTMP = CreateDemoStatCell(gridGO.transform, "TrustCell", "ความไว้ใจ (Trust)", "0", new Color(0.49f, 0.77f, 1f, 1f), cardSprite, font, boldFont);
            var moneyValTMP = CreateDemoStatCell(gridGO.transform, "MoneyCell", "งบประมาณคงเหลือ (Money)", "$0", new Color(0.30f, 0.80f, 0.64f, 1f), cardSprite, font, boldFont);

            // Solid High-Contrast Rounded-Rect Buttons Row
            var btnSprite = solidSprite ?? cardSprite;
            var mainBtnGO = CreateDemoButton(panelGO.transform, "MainMenuButton", "กลับสู่หน้าเมนูหลัก (Main Menu)", btnSprite, boldFont, new Vector2(-180f, 34f), new Vector2(330f, 52f), new Color(0.20f, 0.25f, 0.36f, 1f));
            var contBtnGO = CreateDemoButton(panelGO.transform, "ContinueButton", "เล่นต่อ (Free Play)", btnSprite, boldFont, new Vector2(180f, 34f), new Vector2(300f, 52f), new Color(0.14f, 0.68f, 0.45f, 1f));

            var ui = rootGO.GetComponent<DemoCompleteUI>();
            var so = new SerializedObject(ui);
            so.FindProperty("rootCanvasGroup").objectReferenceValue = cg;
            so.FindProperty("headlineText").objectReferenceValue = tTMP;
            so.FindProperty("subtitleText").objectReferenceValue = sTMP;
            so.FindProperty("statsSummaryText").objectReferenceValue = null;
            so.FindProperty("milestoneText").objectReferenceValue = mTMP;
            so.FindProperty("progressValueText").objectReferenceValue = progressValTMP;
            so.FindProperty("affectionValueText").objectReferenceValue = affectionValTMP;
            so.FindProperty("trustValueText").objectReferenceValue = trustValTMP;
            so.FindProperty("moneyValueText").objectReferenceValue = moneyValTMP;
            so.FindProperty("mainMenuButton").objectReferenceValue = mainBtnGO.GetComponent<Button>();
            so.FindProperty("continueButton").objectReferenceValue = contBtnGO.GetComponent<Button>();
            so.ApplyModifiedProperties();
        }

        private static TextMeshProUGUI CreateDemoStatCell(Transform parent, string name, string label, string initialValue, Color valueColor, Sprite cardSprite, TMP_FontAsset font, TMP_FontAsset boldFont)
        {
            var cellGO = new GameObject(name, typeof(RectTransform), typeof(Image));
            cellGO.transform.SetParent(parent, false);
            var cImg = cellGO.GetComponent<Image>();
            cImg.sprite = cardSprite;
            cImg.type = Image.Type.Sliced;
            cImg.color = new Color(0.12f, 0.16f, 0.26f, 0.95f);

            var lblGO = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGO.transform.SetParent(cellGO.transform, false);
            var lRT = lblGO.GetComponent<RectTransform>();
            lRT.anchorMin = new Vector2(0f, 0.52f);
            lRT.anchorMax = new Vector2(1f, 1f);
            lRT.offsetMin = new Vector2(16f, 0f);
            lRT.offsetMax = new Vector2(-16f, -6f);
            var lTMP = lblGO.GetComponent<TextMeshProUGUI>();
            lTMP.font = font ?? lTMP.font;
            lTMP.fontSize = 14f;
            lTMP.alignment = TextAlignmentOptions.BottomLeft;
            lTMP.color = new Color(0.75f, 0.82f, 0.93f, 1f);
            lTMP.text = label;
            lTMP.raycastTarget = false;

            var valGO = new GameObject("Value", typeof(RectTransform), typeof(TextMeshProUGUI));
            valGO.transform.SetParent(cellGO.transform, false);
            var vRT = valGO.GetComponent<RectTransform>();
            vRT.anchorMin = new Vector2(0f, 0f);
            vRT.anchorMax = new Vector2(1f, 0.55f);
            vRT.offsetMin = new Vector2(16f, 6f);
            vRT.offsetMax = new Vector2(-16f, 0f);
            var vTMP = valGO.GetComponent<TextMeshProUGUI>();
            vTMP.font = boldFont ?? vTMP.font;
            vTMP.fontSize = 22f;
            vTMP.alignment = TextAlignmentOptions.TopLeft;
            vTMP.color = valueColor;
            vTMP.text = initialValue;
            vTMP.raycastTarget = false;

            return vTMP;
        }

        private static GameObject CreateDemoButton(Transform parent, string name, string label, Sprite bgSprite, TMP_FontAsset boldFont, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = go.GetComponent<Image>();
            img.sprite = bgSprite;
            img.type = Image.Type.Sliced;
            img.color = color;

            var txtGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGO.transform.SetParent(go.transform, false);
            var tRT = txtGO.GetComponent<RectTransform>();
            tRT.anchorMin = Vector2.zero;
            tRT.anchorMax = Vector2.one;
            tRT.offsetMin = Vector2.zero;
            tRT.offsetMax = Vector2.zero;
            var tmp = txtGO.GetComponent<TextMeshProUGUI>();
            tmp.font = boldFont ?? tmp.font;
            tmp.fontSize = 18f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.text = label;
            tmp.raycastTarget = false;
            return go;
        }

        private static void SetupChoiceButton(Transform parent, string name, Sprite bgSprite, string text, TMP_FontAsset font, Vector2 size)
        {
            var btnGO = parent.Find(name)?.gameObject;
            if (btnGO == null)
            {
                btnGO = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                btnGO.transform.SetParent(parent, false);
            }
            var rt = btnGO.GetComponent<RectTransform>();
            rt.sizeDelta = size;

            var img = btnGO.GetComponent<Image>();
            img.sprite = bgSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;

            var textGO = btnGO.transform.Find("Text")?.gameObject;
            if (textGO == null)
            {
                textGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                textGO.transform.SetParent(btnGO.transform, false);
            }
            var tRT = textGO.GetComponent<RectTransform>();
            tRT.anchorMin = Vector2.zero;
            tRT.anchorMax = Vector2.one;
            tRT.offsetMin = new Vector2(24f, 0f);
            tRT.offsetMax = new Vector2(-24f, 0f);

            var tmp = textGO.GetComponent<TextMeshProUGUI>();
            tmp.font = font ?? tmp.font;
            tmp.text = text;
            tmp.fontSize = 14.5f;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.raycastTarget = false;
        }

        private static void BuildStatusDrawerUI(
            Transform canvasTransform,
            Transform topBarTransform,
            Sprite windowSprite,
            Sprite capsuleSprite,
            Sprite gaugeFillSprite,
            Sprite arrowLeftSprite,
            Sprite progressIcon,
            Sprite heartIcon,
            Sprite energyIcon,
            TMP_FontAsset font,
            TMP_FontAsset boldFont)
        {
            if (canvasTransform == null) return;

            var existing = canvasTransform.Find("StatusDrawerContainer");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var drawerGO = new GameObject("StatusDrawerContainer", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            drawerGO.transform.SetParent(canvasTransform, false);
            var hourlyTrans = canvasTransform.Find("HourlyActionContainer");
            if (hourlyTrans != null)
            {
                drawerGO.transform.SetSiblingIndex(hourlyTrans.GetSiblingIndex() + 1);
            }
            else if (topBarTransform != null)
            {
                drawerGO.transform.SetSiblingIndex(topBarTransform.GetSiblingIndex() + 1);
            }

            var dRT = drawerGO.GetComponent<RectTransform>();
            dRT.anchorMin = new Vector2(1f, 0.5f);
            dRT.anchorMax = new Vector2(1f, 0.5f);
            dRT.pivot = new Vector2(0f, 0.5f);
            dRT.anchoredPosition = new Vector2(0f, 0f);
            dRT.sizeDelta = new Vector2(348f, 326f);

            var cleanPanelSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/CreatorOS/mainmenu_card_button_solid.png") ?? windowSprite;
            var dImg = drawerGO.GetComponent<Image>();
            dImg.sprite = cleanPanelSprite;
            dImg.type = Image.Type.Sliced;
            dImg.color = new Color(0.07f, 0.09f, 0.16f, 0.97f);

            // Middle-right sticking-out tab button
            var tabGO = new GameObject("StatusDrawerTab", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            tabGO.transform.SetParent(drawerGO.transform, false);
            var tabRT = tabGO.GetComponent<RectTransform>();
            tabRT.anchorMin = new Vector2(0f, 0.5f);
            tabRT.anchorMax = new Vector2(0f, 0.5f);
            tabRT.pivot = new Vector2(1f, 0.5f);
            tabRT.anchoredPosition = new Vector2(4f, 0f);
            tabRT.sizeDelta = new Vector2(46f, 96f);

            var tabImg = tabGO.GetComponent<Image>();
            tabImg.sprite = cleanPanelSprite;
            tabImg.type = Image.Type.Sliced;
            tabImg.color = new Color(0.12f, 0.16f, 0.28f, 0.96f);

            var tabBtn = tabGO.GetComponent<Button>();
            var tabColors = tabBtn.colors;
            tabColors.normalColor = Color.white;
            tabColors.highlightedColor = new Color(0.85f, 0.92f, 1f, 1f);
            tabColors.pressedColor = new Color(0.70f, 0.80f, 0.95f, 1f);
            tabBtn.colors = tabColors;

            var arrowGO = new GameObject("ArrowIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            arrowGO.transform.SetParent(tabGO.transform, false);
            var arrowRT = arrowGO.GetComponent<RectTransform>();
            arrowRT.anchorMin = new Vector2(0.5f, 0.5f);
            arrowRT.anchorMax = new Vector2(0.5f, 0.5f);
            arrowRT.pivot = new Vector2(0.5f, 0.5f);
            arrowRT.anchoredPosition = Vector2.zero;
            arrowRT.sizeDelta = new Vector2(24f, 24f);
            var arrowImg = arrowGO.GetComponent<Image>();
            arrowImg.sprite = arrowLeftSprite;
            arrowImg.preserveAspect = true;
            arrowImg.color = Color.white;
            arrowImg.raycastTarget = false;

            // Content container inside drawer
            var contentGO = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup));
            contentGO.transform.SetParent(drawerGO.transform, false);
            var cRT = contentGO.GetComponent<RectTransform>();
            cRT.anchorMin = Vector2.zero;
            cRT.anchorMax = Vector2.one;
            cRT.offsetMin = Vector2.zero;
            cRT.offsetMax = Vector2.zero;

            var vlg = contentGO.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(20, 20, 18, 18);
            vlg.spacing = 10f;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // Header row (Title + Close X button)
            var headerRowGO = new GameObject("HeaderRow", typeof(RectTransform));
            headerRowGO.transform.SetParent(contentGO.transform, false);
            headerRowGO.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 28f);

            var titleGO = new GameObject("HeaderTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGO.transform.SetParent(headerRowGO.transform, false);
            var titleRT = titleGO.GetComponent<RectTransform>();
            titleRT.anchorMin = Vector2.zero;
            titleRT.anchorMax = new Vector2(1f, 1f);
            titleRT.offsetMin = Vector2.zero;
            titleRT.offsetMax = new Vector2(-34f, 0f);
            var titleTmp = titleGO.GetComponent<TextMeshProUGUI>();
            titleTmp.font = boldFont ?? titleTmp.font;
            titleTmp.fontSize = 16f;
            titleTmp.color = new Color(0.95f, 0.97f, 1f, 1f);
            titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
            titleTmp.text = "สถานะโปรเจกต์ & ตัวละคร";
            titleTmp.raycastTarget = false;
            ApplyCleanShadow(titleTmp);

            var closeGO = new GameObject("CloseButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            closeGO.transform.SetParent(headerRowGO.transform, false);
            var closeRT = closeGO.GetComponent<RectTransform>();
            closeRT.anchorMin = new Vector2(1f, 0.5f);
            closeRT.anchorMax = new Vector2(1f, 0.5f);
            closeRT.pivot = new Vector2(1f, 0.5f);
            closeRT.anchoredPosition = Vector2.zero;
            closeRT.sizeDelta = new Vector2(28f, 28f);
            var closeImg = closeGO.GetComponent<Image>();
            closeImg.sprite = capsuleSprite;
            closeImg.type = Image.Type.Sliced;
            closeImg.color = new Color(0.95f, 0.42f, 0.48f, 0.90f);
            var closeBtn = closeGO.GetComponent<Button>();

            var closeTxtGO = new GameObject("X", typeof(RectTransform), typeof(TextMeshProUGUI));
            closeTxtGO.transform.SetParent(closeGO.transform, false);
            var closeTxtRT = closeTxtGO.GetComponent<RectTransform>();
            closeTxtRT.anchorMin = Vector2.zero;
            closeTxtRT.anchorMax = Vector2.one;
            closeTxtRT.offsetMin = Vector2.zero;
            closeTxtRT.offsetMax = Vector2.zero;
            var closeTmp = closeTxtGO.GetComponent<TextMeshProUGUI>();
            closeTmp.font = boldFont ?? closeTmp.font;
            closeTmp.fontSize = 14f;
            closeTmp.color = Color.white;
            closeTmp.alignment = TextAlignmentOptions.Center;
            closeTmp.text = "X";
            closeTmp.raycastTarget = false;

            // 1. Project Progress (no icons)
            CreateDrawerGaugeRow(
                contentGO.transform, "ProgressBlock", "ความคืบหน้าโปรเจกต์", "0.0% / 100%",
                null, new Color(0.35f, 0.78f, 1f, 1f), capsuleSprite, gaugeFillSprite, font, boldFont,
                out var progressSlider, out var progressText);

            // 2. Dev Fatigue
            CreateDrawerGaugeRow(
                contentGO.transform, "DevFatigueBlock", "ความล้า (Dev)", "0%",
                null, new Color(0.35f, 0.88f, 0.60f, 1f), capsuleSprite, gaugeFillSprite, font, boldFont,
                out var devFatigueSlider, out var devFatigueText);

            // 3. Navy Fatigue
            CreateDrawerGaugeRow(
                contentGO.transform, "NavyFatigueBlock", "ความล้า (Navy)", "0%",
                null, new Color(0.95f, 0.55f, 0.80f, 1f), capsuleSprite, gaugeFillSprite, font, boldFont,
                out var navyFatigueSlider, out var navyFatigueText);

            // 4. Relationship & Skill Pills (3 symmetrical columns in 1 row)
            var relRowGO = new GameObject("RelationshipRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            relRowGO.transform.SetParent(contentGO.transform, false);
            relRowGO.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 32f);
            var relHlg = relRowGO.GetComponent<HorizontalLayoutGroup>();
            relHlg.spacing = 4f;
            relHlg.childControlWidth = true;
            relHlg.childControlHeight = true;
            relHlg.childForceExpandWidth = true;
            relHlg.childForceExpandHeight = true;

            var affectionTmp = CreateDrawerStatPill(relRowGO.transform, "AffectionPill", "ความชอบ: 0", null, Color.clear, new Color(1f, 0.62f, 0.80f), null, boldFont);
            var trustTmp = CreateDrawerStatPill(relRowGO.transform, "TrustPill", "ความไว้ใจ: 0", null, Color.clear, new Color(0.58f, 0.84f, 1f), null, boldFont);
            var houseworkTmp = CreateDrawerStatPill(relRowGO.transform, "HouseworkPill", "งานบ้าน: 0", null, Color.clear, new Color(1f, 0.84f, 0.42f), null, boldFont);

            // Wire everything into HUDController (Activity box removed; Save moved to TopBar; Wardrobe hidden for Demo)
            var hudCtrl = Object.FindAnyObjectByType<HUDController>();
            if (hudCtrl != null)
            {
                var so = new SerializedObject(hudCtrl);
                so.FindProperty("statusDrawerPanel").objectReferenceValue = dRT;
                so.FindProperty("statusDrawerToggleButton").objectReferenceValue = tabBtn;
                so.FindProperty("statusDrawerCloseButton").objectReferenceValue = closeBtn;
                so.FindProperty("statusDrawerArrowIcon").objectReferenceValue = arrowRT;
                so.FindProperty("drawerClosedX").floatValue = 0f;
                so.FindProperty("drawerOpenX").floatValue = -364f;

                so.FindProperty("projectProgressSlider").objectReferenceValue = progressSlider;
                so.FindProperty("projectProgressText").objectReferenceValue = progressText;
                so.FindProperty("devFatigueSlider").objectReferenceValue = devFatigueSlider;
                so.FindProperty("devFatigueText").objectReferenceValue = devFatigueText;
                so.FindProperty("heroineFatigueSlider").objectReferenceValue = navyFatigueSlider;
                so.FindProperty("heroineFatigueText").objectReferenceValue = navyFatigueText;
                so.FindProperty("affectionLabel").objectReferenceValue = affectionTmp;
                so.FindProperty("trustLabel").objectReferenceValue = trustTmp;
                so.FindProperty("houseworkSkillLabel").objectReferenceValue = houseworkTmp;
                so.FindProperty("heroineActivityLabel").objectReferenceValue = null;
                so.FindProperty("drawerSaveLoadButton").objectReferenceValue = null;
                so.FindProperty("drawerWardrobeButton").objectReferenceValue = null;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(hudCtrl);
            }
        }

        private static void CreateDrawerGaugeRow(
            Transform parent,
            string name,
            string title,
            string initialValue,
            Sprite iconSprite,
            Color accentColor,
            Sprite bgSprite,
            Sprite fillSprite,
            TMP_FontAsset font,
            TMP_FontAsset boldFont,
            out Slider slider,
            out TextMeshProUGUI valueText)
        {
            var blockGO = new GameObject(name, typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            blockGO.transform.SetParent(parent, false);
            blockGO.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 48f);
            var blockLE = blockGO.GetComponent<LayoutElement>();
            blockLE.minHeight = 48f;
            blockLE.preferredHeight = 48f;
            var vlg = blockGO.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var topRowGO = new GameObject("TopRow", typeof(RectTransform), typeof(LayoutElement));
            topRowGO.transform.SetParent(blockGO.transform, false);
            topRowGO.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 22f);
            var topLE = topRowGO.GetComponent<LayoutElement>();
            topLE.minHeight = 22f;
            topLE.preferredHeight = 22f;

            if (iconSprite != null)
            {
                var iconGO = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                iconGO.transform.SetParent(topRowGO.transform, false);
                var iRT = iconGO.GetComponent<RectTransform>();
                iRT.anchorMin = new Vector2(0f, 0.5f);
                iRT.anchorMax = new Vector2(0f, 0.5f);
                iRT.pivot = new Vector2(0f, 0.5f);
                iRT.anchoredPosition = Vector2.zero;
                iRT.sizeDelta = new Vector2(16f, 16f);
                var iImg = iconGO.GetComponent<Image>();
                iImg.sprite = iconSprite;
                iImg.preserveAspect = true;
                iImg.color = accentColor;
                iImg.raycastTarget = false;
            }

            var titleGO = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGO.transform.SetParent(topRowGO.transform, false);
            var tRT = titleGO.GetComponent<RectTransform>();
            tRT.anchorMin = Vector2.zero;
            tRT.anchorMax = new Vector2(0.55f, 1f);
            tRT.offsetMin = new Vector2(iconSprite != null ? 22f : 0f, 0f);
            tRT.offsetMax = Vector2.zero;
            var tTmp = titleGO.GetComponent<TextMeshProUGUI>();
            tTmp.font = font ?? tTmp.font;
            tTmp.fontSize = 13.5f;
            tTmp.color = new Color(0.90f, 0.93f, 0.98f, 1f);
            tTmp.alignment = TextAlignmentOptions.MidlineLeft;
            tTmp.text = title;
            tTmp.raycastTarget = false;
            ApplyCleanShadow(tTmp);

            var valGO = new GameObject("ValueText", typeof(RectTransform), typeof(TextMeshProUGUI));
            valGO.transform.SetParent(topRowGO.transform, false);
            var vRT = valGO.GetComponent<RectTransform>();
            vRT.anchorMin = new Vector2(0.45f, 0f);
            vRT.anchorMax = Vector2.one;
            vRT.offsetMin = Vector2.zero;
            vRT.offsetMax = Vector2.zero;
            valueText = valGO.GetComponent<TextMeshProUGUI>();
            valueText.font = boldFont ?? valueText.font;
            valueText.fontSize = 13.5f;
            valueText.color = accentColor;
            valueText.alignment = TextAlignmentOptions.MidlineRight;
            valueText.text = initialValue;
            valueText.raycastTarget = false;
            ApplyCleanShadow(valueText);

            // Slider
            var sliderGO = new GameObject("Slider", typeof(RectTransform), typeof(Slider), typeof(LayoutElement));
            sliderGO.transform.SetParent(blockGO.transform, false);
            sliderGO.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 16f);
            var sliderLE = sliderGO.GetComponent<LayoutElement>();
            sliderLE.minHeight = 16f;
            sliderLE.preferredHeight = 16f;

            var bgGO = new GameObject("Background", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            bgGO.transform.SetParent(sliderGO.transform, false);
            var bgRT = bgGO.GetComponent<RectTransform>();
            bgRT.anchorMin = Vector2.zero;
            bgRT.anchorMax = Vector2.one;
            bgRT.offsetMin = Vector2.zero;
            bgRT.offsetMax = Vector2.zero;
            var bgImg = bgGO.GetComponent<Image>();
            bgImg.sprite = bgSprite;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = new Color(0.05f, 0.07f, 0.12f, 0.90f);
            bgImg.raycastTarget = false;

            var fillAreaGO = new GameObject("Fill Area", typeof(RectTransform));
            fillAreaGO.transform.SetParent(sliderGO.transform, false);
            var faRT = fillAreaGO.GetComponent<RectTransform>();
            faRT.anchorMin = Vector2.zero;
            faRT.anchorMax = Vector2.one;
            faRT.offsetMin = new Vector2(2f, 2f);
            faRT.offsetMax = new Vector2(-2f, -2f);

            var fillGO = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fillGO.transform.SetParent(fillAreaGO.transform, false);
            var fRT = fillGO.GetComponent<RectTransform>();
            fRT.anchorMin = Vector2.zero;
            fRT.anchorMax = Vector2.one;
            fRT.offsetMin = Vector2.zero;
            fRT.offsetMax = Vector2.zero;
            var fImg = fillGO.GetComponent<Image>();
            fImg.sprite = fillSprite != null ? fillSprite : bgSprite;
            fImg.type = Image.Type.Sliced;
            fImg.color = accentColor;
            fImg.raycastTarget = false;

            slider = sliderGO.GetComponent<Slider>();
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            slider.fillRect = fRT;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0f;
        }

        private static TextMeshProUGUI CreateDrawerStatPill(
            Transform parent,
            string name,
            string initialText,
            Sprite iconSprite,
            Color borderColor,
            Color textColor,
            Sprite capsuleSprite,
            TMP_FontAsset boldFont)
        {
            var pillGO = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            pillGO.transform.SetParent(parent, false);
            var pImg = pillGO.GetComponent<Image>();
            if (capsuleSprite != null)
            {
                pImg.sprite = capsuleSprite;
                pImg.type = Image.Type.Sliced;
                pImg.color = borderColor;
                pImg.enabled = true;
            }
            else
            {
                pImg.enabled = false;
            }
            pImg.raycastTarget = false;

            if (iconSprite != null)
            {
                var iconGO = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                iconGO.transform.SetParent(pillGO.transform, false);
                var iRT = iconGO.GetComponent<RectTransform>();
                iRT.anchorMin = new Vector2(0f, 0.5f);
                iRT.anchorMax = new Vector2(0f, 0.5f);
                iRT.pivot = new Vector2(0f, 0.5f);
                iRT.anchoredPosition = new Vector2(8f, 0f);
                iRT.sizeDelta = new Vector2(16f, 16f);
                var iImg = iconGO.GetComponent<Image>();
                iImg.sprite = iconSprite;
                iImg.preserveAspect = true;
                iImg.color = Color.white;
                iImg.raycastTarget = false;
            }

            var labelGO = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelGO.transform.SetParent(pillGO.transform, false);
            var lRT = labelGO.GetComponent<RectTransform>();
            lRT.anchorMin = Vector2.zero;
            lRT.anchorMax = Vector2.one;
            lRT.offsetMin = new Vector2(iconSprite != null ? 28f : 2f, 0f);
            lRT.offsetMax = new Vector2(iconSprite != null ? -6f : -2f, 0f);
            var tmp = labelGO.GetComponent<TextMeshProUGUI>();
            tmp.font = boldFont ?? tmp.font;
            tmp.fontSize = capsuleSprite != null ? 12.5f : 13.5f;
            tmp.color = textColor;
            tmp.alignment = iconSprite != null || capsuleSprite == null ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;
            tmp.text = initialText;
            tmp.raycastTarget = false;
            ApplyCleanShadow(tmp);
            return tmp;
        }

        private static void ApplyCleanShadow(TextMeshProUGUI tmp)
        {
            if (tmp == null || tmp.font == null) return;
            string matPath = $"Assets/_Project/Art/Fonts/{tmp.font.name} - CleanShadow.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null && tmp.font.material != null)
            {
                mat = new Material(tmp.font.material);
                mat.EnableKeyword("UNDERLAY_ON");
                mat.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.88f));
                mat.SetFloat("_UnderlayOffsetX", 0.45f);
                mat.SetFloat("_UnderlayOffsetY", -0.45f);
                mat.SetFloat("_UnderlayDilate", 0.08f);
                mat.SetFloat("_UnderlaySoftness", 0.25f);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            if (mat != null)
            {
                tmp.fontSharedMaterial = mat;
            }
        }

        private static void SetupThaiFontCareAndDefaults(TMP_FontAsset promptReg, TMP_FontAsset promptMed, TMP_FontAsset promptBold)
        {
            // Ensure TMP_Settings has Thai fallback fonts so no missing glyph squares appear anywhere
            var settings = TMP_Settings.instance;
            if (settings != null)
            {
                var fallbacks = TMP_Settings.fallbackFontAssets;
                if (fallbacks != null)
                {
                    fallbacks.RemoveAll(f => f == null);
                    if (promptReg != null && !fallbacks.Contains(promptReg)) fallbacks.Insert(0, promptReg);
                    if (promptMed != null && !fallbacks.Contains(promptMed)) fallbacks.Add(promptMed);
                    EditorUtility.SetDirty(settings);
                }
                ThaiTextFixTool.EnableFeaturesOnTMPSettings();
            }

            // Create ThaiFontDoctor asset for Prompt-Medium SDF if not yet present
            const string doctorPath = "Assets/_Project/Art/Fonts/ThaiFontDoctor_Prompt.asset";
            if (promptMed != null && AssetDatabase.LoadAssetAtPath<ThaiFontDoctor>(doctorPath) == null)
            {
                var doctor = ScriptableObject.CreateInstance<ThaiFontDoctor>();
                doctor.fontAsset = promptMed;
                AssetDatabase.CreateAsset(doctor, doctorPath);
                EditorUtility.SetDirty(doctor);
            }
            AssetDatabase.SaveAssets();
        }
        #endregion
    }
}
