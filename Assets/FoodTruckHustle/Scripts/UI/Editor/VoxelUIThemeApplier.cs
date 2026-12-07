using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace FoodTruckHustle.EditorTools
{
    /// <summary>
    /// Applies the handcrafted "Crispy Pixel Street-Food" UI theme across PF_MainCanvasUI, PF_SupplierUI,
    /// and MapSelect.unity:
    /// - Replaces Unity's default LegacyRuntime font with PixelifySans everywhere
    /// - Rebuilds all UI sprites as crisp Point-filtered pixel-voxel art (UIGraphicGenerator)
    /// - Upgrades DailyRecap into a clean 2-column thermal POS receipt with highlighted Net Profit row &amp; tilted seal
    /// - Adds a hanging kitchen clip bar to ActiveOrderTicket and docks it cleanly below Cash/Clock
    /// - Restyles PF_SupplierUI from flat dark-navy into a warm K-Street Food handheld smartphone
    /// Idempotent — safe to run repeatedly without breaking serialized references.
    /// </summary>
    public static class VoxelUIThemeApplier
    {
        const string DisplayFontPath = "Assets/FoodTruckHustle/Fonts/Fredoka-Bold.ttf";
        const string BodyFontPath    = "Assets/FoodTruckHustle/Fonts/Nunito-Bold.ttf";
        const string SoftFontPath    = "Assets/FoodTruckHustle/Fonts/Nunito-SemiBold.ttf";
        const string HudPath         = "Assets/FoodTruckHustle/Prefabs/PF_MainCanvasUI.prefab";
        const string PhonePath       = "Assets/FoodTruckHustle/Prefabs/PF_SupplierUI.prefab";
        const string MapScenePath    = "Assets/FoodTruckHustle/Scenes/MapSelect.unity";

        static readonly Color InkDark      = Hex("#22130D");
        static readonly Color InkMuted     = Hex("#5C3D28");
        static readonly Color PaperCream   = Hex("#FFF4DF");
        static readonly Color PaperCard    = Hex("#F7E6C4");
        static readonly Color WoodDark     = Hex("#311E15");
        static readonly Color Gochujang    = Hex("#D9381E");
        static readonly Color HoneyGold    = Hex("#F0A422");
        static readonly Color Scallion     = Hex("#2E9E50");
        static readonly Color WarmWhite    = Hex("#FFFBF2");

        [MenuItem("Food Truck Hustle/Apply Voxel Street-Food UI Theme")]
        public static void ApplyAll()
        {
            UIGraphicGenerator.EnsureAllSprites();

            AssetDatabase.Refresh();
            Font displayFont = AssetDatabase.LoadAssetAtPath<Font>(DisplayFontPath);
            Font bodyFont    = AssetDatabase.LoadAssetAtPath<Font>(BodyFontPath);
            Font softFont    = AssetDatabase.LoadAssetAtPath<Font>(SoftFontPath) ?? bodyFont;
            if (displayFont == null || bodyFont == null)
            {
                Debug.LogError("[VoxelUIThemeApplier] Fredoka-Bold.ttf or Nunito-Bold.ttf not found in Fonts/");
                return;
            }

            StyleMainCanvasPrefab(displayFont, bodyFont, softFont);
            StyleSupplierPhonePrefab(displayFont, bodyFont, softFont);
            StyleMapSelectScene(displayFont, bodyFont);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[VoxelUIThemeApplier] Applied Fredoka + Nunito Voxel Street-Food UI Theme across MainCanvas, Phone, and MapSelect.");
        }

        static void StyleMainCanvasPrefab(Font displayFont, Font bodyFont, Font softFont)
        {
            var root = PrefabUtility.LoadPrefabContents(HudPath);
            try
            {
                Sprite cardSprite   = UIGraphicGenerator.Load("UI_CardRounded.png");
                Sprite woodSprite   = UIGraphicGenerator.Load("UI_WoodBadge.png");
                Sprite btnSprite    = UIGraphicGenerator.Load("UI_ButtonBevel.png");
                Sprite trackSprite  = UIGraphicGenerator.Load("UI_BarTrack.png");
                Sprite fillSprite   = UIGraphicGenerator.Load("UI_BarFill.png");
                Sprite awningSprite = UIGraphicGenerator.Load("UI_AwningStripe.png");
                Sprite receiptBody  = UIGraphicGenerator.Load("UI_ReceiptBody.png");
                Sprite receiptZig   = UIGraphicGenerator.Load("UI_ReceiptZigzag.png");
                Sprite stampSprite  = UIGraphicGenerator.Load("UI_BadgeCircle.png");

                // 1. Apply crisp Nunito-Bold as the readable base font globally (Display headers get Fredoka-Bold below)
                foreach (var txt in root.GetComponentsInChildren<Text>(true))
                {
                    txt.font = bodyFont;
                    txt.fontStyle = FontStyle.Normal;
                }

                // 2. Style HUD elements (Timer, Cash, Hygiene, Order Ticket, Prompt, Hints)
                var safeZone = root.transform.Find("HUD_Panel/SafeZone");
                if (safeZone != null)
                {
                    // Cash tile: warm cream voxel card + chunky Fredoka money readout
                    StyleImage(safeZone.Find("CashTag"), cardSprite, Color.white, Image.Type.Sliced);
                    var moneyTxt = GetText(safeZone, "CashTag/MoneyText");
                    if (moneyTxt != null)
                    {
                        moneyTxt.font = displayFont;
                        moneyTxt.color = Hex("#1F7A3A");
                        moneyTxt.fontStyle = FontStyle.Normal;
                        EnsureShadow(moneyTxt.gameObject, new Color(0.13f, 0.07f, 0.04f, 0.25f), new Vector2(0f, -2f));
                    }

                    // Timer / Clock signboard: dark pojangmacha wood board + bright Fredoka clock
                    StyleImage(safeZone.Find("ClockSign"), woodSprite, Color.white, Image.Type.Sliced);
                    var clockTxt = GetText(safeZone, "ClockSign/ClockText");
                    if (clockTxt != null)
                    {
                        clockTxt.font = displayFont;
                        clockTxt.color = WarmWhite;
                        clockTxt.fontSize = 27;
                        EnsureShadow(clockTxt.gameObject, new Color(0f, 0f, 0f, 0.55f), new Vector2(0f, -2f));
                    }
                    var phaseTxt = GetText(safeZone, "ClockSign/PhaseText");
                    if (phaseTxt != null)
                    {
                        phaseTxt.font = bodyFont;
                        phaseTxt.color = Hex("#FFD35C");
                        phaseTxt.fontSize = 16;
                    }
                    StyleImage(safeZone.Find("ClockSign/DayProgressBG"), trackSprite, Color.white, Image.Type.Sliced);
                    StyleImage(safeZone.Find("ClockSign/DayProgressBG/DayProgressFill"), fillSprite, Hex("#38B6F0"), Image.Type.Filled);

                    // Hygiene card
                    StyleImage(safeZone.Find("HygieneCard"), cardSprite, Color.white, Image.Type.Sliced);
                    StyleImage(safeZone.Find("HygieneCard/HygieneBarBG"), trackSprite, Color.white, Image.Type.Sliced);
                    StyleImage(safeZone.Find("HygieneCard/LiveGradeBadge"), stampSprite, Color.white, Image.Type.Simple);
                    var hygTxt = GetText(safeZone, "HygieneCard/HygieneBarBG/HygieneText");
                    if (hygTxt != null)
                    {
                        hygTxt.font = bodyFont;
                        hygTxt.color = WarmWhite;
                        hygTxt.fontSize = 21;
                        EnsureShadow(hygTxt.gameObject, new Color(0f, 0f, 0f, 0.7f), new Vector2(0f, -2f));
                    }
                    var gradeTxt = GetText(safeZone, "HygieneCard/LiveGradeBadge/LiveGradeText");
                    if (gradeTxt != null)
                    {
                        gradeTxt.font = displayFont;
                        gradeTxt.color = Gochujang;
                        gradeTxt.fontSize = 30;
                    }

                    // Truck badge
                    StyleImage(safeZone.Find("TruckSign"), woodSprite, Color.white, Image.Type.Sliced);
                    var truckTxt = GetText(safeZone, "TruckSign/TruckStatusText");
                    if (truckTxt != null)
                    {
                        truckTxt.font = bodyFont;
                        truckTxt.fontSize = 17;
                    }

                    // Order Ticket: hanging kitchen rail ticket docked cleanly top-left under Cash/Clock
                    var ticket = safeZone.Find("ActiveOrderTicket") as RectTransform;
                    if (ticket != null)
                    {
                        ticket.anchorMin = new Vector2(0f, 1f);
                        ticket.anchorMax = new Vector2(0f, 1f);
                        ticket.pivot = new Vector2(0f, 1f);
                        ticket.anchoredPosition = new Vector2(0f, -108f);
                        ticket.sizeDelta = new Vector2(390f, 162f);
                        StyleImage(ticket, cardSprite, Color.white, Image.Type.Sliced);

                        // Add crisp Gochujang-red kitchen rail header strip at top of ticket
                        var clipStrip = EnsureChildImage(ticket, "TicketHeaderClip", null, Gochujang);
                        var clipRt = clipStrip.rectTransform;
                        clipRt.anchorMin = new Vector2(0f, 1f);
                        clipRt.anchorMax = new Vector2(1f, 1f);
                        clipRt.pivot = new Vector2(0.5f, 1f);
                        clipRt.offsetMin = new Vector2(6f, -28f);
                        clipRt.offsetMax = new Vector2(-6f, -6f);
                        clipStrip.transform.SetAsFirstSibling();

                        var clipLbl = EnsureChildText(clipStrip.transform, "ClipLabel", "PESANAN AKTIF", displayFont, 14, TextAnchor.MiddleCenter, WarmWhite);
                        Stretch(clipLbl.rectTransform, 4f, 0f, -4f, 0f);

                        var cIcon = ticket.Find("ChickenIcon") as RectTransform;
                        if (cIcon != null)
                        {
                            cIcon.anchorMin = cIcon.anchorMax = new Vector2(0f, 1f);
                            cIcon.pivot = new Vector2(0f, 1f);
                            cIcon.anchoredPosition = new Vector2(14f, -40f);
                            cIcon.sizeDelta = new Vector2(60f, 60f);
                        }

                        var oTitle = GetText(ticket, "OrderTitle");
                        if (oTitle != null)
                        {
                            oTitle.font = displayFont;
                            oTitle.color = InkDark;
                            oTitle.fontSize = 24;
                            oTitle.alignment = TextAnchor.MiddleLeft;
                            oTitle.verticalOverflow = VerticalWrapMode.Overflow;
                            var rt = oTitle.rectTransform;
                            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                            rt.pivot = new Vector2(0f, 1f);
                            rt.anchoredPosition = new Vector2(84f, -31f);
                            rt.sizeDelta = new Vector2(292f, 38f);
                        }
                        var oSub = GetText(ticket, "OrderSub");
                        if (oSub != null)
                        {
                            oSub.font = bodyFont;
                            oSub.color = Gochujang;
                            oSub.fontSize = 18;
                            oSub.alignment = TextAnchor.MiddleLeft;
                            oSub.verticalOverflow = VerticalWrapMode.Overflow;
                            var rt = oSub.rectTransform;
                            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                            rt.pivot = new Vector2(0f, 1f);
                            rt.anchoredPosition = new Vector2(84f, -69f);
                            rt.sizeDelta = new Vector2(292f, 24f);
                        }
                        var oHint = GetText(ticket, "OrderRecipeHint");
                        if (oHint != null)
                        {
                            oHint.font = softFont;
                            oHint.color = InkMuted;
                            oHint.fontSize = 16;
                            oHint.alignment = TextAnchor.MiddleLeft;
                            oHint.verticalOverflow = VerticalWrapMode.Overflow;
                            var rt = oHint.rectTransform;
                            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                            rt.pivot = new Vector2(0f, 1f);
                            rt.anchoredPosition = new Vector2(84f, -95f);
                            rt.sizeDelta = new Vector2(292f, 24f);
                        }
                        StyleImage(ticket.Find("PatienceBG"), trackSprite, Color.white, Image.Type.Sliced);
                    }

                    // PromptBox, KeycapHintBar, FeedbackToast
                    StyleImage(safeZone.Find("PromptBox"), cardSprite, Color.white, Image.Type.Sliced);
                    var pTxt = GetText(safeZone, "PromptBox/PromptText");
                    if (pTxt != null) { pTxt.font = bodyFont; pTxt.color = InkDark; pTxt.fontSize = 22; }

                    StyleImage(safeZone.Find("KeycapHintBar"), woodSprite, new Color(1f, 1f, 1f, 0.94f), Image.Type.Sliced);
                    var kTxt = GetText(safeZone, "KeycapHintBar/KeyHintText");
                    if (kTxt != null) { kTxt.font = bodyFont; kTxt.color = PaperCream; kTxt.fontSize = 16; }

                    StyleImage(safeZone.Find("FeedbackToast"), woodSprite, Color.white, Image.Type.Sliced);
                    var fTxt = GetText(safeZone, "FeedbackToast/FeedbackText");
                    if (fTxt != null) { fTxt.font = bodyFont; fTxt.color = WarmWhite; fTxt.fontSize = 20; }
                }

                // 3. Main Menu & Pause Menu polish
                StyleMenuPanel(root.transform.Find("MainMenu_Panel/MenuBoard"), cardSprite, awningSprite, btnSprite, displayFont);
                StyleMenuPanel(root.transform.Find("PauseMenu_Panel/PauseBoard"), cardSprite, awningSprite, btnSprite, displayFont);
                StyleImage(root.transform.Find("MainMenu_Panel/MainMenuVolumeWidget"), woodSprite, Color.white, Image.Type.Sliced);
                StyleImage(root.transform.Find("PauseMenu_Panel/PauseVolumeWidget"), woodSprite, Color.white, Image.Type.Sliced);

                // 4. Daily Recap — Full 2-Column Thermal POS Receipt Redesign!
                StyleDailyRecap(root.transform.Find("DailyRecap_Panel"), receiptBody, receiptZig, btnSprite, stampSprite, displayFont, bodyFont, softFont);

                // 5. DayFailed Story Screen — warm dramatic typography & chunky buttons
                var failPanel = root.transform.Find("DayFailedStory_Panel");
                if (failPanel != null)
                {
                    var bg = failPanel.GetComponent<Image>();
                    if (bg != null) bg.color = new Color(0.08f, 0.04f, 0.03f, 0.92f);

                    var col = failPanel.Find("StoryColumn");
                    if (col != null)
                    {
                        var ch = GetText(col, "ChapterLabel");
                        if (ch != null) { ch.font = displayFont; ch.color = HoneyGold; ch.fontSize = 18; }
                        var hl = GetText(col, "StoryHeadline");
                        if (hl != null)
                        {
                            hl.font = displayFont;
                            hl.color = WarmWhite;
                            hl.fontSize = 44;
                            EnsureShadow(hl.gameObject, new Color(0f, 0f, 0f, 0.8f), new Vector2(0f, -3f));
                        }
                        var body = GetText(col, "StoryBody");
                        if (body != null) { body.font = softFont; body.color = PaperCream; body.fontSize = 23; body.lineSpacing = 1.28f; }
                        var foot = GetText(col, "StatsFootnote");
                        if (foot != null) { foot.font = bodyFont; foot.color = Hex("#D6B68A"); foot.fontSize = 17; }
                        var skip = GetText(col, "SkipHint");
                        if (skip != null)
                        {
                            skip.font = softFont;
                            skip.fontSize = 15;
                            var srt = skip.rectTransform;
                            srt.anchoredPosition = new Vector2(srt.anchoredPosition.x, srt.anchoredPosition.y + 18f);
                        }

                        StyleArcadeButton(col.Find("RetryDayButton"), btnSprite, Gochujang, WarmWhite, 22, displayFont);
                        StyleArcadeButton(col.Find("FailMainMenuButton"), btnSprite, Hex("#4C3022"), PaperCream, 20, displayFont);
                    }

                    // Push plain human Indonesian copy onto serialized fields so old prefab overrides don't linger
                    var failComp = failPanel.GetComponent<DayFailedStoryUI>();
                    if (failComp != null)
                    {
                        var fso = new SerializedObject(failComp);
                        fso.FindProperty("headlineCombined").stringValue = "Hari Ini Berat";
                        fso.FindProperty("headlineOrdersFailed").stringValue = "Banyak Pembeli Kabur";
                        fso.FindProperty("headlineNegativeMargin").stringValue = "Hari Ini Masih Rugi";
                        fso.FindProperty("headlineLowHygiene").stringValue = "Dapur Terlalu Kotor";
                        fso.FindProperty("storyOrdersFailed").stringValue = "Antrean kelamaan nunggu, jadi banyak pembeli yang batal pesan.";
                        fso.FindProperty("storyNegativeMargin").stringValue = "Uang masuk hari ini belum nutup modal belanja bahan. Besok atur stok biar nggak kebanyakan sisa.";
                        fso.FindProperty("storyLowHygiene").stringValue = "Dapur berantakan bikin pembeli ragu. Besok sempatkan cuci tangan dan buang sampah kardus.";
                        fso.FindProperty("storyClosingLine").stringValue = "Istirahat dulu. Besok Althaf coba lagi dari pagi biar truk Mama aman!";
                        fso.ApplyModifiedPropertiesWithoutUndo();
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(root, HudPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void StyleMenuPanel(Transform board, Sprite cardSprite, Sprite awningSprite, Sprite btnSprite, Font displayFont)
        {
            if (board == null) return;
            StyleImage(board, cardSprite, Color.white, Image.Type.Sliced);
            var awning = board.Find("Awning");
            if (awning != null)
            {
                StyleImage(awning, awningSprite, Color.white, Image.Type.Simple);
                var art = awning as RectTransform;
                if (art != null) art.sizeDelta = new Vector2(art.sizeDelta.x, 42f);
            }

            foreach (var txt in board.GetComponentsInChildren<Text>(true))
            {
                if (txt.name.Contains("Title"))
                {
                    txt.font = displayFont;
                    txt.color = InkDark;
                    txt.fontStyle = FontStyle.Normal;
                    EnsureShadow(txt.gameObject, new Color(0.85f, 0.22f, 0.12f, 0.22f), new Vector2(0f, -3f));
                }
            }

            foreach (var btn in board.GetComponentsInChildren<Button>(true))
            {
                Color tint = Gochujang;
                Color labelCol = WarmWhite;
                string n = btn.name.ToLowerInvariant();
                if (n.Contains("quit") || n.Contains("mainmenu"))
                {
                    tint = Hex("#4E3224");
                    labelCol = PaperCream;
                }
                else if (n.Contains("restart") || n.Contains("howto") || n.Contains("continue"))
                {
                    tint = HoneyGold;
                    labelCol = InkDark;
                }
                StyleArcadeButton(btn.transform, btnSprite, tint, labelCol, 22, displayFont);
            }
        }

        static void StyleDailyRecap(Transform recapPanel, Sprite receiptBody, Sprite receiptZig, Sprite btnSprite, Sprite stampSprite, Font displayFont, Font bodyFont, Font softFont)
        {
            if (recapPanel == null) return;
            var backdrop = recapPanel.GetComponent<Image>();
            if (backdrop != null) backdrop.color = new Color(0.08f, 0.04f, 0.03f, 0.78f);

            var receipt = recapPanel.Find("RecapReceipt") as RectTransform;
            if (receipt == null) return;

            receipt.sizeDelta = new Vector2(680f, 640f);
            StyleImage(receipt, receiptBody, Color.white, Image.Type.Sliced);
            StyleImage(receipt.Find("ReceiptZigzagBottom"), receiptZig, Color.white, Image.Type.Tiled);

            // Top Korean Street-Food Red Ribbon Header inside Receipt
            var headerRibbon = EnsureChildImage(receipt, "ReceiptHeaderRibbon", null, Gochujang);
            var hrRt = headerRibbon.rectTransform;
            hrRt.anchorMin = new Vector2(0f, 1f);
            hrRt.anchorMax = new Vector2(1f, 1f);
            hrRt.pivot = new Vector2(0.5f, 1f);
            hrRt.offsetMin = new Vector2(10f, -52f);
            hrRt.offsetMax = new Vector2(-10f, -10f);
            headerRibbon.transform.SetAsFirstSibling();

            // Reposition Eyebrow inside the red ribbon
            var eyebrow = GetText(receipt, "RecapEyebrow");
            if (eyebrow != null)
            {
                eyebrow.font = displayFont;
                eyebrow.text = "STRUK HARIAN";
                eyebrow.color = WarmWhite;
                eyebrow.fontSize = 17;
                eyebrow.alignment = TextAnchor.MiddleCenter;
                var ert = eyebrow.rectTransform;
                ert.anchorMin = new Vector2(0f, 1f);
                ert.anchorMax = new Vector2(1f, 1f);
                ert.pivot = new Vector2(0.5f, 1f);
                ert.anchoredPosition = new Vector2(0f, -14f);
                ert.sizeDelta = new Vector2(-24f, 34f);
            }

            // Big bold day title
            var title = GetText(receipt, "RecapTitle");
            if (title != null)
            {
                title.font = displayFont;
                title.color = InkDark;
                title.fontSize = 36;
                title.fontStyle = FontStyle.Normal;
                title.alignment = TextAnchor.MiddleLeft;
                var trt = title.rectTransform;
                trt.anchorMin = new Vector2(0f, 1f);
                trt.anchorMax = new Vector2(1f, 1f);
                trt.pivot = new Vector2(0.5f, 1f);
                trt.anchoredPosition = new Vector2(0f, -66f);
                trt.sizeDelta = new Vector2(-88f, 46f);
            }

            // Crisp dashed thermal divider below title
            var div1 = EnsureChildText(receipt, "ReceiptDividerTop", "- - - - - - - - - - - - - - - - - - - - - - - - - - - - -", bodyFont, 16, TextAnchor.MiddleLeft, Hex("#BDA380"));
            var d1Rt = div1.rectTransform;
            d1Rt.anchorMin = new Vector2(0f, 1f);
            d1Rt.anchorMax = new Vector2(1f, 1f);
            d1Rt.pivot = new Vector2(0.5f, 1f);
            d1Rt.anchoredPosition = new Vector2(0f, -118f);
            d1Rt.sizeDelta = new Vector2(-88f, 22f);

            // 2-Column Ledger: Left Labels (RecapSummary) + Right Values (RecapSummaryValues)
            var leftSummary = GetText(receipt, "RecapSummary");
            if (leftSummary != null)
            {
                leftSummary.font = softFont;
                leftSummary.color = InkMuted;
                leftSummary.fontSize = 21;
                leftSummary.fontStyle = FontStyle.Normal;
                leftSummary.lineSpacing = 1.08f;
                leftSummary.alignment = TextAnchor.UpperLeft;
                var lrt = leftSummary.rectTransform;
                lrt.anchorMin = new Vector2(0f, 1f);
                lrt.anchorMax = new Vector2(0.62f, 1f);
                lrt.pivot = new Vector2(0f, 1f);
                lrt.offsetMin = new Vector2(44f, -445f);
                lrt.offsetMax = new Vector2(0f, -148f);
            }

            var rightValues = EnsureChildText(receipt, "RecapSummaryValues", "", bodyFont, 21, TextAnchor.UpperRight, InkDark);
            rightValues.fontStyle = FontStyle.Normal;
            rightValues.lineSpacing = 1.08f;
            var rrt = rightValues.rectTransform;
            rrt.anchorMin = new Vector2(0.55f, 1f);
            rrt.anchorMax = new Vector2(1f, 1f);
            rrt.pivot = new Vector2(1f, 1f);
            rrt.offsetMin = new Vector2(0f, -445f);
            rrt.offsetMax = new Vector2(-44f, -148f);

            // Highlighted LABA BERSIH Box (distinct hero metric!)
            var profitBar = EnsureChildImage(receipt, "NetProfitBar", UIGraphicGenerator.Load("UI_CardRounded.png"), Hex("#DCF5DF"));
            profitBar.type = Image.Type.Sliced;
            var pbrt = profitBar.rectTransform;
            pbrt.anchorMin = new Vector2(0f, 0f);
            pbrt.anchorMax = new Vector2(1f, 0f);
            pbrt.pivot = new Vector2(0.5f, 0f);
            pbrt.anchoredPosition = new Vector2(0f, 118f);
            pbrt.sizeDelta = new Vector2(-88f, 66f);

            var profitLbl = EnsureChildText(profitBar.transform, "NetProfitLabel", "UNTUNG BERSIH", displayFont, 23, TextAnchor.MiddleLeft, InkDark);
            profitLbl.fontStyle = FontStyle.Normal;
            Stretch(profitLbl.rectTransform, 22f, 0f, -200f, 0f);

            var profitVal = EnsureChildText(profitBar.transform, "NetProfitValue", "+$0", displayFont, 32, TextAnchor.MiddleRight, Scallion);
            profitVal.fontStyle = FontStyle.Normal;
            Stretch(profitVal.rectTransform, 200f, 0f, -22f, 0f);

            // Grade Rubber Stamp Seal — crisp tilted inspector rosette clear of ledger numbers!
            var stamp = receipt.Find("GradeStamp") as RectTransform;
            if (stamp != null)
            {
                stamp.anchorMin = new Vector2(1f, 1f);
                stamp.anchorMax = new Vector2(1f, 1f);
                stamp.pivot = new Vector2(0.5f, 0.5f);
                stamp.anchoredPosition = new Vector2(-86f, -96f);
                stamp.sizeDelta = new Vector2(102f, 102f);
                stamp.localRotation = Quaternion.Euler(0f, 0f, -12f);
                StyleImage(stamp, stampSprite, Color.white, Image.Type.Simple);

                var gt = GetText(stamp, "GradeText");
                if (gt != null)
                {
                    gt.font = displayFont;
                    gt.fontSize = 20;
                    gt.fontStyle = FontStyle.Normal;
                    gt.lineSpacing = 0.92f;
                    gt.color = Gochujang;
                    gt.alignment = TextAnchor.MiddleCenter;
                }
            }

            // Action Buttons anchored cleanly at bottom of receipt!
            var nextBtn = receipt.Find("NextDayButton") as RectTransform;
            if (nextBtn != null)
            {
                nextBtn.anchorMin = new Vector2(0.5f, 0f);
                nextBtn.anchorMax = new Vector2(0.5f, 0f);
                nextBtn.pivot = new Vector2(0.5f, 0f);
                nextBtn.anchoredPosition = new Vector2(-128f, 34f);
                nextBtn.sizeDelta = new Vector2(310f, 64f);
                StyleArcadeButton(nextBtn, btnSprite, Gochujang, WarmWhite, 22, displayFont);
            }
            var menuBtn = receipt.Find("RecapMainMenuButton") as RectTransform;
            if (menuBtn != null)
            {
                menuBtn.anchorMin = new Vector2(0.5f, 0f);
                menuBtn.anchorMax = new Vector2(0.5f, 0f);
                menuBtn.pivot = new Vector2(0.5f, 0f);
                menuBtn.anchoredPosition = new Vector2(168f, 34f);
                menuBtn.sizeDelta = new Vector2(236f, 64f);
                StyleArcadeButton(menuBtn, btnSprite, HoneyGold, InkDark, 22, displayFont);
            }

            // Wire the new serialized fields on DailyRecapUI cleanly
            var recapComp = recapPanel.GetComponent<DailyRecapUI>();
            if (recapComp != null)
            {
                var so = new SerializedObject(recapComp);
                so.FindProperty("summaryValuesText").objectReferenceValue = rightValues;
                so.FindProperty("netProfitValueText").objectReferenceValue = profitVal;
                so.FindProperty("netProfitBg").objectReferenceValue = profitBar;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void StyleSupplierPhonePrefab(Font displayFont, Font bodyFont, Font softFont)
        {
            var root = PrefabUtility.LoadPrefabContents(PhonePath);
            try
            {
                Sprite cardSprite = UIGraphicGenerator.Load("UI_CardRounded.png");
                Sprite woodSprite = UIGraphicGenerator.Load("UI_WoodBadge.png");
                Sprite btnSprite  = UIGraphicGenerator.Load("UI_ButtonBevel.png");

                foreach (var txt in root.GetComponentsInChildren<Text>(true))
                {
                    txt.font = bodyFont;
                    txt.fontStyle = FontStyle.Normal;
                }

                var modal = root.transform.Find("PhoneModal");
                if (modal != null)
                {
                    var bg = modal.GetComponent<Image>();
                    if (bg != null) bg.color = new Color(0.08f, 0.04f, 0.03f, 0.72f);
                }

                var panel = (modal != null ? modal.Find("PhonePanel") : root.transform.Find("PhonePanel")) as RectTransform;
                if (panel != null)
                {
                    // Warm cream smartphone screen framed inside dark espresso phone bezel
                    StyleImage(panel, cardSprite, Color.white, Image.Type.Sliced);

                    // Top red K-Mart app header
                    var header = panel.Find("Header");
                    if (header != null)
                    {
                        StyleImage(header, woodSprite, Color.white, Image.Type.Sliced);
                        var title = GetText(header, "Title");
                        if (title != null)
                        {
                            title.font = displayFont;
                            title.text = "K-MART FOOD TRUCK";
                            title.color = WarmWhite;
                            title.fontSize = 27;
                            EnsureShadow(title.gameObject, new Color(0f, 0f, 0f, 0.55f), new Vector2(0f, -2f));
                        }
                        var money = GetText(header, "MoneyText");
                        if (money != null)
                        {
                            money.font = displayFont;
                            money.color = Hex("#FFE066");
                            money.fontSize = 25;
                        }
                        StyleArcadeButton(header.Find("CloseButton"), btnSprite, Gochujang, WarmWhite, 22, displayFont);
                    }

                    // Tab buttons
                    var tabBar = panel.Find("TabBar");
                    if (tabBar != null)
                    {
                        StyleArcadeButton(tabBar.Find("SupplierTabBtn"), btnSprite, Gochujang, WarmWhite, 20, displayFont);
                        StyleArcadeButton(tabBar.Find("UpgradesTabBtn"), btnSprite, Scallion, WarmWhite, 20, displayFont);
                    }

                    // Supplier & Upgrade product cards — warm parchment-cream beveled cards with plain labels
                    StylePhoneProductButtons(panel.Find("SupplierTabContent"), btnSprite, bodyFont);
                    StylePhoneProductButtons(panel.Find("UpgradesTabContent"), btnSprite, bodyFont);

                    SetBtnText(panel, "SupplierTabContent/BuySmallBoxBtn",  "Kardus Kecil (2 Ayam)  -  Rp65.000");
                    SetBtnText(panel, "SupplierTabContent/BuyMediumBoxBtn", "Kardus Sedang (4 Ayam)  -  Rp120.000");
                    SetBtnText(panel, "SupplierTabContent/BuyLargeBoxBtn",  "Kardus Besar (6 Ayam)  -  Rp170.000");

                    var tip = GetText(panel, "SupplierTabContent/SupplierTip");
                    if (tip != null)
                    {
                        tip.text = "Tahan [E] di kardus untuk bongkar.\nSimpan ayam di kulkas, buang kardus kosong ke tempat sampah.";
                        tip.font = softFont;
                        tip.color = InkMuted;
                        tip.fontSize = 18;
                        tip.lineSpacing = 1.25f;
                    }

                    // Footer bar
                    var footer = panel.Find("Footer");
                    if (footer != null)
                    {
                        StyleImage(footer, woodSprite, Color.white, Image.Type.Sliced);
                        var st = GetText(footer, "StatusText");
                        if (st != null)
                        {
                            st.text = "Tekan Tab atau P untuk tutup HP";
                            st.font = softFont;
                            st.color = Hex("#FFD35C");
                            st.fontSize = 18;
                        }
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(root, PhonePath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void StylePhoneProductButtons(Transform content, Sprite btnSprite, Font bodyFont)
        {
            if (content == null) return;
            foreach (var btn in content.GetComponentsInChildren<Button>(true))
            {
                StyleArcadeButton(btn.transform, btnSprite, PaperCard, InkDark, 22, bodyFont, addTextShadow: false);
            }
        }

        static void StyleMapSelectScene(Font displayFont, Font bodyFont)
        {
            string prevScene = EditorSceneManager.GetActiveScene().path;
            var mapScene = EditorSceneManager.OpenScene(MapScenePath, OpenSceneMode.Additive);
            try
            {
                Sprite cardSprite = UIGraphicGenerator.Load("UI_CardRounded.png");
                Sprite woodSprite = UIGraphicGenerator.Load("UI_WoodBadge.png");
                Sprite btnSprite  = UIGraphicGenerator.Load("UI_ButtonBevel.png");

                foreach (var rootGo in mapScene.GetRootGameObjects())
                {
                    foreach (var txt in rootGo.GetComponentsInChildren<Text>(true))
                    {
                        txt.font = txt.name.Contains("Title") ? displayFont : bodyFont;
                        txt.fontStyle = FontStyle.Normal;
                    }
                    foreach (var btn in rootGo.GetComponentsInChildren<Button>(true))
                    {
                        if (btn.name == "ConfirmCityBtn")
                            StyleArcadeButton(btn.transform, btnSprite, Gochujang, WarmWhite, 22, displayFont);
                    }
                    foreach (var img in rootGo.GetComponentsInChildren<Image>(true))
                    {
                        if (img.name.Contains("Bubble") && cardSprite != null)
                        {
                            img.sprite = cardSprite;
                            img.type = Image.Type.Sliced;
                        }
                        else if ((img.name.Contains("StatusBar") || img.name.Contains("BottomBar")) && woodSprite != null)
                        {
                            img.sprite = woodSprite;
                            img.type = Image.Type.Sliced;
                        }
                    }
                }
                EditorSceneManager.SaveScene(mapScene);
            }
            finally
            {
                EditorSceneManager.CloseScene(mapScene, true);
                if (!string.IsNullOrEmpty(prevScene))
                {
                    var active = EditorSceneManager.GetSceneByPath(prevScene);
                    if (active.IsValid()) EditorSceneManager.SetActiveScene(active);
                }
            }
        }

        // --- Helpers ---

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        static void StyleImage(Transform t, Sprite sprite, Color color, Image.Type type)
        {
            if (t == null) return;
            var img = t.GetComponent<Image>();
            if (img == null) return;
            if (sprite != null) img.sprite = sprite;
            img.color = color;
            img.type = type;
        }

        static void StyleArcadeButton(Transform t, Sprite sprite, Color bgColor, Color textColor, int fontSize, Font font = null, bool addTextShadow = true)
        {
            if (t == null) return;
            var img = t.GetComponent<Image>();
            if (img != null)
            {
                if (sprite != null) img.sprite = sprite;
                img.type = Image.Type.Sliced;
                img.color = bgColor;
            }
            var txt = t.GetComponentInChildren<Text>(true);
            if (txt != null)
            {
                if (font != null) txt.font = font;
                txt.color = textColor;
                txt.fontSize = fontSize;
                txt.fontStyle = FontStyle.Normal;
                if (addTextShadow)
                    EnsureShadow(txt.gameObject, new Color(0f, 0f, 0f, 0.45f), new Vector2(0f, -2f));
            }
        }

        static Text GetText(Transform root, string path)
        {
            var t = root.Find(path);
            return t != null ? t.GetComponent<Text>() : null;
        }

        static void SetBtnText(Transform root, string path, string label)
        {
            var t = root.Find(path);
            var txt = t != null ? t.GetComponentInChildren<Text>(true) : null;
            if (txt != null) txt.text = label;
        }

        static Image EnsureChildImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image));
            if (existing == null) go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>() ?? go.AddComponent<Image>();
            if (sprite != null) img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Text EnsureChildText(Transform parent, string name, string text, Font font, int size, TextAnchor align, Color color)
        {
            var existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Text));
            if (existing == null) go.transform.SetParent(parent, false);
            var txt = go.GetComponent<Text>() ?? go.AddComponent<Text>();
            txt.text = text;
            txt.font = font;
            txt.fontSize = size;
            txt.alignment = align;
            txt.color = color;
            txt.raycastTarget = false;
            return txt;
        }

        static void EnsureShadow(GameObject go, Color color, Vector2 distance)
        {
            var s = go.GetComponent<Shadow>() ?? go.AddComponent<Shadow>();
            s.effectColor = color;
            s.effectDistance = distance;
        }

        static void Stretch(RectTransform rt, float left, float bottom, float right, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(right, top);
        }
    }
}
