using System.IO;
using UnityEditor;
using UnityEngine;

namespace FoodTruckHustle.EditorTools
{
    /// <summary>
    /// Generates tactile, cozy voxel-game UI sprites (kraft-paper cards with thick espresso ink outlines,
    /// 3D-beveled arcade buttons, kitchen order tickets, scalloped food-truck awning, and crisp icons)
    /// into Assets/FoodTruckHustle/UI/Sprites/.
    /// </summary>
    public static class UIGraphicGenerator
    {
        public const string SpriteDir = "Assets/FoodTruckHustle/UI/Sprites/";

        static readonly Color InkDark = new Color(0.23f, 0.14f, 0.08f, 1f);      // #3B2314
        static readonly Color PaperCream = new Color(1.00f, 0.96f, 0.90f, 1f);   // #FFF6E5
        static readonly Color PaperLip = new Color(0.86f, 0.77f, 0.65f, 1f);     // #DBC4A6
        static readonly Color WoodDark = new Color(0.29f, 0.17f, 0.10f, 1f);     // #4A2C1A

        public static void EnsureAllSprites()
        {
            Directory.CreateDirectory(SpriteDir);

            SaveSprite("UI_CardRounded.png", BuildBeveledPanel(128, 128, 18, 5, PaperCream, PaperLip, InkDark), new Vector4(26, 26, 26, 26));
            SaveSprite("UI_WoodBadge.png", BuildBeveledPanel(128, 64, 14, 4, WoodDark, InkDark, InkDark), new Vector4(20, 18, 20, 18));
            SaveSprite("UI_ButtonBevel.png", BuildBeveledPanel(128, 64, 14, 4, Color.white, new Color(0.75f, 0.75f, 0.75f, 1f), InkDark), new Vector4(20, 18, 20, 18));
            SaveSprite("UI_BarTrack.png", BuildBeveledPanel(64, 32, 8, 3, new Color(0.84f, 0.75f, 0.63f, 1f), new Color(0.76f, 0.67f, 0.55f, 1f), InkDark), new Vector4(10, 6, 10, 6));
            SaveSprite("UI_BarFill.png", BuildGlossyFill(32, 32), Vector4.zero);
            SaveSprite("UI_AwningStripe.png", BuildAwningStripe(128, 32), Vector4.zero);
            SaveSprite("UI_ReceiptBody.png", BuildReceiptBody(128, 128, 18, 5, PaperCream, InkDark), new Vector4(24, 6, 24, 24));
            SaveSprite("UI_ReceiptZigzag.png", BuildReceiptZigzag(128, 20), Vector4.zero);
            SaveSprite("UI_CrosshairRing.png", BuildRing(64, 18f, 4f, PaperCream, InkDark), Vector4.zero);
            SaveSprite("UI_BadgeCircle.png", BuildCircle(128, 58f, PaperCream, 9f, new Color(0.85f, 0.22f, 0.12f, 1f)), Vector4.zero);
            SaveSprite("UI_Icon_Coin.png", BuildCircle(64, 26f, new Color(1f, 0.80f, 0.18f), 5f, InkDark), Vector4.zero);
            SaveSprite("UI_Icon_Clock.png", BuildClockIcon(64), Vector4.zero);
            SaveSprite("UI_Icon_Hygiene.png", BuildShieldIcon(64), Vector4.zero);
            SaveSprite("UI_Icon_ChickenBox.png", BuildBoxIcon(64), Vector4.zero);
            SaveSprite("UI_Icon_Truck.png", BuildTruckIcon(64), Vector4.zero);

            AssetDatabase.Refresh();
        }

        public static Sprite Load(string fileName) =>
            AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + fileName);

        static void SaveSprite(string fileName, Texture2D tex, Vector4 border)
        {
            string path = SpriteDir + fileName;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = border;
                importer.filterMode = FilterMode.Bilinear;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
        }

