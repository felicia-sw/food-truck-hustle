using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Lightweight sandbox HUD ONLY for Scenes/Test_Player.unity (never placed on deliverable prefabs).
    /// Displays center crosshair, interaction prompt + hold progress bar, money, hygiene, truck cleanliness,
    /// hand state, held item, feedback toast, and controls cheat sheet so Person 1 can test every mechanic solo.
    /// </summary>
    public class PlayerTestSandboxHUD : MonoBehaviour
    {
        PlayerHand playerHand;
        SupplierUIController supplierUI;

        string promptText = string.Empty;
        float holdProgress;
        int money = 200;
        float hygiene = 100f;
        bool truckClean;
        string toastMessage = "Selamat datang di Test_Player! Tekan Tab atau P untuk Ponsel Supplier & Upgrade.";
        float toastUntil;

        GUIStyle boxStyle;
        GUIStyle promptStyle;
        GUIStyle smallStyle;
        GUIStyle toastStyle;
        Texture2D whiteTex;

        void OnEnable()
        {
            GameEvents.OnInteractPromptChanged += OnPromptChanged;
            GameEvents.OnMoneyChanged += OnMoneyChanged;
            GameEvents.OnHygieneDelta += OnHygieneDelta;
            GameEvents.OnTruckCleanlinessChanged += OnTruckCleanChanged;
            KitchenFeedback.Message += OnFeedback;
        }

        void OnDisable()
        {
            GameEvents.OnInteractPromptChanged -= OnPromptChanged;
            GameEvents.OnMoneyChanged -= OnMoneyChanged;
            GameEvents.OnHygieneDelta -= OnHygieneDelta;
            GameEvents.OnTruckCleanlinessChanged -= OnTruckCleanChanged;
            KitchenFeedback.Message -= OnFeedback;
        }

        void Start()
        {
            playerHand = FindAnyObjectByType<PlayerHand>();
            supplierUI = FindAnyObjectByType<SupplierUIController>();
            toastUntil = Time.time + 6f;
        }

        void OnPromptChanged(string prompt, float progress01)
        {
            promptText = prompt;
            holdProgress = progress01;
        }

        void OnMoneyChanged(int total) => money = total;

        void OnHygieneDelta(float delta, string reason)
        {
            hygiene = Mathf.Clamp(hygiene + delta, 0f, 100f);
            if (!string.IsNullOrEmpty(reason))
                OnFeedback($"{reason} ({(delta >= 0 ? "+" : "")}{delta:0} Kebersihan)");
        }

        void OnTruckCleanChanged(bool clean) => truckClean = clean;

        void OnFeedback(string msg)
        {
            toastMessage = msg;
            toastUntil = Time.time + 4.5f;
        }

        void EnsureStyles()
        {
            if (whiteTex == null)
            {
                whiteTex = new Texture2D(1, 1);
                whiteTex.SetPixel(0, 0, Color.white);
                whiteTex.Apply();
            }

            if (boxStyle == null)
            {
                boxStyle = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.UpperLeft,
                    fontSize = 14,
                    padding = new RectOffset(10, 10, 8, 8)
                };
                boxStyle.normal.textColor = Color.white;
            }

            if (promptStyle == null)
            {
                promptStyle = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 16,
                    fontStyle = FontStyle.Bold,
                    padding = new RectOffset(12, 12, 6, 6)
                };
                promptStyle.normal.textColor = Color.white;
            }

            if (smallStyle == null)
            {
                smallStyle = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.UpperLeft,
                    fontSize = 12,
                    padding = new RectOffset(10, 10, 8, 8)
                };
                smallStyle.normal.textColor = new Color(0.92f, 0.94f, 0.96f);
            }

            if (toastStyle == null)
            {
                toastStyle = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 15,
                    fontStyle = FontStyle.Bold
                };
                toastStyle.normal.textColor = new Color(1f, 0.92f, 0.55f);
            }
        }

        void OnGUI()
        {
            EnsureStyles();

            // Top-left status card
            string held = playerHand != null && playerHand.HasItem ? playerHand.HeldDisplayName : "Kosong";
            string handsState = HandHygiene.Dirty ? "KOTOR (cuci di wastafel!)" : "Bersih";
            string truckState = truckClean ? "Bersih (+Tip)" : "Kusam";
            int clutter = 0;
            foreach (var c in ClutterItem.All)
                if (c != null && c.IsClutter) clutter++;

            GUI.Box(new Rect(14, 14, 310, 132),
                $"Uang: {CurrencyFormatter.FormatFull(money)}\n" +
                $"Kebersihan: {hygiene:0}/100  |  Truk: {truckState}\n" +
                $"Tangan: {handsState}\n" +
                $"Dipegang: {held}\n" +
                $"Kardus Berserakan: {clutter}",
                boxStyle);

            // Bottom-left controls card
            GUI.Box(new Rect(14, Screen.height - 134, 390, 120),
                "Kontrol (Sandbox Test_Player)\n" +
                "WASD + Shift : Jalan / Lari   |   C / Ctrl : Jongkok\n" +
                "E / Klik Kiri : Interaksi / Tahan untuk Potong & Bongkar\n" +
                "Klik Kanan / R : Ambil item dari stasiun\n" +
                "Tab / P : Ponsel (Supplier & Upgrade)   |   Esc : Kursor",
                smallStyle);

            // Toast banner (top-center)
            if (!string.IsNullOrEmpty(toastMessage) && Time.time < toastUntil)
            {
                float w = Mathf.Min(680f, Screen.width - 40f);
                GUI.Box(new Rect((Screen.width - w) * 0.5f, 16f, w, 34f), toastMessage, toastStyle);
            }

            // Hide crosshair while Phone UI is open
            if (supplierUI != null && supplierUI.IsOpen) return;

            // Center crosshair dot
            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            Color prev = GUI.color;
            GUI.color = string.IsNullOrEmpty(promptText) ? new Color(1f, 1f, 1f, 0.8f) : new Color(0.35f, 1f, 0.55f, 1f);
            GUI.DrawTexture(new Rect(cx - 3f, cy - 3f, 6f, 6f), whiteTex);
            GUI.color = prev;

            // Interaction prompt & hold progress bar
            if (!string.IsNullOrEmpty(promptText))
            {
                float pw = Mathf.Clamp(promptText.Length * 9.5f + 36f, 200f, 620f);
                GUI.Box(new Rect(cx - pw * 0.5f, cy + 18f, pw, 32f), promptText, promptStyle);

                if (holdProgress > 0.005f)
                {
                    Rect bg = new Rect(cx - 100f, cy + 56f, 200f, 12f);
                    GUI.color = new Color(0f, 0f, 0f, 0.7f);
                    GUI.DrawTexture(bg, whiteTex);
                    GUI.color = new Color(0.25f, 0.9f, 0.45f, 1f);
                    GUI.DrawTexture(new Rect(bg.x + 2f, bg.y + 2f, (bg.width - 4f) * Mathf.Clamp01(holdProgress), bg.height - 4f), whiteTex);
                    GUI.color = prev;
                }
            }
        }
    }
}
