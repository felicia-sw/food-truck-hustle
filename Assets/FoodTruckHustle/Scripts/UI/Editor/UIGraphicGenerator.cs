using System.IO;
using UnityEditor;
using UnityEngine;

namespace FoodTruckHustle.EditorTools
{
    /// <summary>
    /// Generates crisp procedural PNG sprites (9-sliced rounded panels, awning stripes,
    /// crosshair ring, and flat HUD icons) into Assets/FoodTruckHustle/UI/Sprites/
    /// so PF_MainCanvasUI has cohesive Korean Fried Chicken food-truck graphics with zero external dependencies.
    /// </summary>
    public static class UIGraphicGenerator
    {
        public const string SpriteDir = "Assets/FoodTruckHustle/UI/Sprites/";

        public static void EnsureAllSprites()
        {
            Directory.CreateDirectory(SpriteDir);

            SaveSprite("UI_CardRounded.png", BuildRoundedRect(128, 128, 22, 3, Color.white, new Color(1f, 1f, 1f, 0.25f)), new Vector4(26, 26, 26, 26));
            SaveSprite("UI_PillRounded.png", BuildRoundedRect(128, 64, 30, 2, Color.white, new Color(1f, 1f, 1f, 0.3f)), new Vector4(30, 16, 30, 16));
            SaveSprite("UI_AwningStripe.png", BuildAwningStripe(128, 32), Vector4.zero);
            SaveSprite("UI_CrosshairRing.png", BuildRing(64, 24f, 4f, Color.white), Vector4.zero);
            SaveSprite("UI_BadgeCircle.png", BuildCircle(128, 58f, Color.white, 5f, new Color(1f, 0.92f, 0.65f, 1f)), Vector4.zero);
            SaveSprite("UI_Icon_Coin.png", BuildCircle(64, 26f, new Color(1f, 0.80f, 0.20f), 4f, new Color(0.85f, 0.52f, 0.08f)), Vector4.zero);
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

        static Texture2D BuildRoundedRect(int w, int h, int radius, int borderPx, Color fill, Color borderCol)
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
                        tex.SetPixel(x, y, isBorder ? borderCol : fill);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        static Texture2D BuildAwningStripe(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color red = new Color(0.84f, 0.22f, 0.16f, 1f);
            Color cream = new Color(0.99f, 0.94f, 0.85f, 1f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool isRed = ((x / 16) % 2) == 0;
                    // Scalloped bottom edge
                    int localX = x % 16;
                    float dx = localX - 7.5f;
                    float scallopH = Mathf.Sqrt(Mathf.Max(0f, 64f - dx * dx));
                    if (y < 8 - scallopH)
                        tex.SetPixel(x, y, Color.clear);
                    else
                        tex.SetPixel(x, y, isRed ? red : cream);
                }
            }
            tex.Apply();
            return tex;
        }

        static Texture2D BuildRing(int size, float radius, float thickness, Color col)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    bool onRing = Mathf.Abs(d - radius) <= thickness * 0.5f;
                    bool centerDot = d <= 3f;
                    tex.SetPixel(x, y, (onRing || centerDot) ? col : Color.clear);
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
            var tex = BuildCircle(size, 26f, new Color(0.18f, 0.25f, 0.36f), 4f, new Color(0.99f, 0.78f, 0.35f));
            int c = size / 2;
            for (int y = c; y < c + 15; y++) tex.SetPixel(c, y, Color.white);
            for (int x = c; x < c + 11; x++) tex.SetPixel(x, c, Color.white);
            tex.Apply();
            return tex;
        }

        static Texture2D BuildShieldIcon(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color fill = new Color(0.22f, 0.82f, 0.48f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - size * 0.5f) / (size * 0.38f);
                    float ny = (y - size * 0.5f) / (size * 0.42f);
                    bool inside = ny <= 0.85f && ny >= -0.9f && Mathf.Abs(nx) <= (ny > 0f ? 0.9f : Mathf.Lerp(0.05f, 0.9f, (ny + 0.9f) / 0.9f));
                    tex.SetPixel(x, y, inside ? fill : Color.clear);
                }
            }
            tex.Apply();
            return tex;
        }

        static Texture2D BuildBoxIcon(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color box = new Color(0.95f, 0.58f, 0.18f);
            Color lid = new Color(0.84f, 0.24f, 0.16f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    if (x >= 10 && x <= size - 10 && y >= 10 && y <= 38)
                        tex.SetPixel(x, y, box);
                    else if (x >= 8 && x <= size - 8 && y >= 39 && y <= 50)
                        tex.SetPixel(x, y, lid);
                    else
                        tex.SetPixel(x, y, Color.clear);
                }
            }
            tex.Apply();
            return tex;
        }

        static Texture2D BuildTruckIcon(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color body = new Color(0.98f, 0.76f, 0.42f);
            Color wheel = new Color(0.15f, 0.18f, 0.22f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool mainBody = x >= 8 && x <= 44 && y >= 18 && y <= 46;
                    bool cab = x >= 44 && x <= 56 && y >= 18 && y <= 36;
                    bool w1 = Vector2.Distance(new Vector2(x, y), new Vector2(20, 16)) <= 6.5f;
                    bool w2 = Vector2.Distance(new Vector2(x, y), new Vector2(46, 16)) <= 6.5f;
                    if (w1 || w2) tex.SetPixel(x, y, wheel);
                    else if (mainBody || cab) tex.SetPixel(x, y, body);
                    else tex.SetPixel(x, y, Color.clear);
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