        static Texture2D BuildGlossyFill(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float k = (float)y / (h - 1);
                // Crisp subtle top sheen + darker bottom grounding for gamey progress bars
                float shade = k > 0.68f ? 1.0f : (k < 0.22f ? 0.84f : 0.94f);
                var col = new Color(shade, shade, shade, 1f);
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, col);
            }
            tex.Apply();
            return tex;
        }

        static Texture2D BuildBeveledPanel(int w, int h, int radius, int borderPx, Color fill, Color bottomLip, Color borderCol)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(radius - x, x - (w - 1 - radius)));
                    float dy = Mathf.Max(0, Mathf.Max(radius - y, y - (h - 1 - radius)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > radius)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else
                    {
                        bool isBorder = dist >= radius - borderPx || x < borderPx || x >= w - borderPx || y < borderPx || y >= h - borderPx;
                        bool isLip = !isBorder && y < borderPx + 7;
                        tex.SetPixel(x, y, isBorder ? borderCol : (isLip ? bottomLip : fill));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        static Texture2D BuildReceiptBody(int w, int h, int radius, int borderPx, Color fill, Color borderCol)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // Rounded top corners only; open bottom edge so UI_ReceiptZigzag attaches seamlessly
                    float dx = Mathf.Max(0, Mathf.Max(radius - x, x - (w - 1 - radius)));
                    float dy = Mathf.Max(0, y - (h - 1 - radius));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (y > h - 1 - radius && dist > radius)
                        tex.SetPixel(x, y, Color.clear);
                    else
                    {
                        bool isBorder = (y > h - 1 - radius && dist >= radius - borderPx)
                                        || x < borderPx || x >= w - borderPx || y >= h - borderPx;
                        tex.SetPixel(x, y, isBorder ? borderCol : fill);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        static Texture2D BuildReceiptZigzag(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            const int toothW = 16;
            const int sideBorder = 5;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float local = (x % toothW) / (float)toothW;
                    float tri = 1f - Mathf.Abs(local * 2f - 1f);
                    float edgeY = tri * (h - 5);
                    if (y < edgeY)
                        tex.SetPixel(x, y, Color.clear);
                    else if (y < edgeY + 4f || x < sideBorder || x >= w - sideBorder)
                        tex.SetPixel(x, y, InkDark);
                    else
                        tex.SetPixel(x, y, PaperCream);
                }
            }
            tex.Apply();
            return tex;
        }

        static Texture2D BuildAwningStripe(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color red = new Color(0.85f, 0.22f, 0.12f, 1f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool isRed = ((x / 16) % 2) == 0;
                    int localX = x % 16;
                    float dx = localX - 7.5f;
                    float scallopH = Mathf.Sqrt(Mathf.Max(0f, 64f - dx * dx));
                    if (y < 8 - scallopH)
                        tex.SetPixel(x, y, Color.clear);
                    else if (y < 11 - scallopH)
                        tex.SetPixel(x, y, InkDark);
                    else
                        tex.SetPixel(x, y, isRed ? red : PaperCream);
                }
            }
            tex.Apply();
            return tex;
        }

        static Texture2D BuildRing(int size, float radius, float thickness, Color col, Color outline)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    float ringDist = Mathf.Abs(d - radius);
                    if (d <= 3.5f) tex.SetPixel(x, y, col);
                    else if (d <= 5.5f) tex.SetPixel(x, y, outline);
                    else if (ringDist <= thickness * 0.5f) tex.SetPixel(x, y, col);
                    else if (ringDist <= thickness * 0.5f + 2f) tex.SetPixel(x, y, outline);
                    else tex.SetPixel(x, y, Color.clear);
                }
            }
            tex.Apply();
            return tex;
        }

        static Texture2D BuildCircle(int size, float radius, Color fill, float border, Color borderCol)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    if (d > radius) tex.SetPixel(x, y, Color.clear);
                    else if (d >= radius - border) tex.SetPixel(x, y, borderCol);
                    else tex.SetPixel(x, y, fill);
                }
            }
            tex.Apply();
            return tex;
        }

        static Texture2D BuildClockIcon(int size)
        {
            var tex = BuildCircle(size, 26f, PaperCream, 5f, InkDark);
            int c = size / 2;
            for (int y = c; y < c + 14; y++) { tex.SetPixel(c, y, InkDark); tex.SetPixel(c + 1, y, InkDark); }
            for (int x = c; x < c + 10; x++) { tex.SetPixel(x, c, InkDark); tex.SetPixel(x, c + 1, InkDark); }
            tex.Apply();
            return tex;
        }

        static Texture2D BuildShieldIcon(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color fill = new Color(0.20f, 0.72f, 0.36f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - size * 0.5f) / (size * 0.38f);
                    float ny = (y - size * 0.5f) / (size * 0.42f);
                    float maxW = ny > 0f ? 0.9f : Mathf.Lerp(0.05f, 0.9f, (ny + 0.9f) / 0.9f);
                    bool inside = ny <= 0.85f && ny >= -0.9f && Mathf.Abs(nx) <= maxW;
                    bool edge = inside && (ny > 0.72f || ny < -0.75f || Mathf.Abs(nx) > maxW - 0.16f);
                    tex.SetPixel(x, y, edge ? InkDark : (inside ? fill : Color.clear));
                }
            }
            tex.Apply();
            return tex;
        }

        static Texture2D BuildBoxIcon(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color box = new Color(0.95f, 0.62f, 0.16f);
            Color lid = new Color(0.85f, 0.22f, 0.12f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool inBox = x >= 10 && x <= size - 10 && y >= 10 && y <= 38;
                    bool inLid = x >= 8 && x <= size - 8 && y >= 39 && y <= 50;
                    if (inBox)
                    {
                        bool b = x < 13 || x > size - 13 || y < 13;
                        tex.SetPixel(x, y, b ? InkDark : box);
                    }
                    else if (inLid)
                    {
                        bool b = x < 11 || x > size - 11 || y > 47 || y < 41;
                        tex.SetPixel(x, y, b ? InkDark : lid);
                    }
                    else tex.SetPixel(x, y, Color.clear);
                }
            }
            tex.Apply();
            return tex;
        }

        static Texture2D BuildTruckIcon(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color body = new Color(0.95f, 0.62f, 0.16f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool mainBody = x >= 8 && x <= 44 && y >= 18 && y <= 46;
                    bool cab = x >= 44 && x <= 56 && y >= 18 && y <= 36;
                    bool w1 = Vector2.Distance(new Vector2(x, y), new Vector2(20, 16)) <= 6.5f;
                    bool w2 = Vector2.Distance(new Vector2(x, y), new Vector2(46, 16)) <= 6.5f;
                    if (w1 || w2) tex.SetPixel(x, y, InkDark);
                    else if (mainBody || cab) tex.SetPixel(x, y, body);
                    else tex.SetPixel(x, y, Color.clear);
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
