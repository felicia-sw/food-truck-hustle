using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace FoodTruckHustle.EditorTools
{
    /// <summary>
    /// Generates crisp, handcrafted pixel-voxel street-food UI sprites (chamfered parchment &amp; espresso wood panels,
    /// chunky 3D arcade buttons, thermal POS receipt with pixel zigzag, inspector wax-seal stamp, striped awning,
    /// and true pixel-art icons with Point filtering) into Assets/FoodTruckHustle/UI/Sprites/.
    /// </summary>
    public static class UIGraphicGenerator
    {
        public const string SpriteDir = "Assets/FoodTruckHustle/UI/Sprites/";

        // Cohesive Voxel Korean Street-Food (Pojangmacha) Palette
        static readonly Color InkDark      = Hex("#22130D");
        static readonly Color PaperCream   = Hex("#FFF4DF");
        static readonly Color PaperHi      = Hex("#FFFBF0");
        static readonly Color PaperLip     = Hex("#E0C7A0");
        static readonly Color WoodDark     = Hex("#311E15");
        static readonly Color WoodHi       = Hex("#4C3022");
        static readonly Color WoodShadow   = Hex("#1D110B");
        static readonly Color Gochujang    = Hex("#D9381E");
        static readonly Color GochujangHi  = Hex("#F2593E");
        static readonly Color GochujangDk  = Hex("#9E2210");
        static readonly Color HoneyGold    = Hex("#F5AE24");
        static readonly Color GoldHi       = Hex("#FFE073");
        static readonly Color GoldDk       = Hex("#B8730B");
        static readonly Color Scallion     = Hex("#2FA855");
        static readonly Color ScallionHi   = Hex("#68D988");
        static readonly Color ScallionDk   = Hex("#1D6E37");
        static readonly Color SteelLight   = Hex("#D8E2E8");
        static readonly Color SteelMid     = Hex("#8FA3B0");

        [MenuItem("Food Truck Hustle/Regenerate Pixel UI Sprites")]
        public static void EnsureAllSprites()
        {
            Directory.CreateDirectory(SpriteDir);

            // Pixel-stepped 9-slice panels (chamfered voxel corners, 3px dark ink border, crisp top shine + bottom bevel)
            SaveSprite("UI_CardRounded.png",  BuildVoxelPanel(48, 48, 3, 2, PaperCream, PaperHi, PaperLip, InkDark), new Vector4(12, 12, 12, 12));
            SaveSprite("UI_WoodBadge.png",    BuildVoxelPanel(48, 32, 3, 2, WoodDark, WoodHi, WoodShadow, InkDark),  new Vector4(10, 10, 10, 10));
            SaveSprite("UI_ButtonBevel.png",  BuildVoxelPanel(48, 32, 3, 2, Color.white, Color.white, new Color(0.76f, 0.74f, 0.72f, 1f), InkDark, addTopSheen: true), new Vector4(10, 10, 10, 10));
            SaveSprite("UI_BarTrack.png",     BuildBarTrack(32, 16), new Vector4(6, 4, 6, 4));
            SaveSprite("UI_BarFill.png",      BuildBarFill(16, 16), Vector4.zero);
            SaveSprite("UI_AwningStripe.png", BuildPixelAwning(128, 24), Vector4.zero);
            SaveSprite("UI_ReceiptBody.png",  BuildPixelReceiptBody(48, 48), new Vector4(10, 4, 10, 10));
            SaveSprite("UI_ReceiptZigzag.png", BuildPixelReceiptZigzag(64, 10), Vector4.zero);
            SaveSprite("UI_CrosshairRing.png", BuildPixelCrosshair(), Vector4.zero);
            SaveSprite("UI_BadgeCircle.png",  BuildPixelStampSeal(48), Vector4.zero);

            // Handcrafted Pixel-Art Icons (drawn on crisp pixel grids, upscaled 2x cleanly)
            SaveSprite("UI_Icon_Coin.png",       Upscale2x(BuildCoinIcon()), Vector4.zero);
            SaveSprite("UI_Icon_Clock.png",      Upscale2x(BuildClockIcon()), Vector4.zero);
            SaveSprite("UI_Icon_Hygiene.png",    Upscale2x(BuildShieldIcon()), Vector4.zero);
            SaveSprite("UI_Icon_ChickenBox.png", Upscale2x(BuildChickenBoxIcon()), Vector4.zero);
            SaveSprite("UI_Icon_Truck.png",      Upscale2x(BuildTruckIcon()), Vector4.zero);

            AssetDatabase.Refresh();
        }

        public static Sprite Load(string fileName) =>
            AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + fileName);

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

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
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
        }

        static Texture2D Upscale2x(Texture2D src)
        {
            int w = src.width * 2, h = src.height * 2;
            var dst = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < src.height; y++)
            {
                for (int x = 0; x < src.width; x++)
                {
                    Color c = src.GetPixel(x, y);
                    dst.SetPixel(x * 2,     y * 2,     c);
                    dst.SetPixel(x * 2 + 1, y * 2,     c);
                    dst.SetPixel(x * 2,     y * 2 + 1, c);
                    dst.SetPixel(x * 2 + 1, y * 2 + 1, c);
                }
            }
            dst.Apply();
            Object.DestroyImmediate(src);
            return dst;
        }

        static Texture2D BuildVoxelPanel(int w, int h, int chamfer, int border, Color fill, Color topHi, Color bottomLip, Color borderCol, bool addTopSheen = false)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int dx = Mathf.Min(x, w - 1 - x);
                    int dy = Mathf.Min(y, h - 1 - y);
                    int cornerDist = dx + dy;

                    if (cornerDist < chamfer)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    bool isBorder = dx < border || dy < border || cornerDist < chamfer + border;
                    if (isBorder)
                    {
                        tex.SetPixel(x, y, borderCol);
                        continue;
                    }

                    // Bottom 3D press-lip (3px tall)
                    if (y < border + 3)
                    {
                        tex.SetPixel(x, y, bottomLip);
                    }
                    // Top crisp highlight strip (2px tall)
                    else if (y >= h - border - 2)
                    {
                        tex.SetPixel(x, y, addTopSheen ? new Color(1f, 1f, 1f, 1f) : topHi);
                    }
                    else
                    {
                        // Subtle light modulation when button is white-tinted so top highlight pops
                        Color c = addTopSheen ? new Color(0.93f, 0.93f, 0.93f, 1f) : fill;
                        tex.SetPixel(x, y, c);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        static Texture2D BuildBarTrack(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color trackDark = Hex("#24150E");
            Color trackMid  = Hex("#3A2419");
            Color trackHi   = Hex("#4E3224");
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int dx = Mathf.Min(x, w - 1 - x);
                    int dy = Mathf.Min(y, h - 1 - y);
                    if (dx + dy < 2) { tex.SetPixel(x, y, Color.clear); continue; }
                    if (dx < 2 || dy < 2 || dx + dy < 4) { tex.SetPixel(x, y, InkDark); continue; }
                    if (y >= h - 4) tex.SetPixel(x, y, trackDark);       // recessed inner shadow at top
                    else if (y <= 3) tex.SetPixel(x, y, trackHi);         // faint rim light at bottom
                    else tex.SetPixel(x, y, trackMid);
                }
            }
            tex.Apply();
            return tex;
        }

        static Texture2D BuildBarFill(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float k = (float)y / (h - 1);
                float v = k >= 0.72f ? 1.0f : (k <= 0.22f ? 0.78f : 0.92f);
                var col = new Color(v, v, v, 1f);
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, col);
            }
            tex.Apply();
            return tex;
        }

        static Texture2D BuildPixelAwning(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            const int stripeW = 16; // 8 chunky awning scallops across 128px
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int stripeIdx = x / stripeW;
                    int lx = x % stripeW;
                    bool isRed = (stripeIdx % 2) == 0;

                    // Crisp chunky pixel-stepped scallop along bottom 6px
                    int edge = Mathf.Min(lx, stripeW - 1 - lx);
                    int scallopCut = edge == 0 ? 5 : (edge == 1 ? 3 : (edge == 2 ? 1 : 0));
                    if (y < scallopCut)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    bool isBottomOutline = y < scallopCut + 2;
                    bool isTopOutline = y >= h - 2;
                    bool isSideOutline = x < 2 || x >= w - 2;
                    if (isBottomOutline || isTopOutline || isSideOutline)
                    {
                        tex.SetPixel(x, y, InkDark);
                        continue;
                    }

                    Color baseCol = isRed ? Gochujang : PaperCream;
                    Color hiCol   = isRed ? GochujangHi : PaperHi;
                    Color dkCol   = isRed ? GochujangDk : PaperLip;

                    if (y < scallopCut + 5) tex.SetPixel(x, y, dkCol);
                    else if (lx <= 3 && y >= h - 6) tex.SetPixel(x, y, hiCol);
                    else if (lx >= stripeW - 2) tex.SetPixel(x, y, dkCol);
                    else tex.SetPixel(x, y, baseCol);
                }
            }
            tex.Apply();
            return tex;
        }

        static Texture2D BuildPixelReceiptBody(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int dx = Mathf.Min(x, w - 1 - x);
                    int dyTop = h - 1 - y;
                    if (dx + dyTop < 2) { tex.SetPixel(x, y, Color.clear); continue; }
                    bool isBorder = dx < 2 || dyTop < 2 || (dx + dyTop < 4);
                    if (isBorder) tex.SetPixel(x, y, InkDark);
                    else if (dyTop < 5) tex.SetPixel(x, y, PaperHi);
                    else if (dx == 2 || dx == 3) tex.SetPixel(x, y, PaperLip);
                    else tex.SetPixel(x, y, PaperCream);
                }
            }
            tex.Apply();
            return tex;
        }

        static Texture2D BuildPixelReceiptZigzag(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int lx = x % 8;
                    int tooth = lx < 4 ? lx : 7 - lx; // 0,1,2,3,3,2,1,0
                    int cutY = tooth * 2;
                    if (y < cutY) tex.SetPixel(x, y, Color.clear);
                    else if (y < cutY + 2 || x < 2 || x >= w - 2) tex.SetPixel(x, y, InkDark);
                    else if (y < cutY + 4) tex.SetPixel(x, y, PaperLip);
                    else tex.SetPixel(x, y, PaperCream);
                }
            }
            tex.Apply();
            return tex;
        }

        static Texture2D BuildPixelStampSeal(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float c = (size - 1) * 0.5f;
            Color sealFill = new Color(1f, 0.96f, 0.90f, 0.92f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c, dy = y - c;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    // 12-scallop notched inspector rubber stamp
                    float outerR = (size * 0.44f) + Mathf.Cos(ang * 12f) * 1.6f;
                    float innerRingOuter = size * 0.35f;
                    float innerRingInner = size * 0.31f;

                    if (dist > outerR) tex.SetPixel(x, y, Color.clear);
                    else if (dist >= outerR - 2.6f) tex.SetPixel(x, y, Gochujang);
                    else if (dist <= innerRingOuter && dist >= innerRingInner) tex.SetPixel(x, y, Gochujang);
                    else tex.SetPixel(x, y, sealFill);
                }
            }
            tex.Apply();
            return tex;
        }

        static Texture2D BuildPixelCrosshair()
        {
            string[] art =
            {
                ".......oo.......",
                "......oWWo......",
                ".....oW..Wo.....",
                "....oW....Wo....",
                "...oW......Wo...",
                "..oW........Wo..",
                ".oW....oo....Wo.",
                "oW....oWWo....Wo",
                "oW....oWWo....Wo",
                ".oW....oo....Wo.",
                "..oW........Wo..",
                "...oW......Wo...",
                "....oW....Wo....",
                ".....oW..Wo.....",
                "......oWWo......",
                ".......oo......."
            };
            return RenderPixelArt(art, new Dictionary<char, Color>
            {
                { 'o', InkDark },
                { 'W', PaperCream }
            });
        }

        static Texture2D BuildCoinIcon()
        {
            string[] art =
            {
                "....oooooooo....",
                "..ooHHHHHHHHoo..",
                ".oHHGGGGGGGGDDo.",
                ".oHGGoWWWWooGDo.",
                "oHGGGGGooGGGGGDo",
                "oHGGGooooooGGGDo",
                "oHGGooGooGGGGGDo",
                "oHGGooGooGGGGGDo",
                "oHGGGooooooGGGDo",
                "oHGGGGGooGooGGDo",
                "oHGGGGGooGooGGDo",
                "oHGGGooooooGGGDo",
                "oHGGGGGooGGGGGDo",
                ".oDGGGGGGGGGGDo.",
                ".oDDGGGGGGGGDDo.",
                "..ooDDDDDDDDoo..",
                "....oooooooo...."
            };
            return RenderPixelArt(art, new Dictionary<char, Color>
            {
                { 'o', InkDark },
                { 'H', GoldHi },
                { 'G', HoneyGold },
                { 'D', GoldDk },
                { 'W', PaperHi }
            });
        }

        static Texture2D BuildClockIcon()
        {
            string[] art =
            {
                "..oooo....oooo..",
                ".oGGGGooooGGGGo.",
                ".oGGooRRRRooGGo.",
                "..ooRRWWWWWRRoo.",
                ".oRRWWWWWooWWWRo",
                ".oRWWWWWWoWWWWWR",
                "oRWWWWWWWoWWWWWR",
                "oRWWWWWWWoWWWWWR",
                "oRWWWWWWWoWWWWWR",
                "oRWWWWWWWooooWWR",
                "oRWWWWWWWWWWWRoR",
                ".oRWWWWWWWWWWRo.",
                ".oRRWWWWWWWWWRo.",
                "..ooRRRRRRRRoo..",
                "..oDoo....ooDo..",
                "..ooo......ooo.."
            };
            return RenderPixelArt(art, new Dictionary<char, Color>
            {
                { 'o', InkDark },
                { 'G', HoneyGold },
                { 'D', GoldDk },
                { 'R', Gochujang },
                { 'W', PaperCream }
            });
        }

        static Texture2D BuildShieldIcon()
        {
            string[] art =
            {
                "....oooooooo....",
                "..ooHHHHHHHHoo..",
                ".oHHGGGGGGGGDDo.",
                ".oHGGGGGGGGGGDo.",
                ".oHGGGGGGGGWGDo.",
                ".oHGGGGGGGWWGDo.",
                ".oHGGWGGGWWGGDo.",
                ".oHGGWWGWWGGGDo.",
                "..oHGWWWWGGGDo..",
                "..oHGGWWGGGGDo..",
                "...oHGGGGGGDo...",
                "...oHGGGGGGDo...",
                "....oHGGGGDo....",
                ".....oHGGDo.....",
                "......oDDo......",
                ".......oo......."
            };
            return RenderPixelArt(art, new Dictionary<char, Color>
            {
                { 'o', InkDark },
                { 'H', ScallionHi },
                { 'G', Scallion },
                { 'D', ScallionDk },
                { 'W', PaperHi }
            });
        }

        static Texture2D BuildChickenBoxIcon()
        {
            string[] art =
            {
                "......oooo......",
                ".....oWWWWo.....",
                "....ooGGWWoo....",
                "...oHHGGGGDDo...",
                "..oHHGGGGGGDDo..",
                ".oooooooooooooo.",
                "oRRRRRRRRRRRRRRo",
                "oRrrrrrrrrrrrrRo",
                "oooooooooooooooo",
                ".oPPPGGGGGGPPPo.",
                ".oPPGGGGGGGGPPo.",
                ".oPPGGPPPPGGPPo.",
                ".oPPGGGGGGGGPPo.",
                ".oPPPLLLLLLPPPo.",
                "..oLLLLLLLLLLo..",
                "..oooooooooooo.."
            };
            return RenderPixelArt(art, new Dictionary<char, Color>
            {
                { 'o', InkDark },
                { 'W', PaperHi },
                { 'H', GoldHi },
                { 'G', HoneyGold },
                { 'D', GoldDk },
                { 'R', Gochujang },
                { 'r', GochujangDk },
                { 'P', PaperCream },
                { 'L', PaperLip }
            });
        }

        static Texture2D BuildTruckIcon()
        {
            string[] art =
            {
                "....oooooooooooo....",
                "...oRRRRRRRRRRRRo...",
                "..oRWWRRWWRRWWRRWo..",
                "..oooooooooooooooo..",
                ".oPPWWWWWWWWPPPPPoo.",
                ".oPPWSSSSSSWPPBBPPo.",
                ".oPPWSSSSSSWPPBBPPo.",
                ".oPPWWWWWWWWPPPPPGG.",
                ".oRRRRRRRRRRRRRRRRo.",
                ".oRRRRRRRRRRRRRRRRo.",
                ".oDDDDDDDDDDDDDDDDo.",
                "..ooWWoo....ooWWoo..",
                "..oWDDWo....oWDDWo..",
                "...oooo......oooo..."
            };
            return RenderPixelArt(art, new Dictionary<char, Color>
            {
                { 'o', InkDark },
                { 'R', Gochujang },
                { 'D', GochujangDk },
                { 'W', PaperHi },
                { 'P', PaperCream },
                { 'S', WoodDark },
                { 'B', SteelMid },
                { 'G', GoldHi }
            });
        }

        static Texture2D RenderPixelArt(string[] rows, Dictionary<char, Color> palette)
        {
            int h = rows.Length;
            int w = rows[0].Length;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int r = 0; r < h; r++)
            {
                int y = h - 1 - r; // row 0 is top
                string row = rows[r];
                for (int x = 0; x < w; x++)
                {
                    char ch = x < row.Length ? row[x] : '.';
                    tex.SetPixel(x, y, palette.TryGetValue(ch, out var c) ? c : Color.clear);
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
