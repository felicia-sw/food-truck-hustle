using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// Self-contained kraft-paper "Cara Main &amp; Kontrol" modal accessible from both MainMenuUI and PauseMenuUI.
    /// Builds its own UI cleanly at runtime so it works without requiring a PF_MainCanvasUI prefab rebuild.
    /// </summary>
    public class HowToPlayModalUI : MonoBehaviour
    {
        static HowToPlayModalUI activeModal;
        static int lastClosedFrame = -1;

        [SerializeField] Button closeButton;

        public static bool IsOpen => activeModal != null && activeModal.gameObject.activeSelf;
        public static bool IsOpenOrClosedThisFrame => IsOpen || lastClosedFrame == Time.frameCount;

        public static HowToPlayModalUI Show(Transform canvasRoot)
        {
            if (canvasRoot == null) return null;

            if (activeModal == null)
                activeModal = BuildModal(canvasRoot);

            if (activeModal.transform.parent != canvasRoot)
                activeModal.transform.SetParent(canvasRoot, false);

            activeModal.transform.SetAsLastSibling();
            activeModal.gameObject.SetActive(true);
            return activeModal;
        }

        public static void HideIfOpen()
        {
            if (activeModal != null && activeModal.gameObject.activeSelf)
                activeModal.Close();
        }

        void OnEnable()
        {
            var card = transform.Find("HowToPlayCard") as RectTransform;
            if (card != null)
                StartCoroutine(UIJuiceAnimator.PopScale(card, 0.84f, 0.22f));

            if (closeButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
        }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                Close();
        }

        public void Close()
        {
            lastClosedFrame = Time.frameCount;
            GameEvents.RaisePlaySfx("click");
            gameObject.SetActive(false);
        }

        static HowToPlayModalUI BuildModal(Transform canvasRoot)
        {
            var sampleText = canvasRoot.GetComponentInChildren<Text>(true);
            Font font = (sampleText != null && sampleText.font != null)
                ? sampleText.font
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Color ink = new Color(0.13f, 0.07f, 0.05f, 1f);
            Color paper = new Color(1f, 0.96f, 0.87f, 1f);
            Color gochujang = new Color(0.85f, 0.22f, 0.12f, 1f);
            Color wood = new Color(0.24f, 0.14f, 0.09f, 1f);
            Color warmSub = new Color(0.45f, 0.28f, 0.16f, 1f);

            var root = new GameObject("HowToPlay_Modal", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(canvasRoot, false);
            Stretch(root);
            root.GetComponent<Image>().color = new Color(0.08f, 0.05f, 0.03f, 0.82f);

            var modal = root.AddComponent<HowToPlayModalUI>();

            var card = new GameObject("HowToPlayCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(root.transform, false);
            AnchorRect(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1080f, 560f));
            var cardImg = card.GetComponent<Image>();
            cardImg.color = paper;
            var cardOutline = card.AddComponent<Outline>();
            cardOutline.effectColor = ink;
            cardOutline.effectDistance = new Vector2(4f, -4f);
            var cardShadow = card.AddComponent<Shadow>();
            cardShadow.effectColor = new Color(0.10f, 0.05f, 0.02f, 0.65f);
            cardShadow.effectDistance = new Vector2(0f, -8f);

            // Top header bar
            var headerBar = new GameObject("HeaderBar", typeof(RectTransform), typeof(Image));
            headerBar.transform.SetParent(card.transform, false);
            headerBar.GetComponent<Image>().color = gochujang;
            AnchorRect(headerBar, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 64f));

            var title = CreateText(headerBar.transform, "Title", "CARA MAIN & KONTROL", font, 30, TextAnchor.MiddleCenter, paper, FontStyle.Bold);
            Stretch(title.gameObject);

            // Left column: Controls
            var leftCol = new GameObject("ControlsColumn", typeof(RectTransform));
            leftCol.transform.SetParent(card.transform, false);
            AnchorRect(leftCol, new Vector2(0f, 0f), new Vector2(0.30f, 1f), new Vector2(0f, 1f), new Vector2(28f, -80f), new Vector2(-36f, -166f));

            var leftHead = CreateText(leftCol.transform, "ControlsHeading", "KONTROL UTAMA", font, 21, TextAnchor.UpperLeft, gochujang, FontStyle.Bold);
            AnchorRect(leftHead.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 30f));

            string controlsBody =
                "<b>[WASD]</b>  Jalan\n" +
                "<size=7> </size>\n" +
                "<b>[Mouse]</b>  Lihat sekitar\n" +
                "<size=7> </size>\n" +
                "<b>[E] / [Klik Kiri]</b>  Ambil, taruh, masak\n" +
                "<i>(Tahan: potong / cuci tangan)</i>\n" +
                "<size=7> </size>\n" +
                "<b>[Q]</b>  Pilih saus di meja kemas\n" +
                "<size=7> </size>\n" +
                "<b>[Tab] / [P]</b>  Buka HP (stok & upgrade)\n" +
                "<size=7> </size>\n" +
                "<b>[ESC]</b>  Jeda / tutup menu";

            var leftText = CreateText(leftCol.transform, "ControlsBody", controlsBody, font, 18, TextAnchor.UpperLeft, ink, FontStyle.Normal);
            leftText.supportRichText = true;
            leftText.lineSpacing = 1.08f;
            AnchorRect(leftText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(0f, -34f));

            // Divider 1
            var divider1 = new GameObject("DividerLeft", typeof(RectTransform), typeof(Image));
            divider1.transform.SetParent(card.transform, false);
            divider1.GetComponent<Image>().color = new Color(0.23f, 0.14f, 0.08f, 0.22f);
            AnchorRect(divider1, new Vector2(0.31f, 0f), new Vector2(0.31f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(2f, -176f));

            // Middle column: Gameplay Loop
            var midCol = new GameObject("FlowColumn", typeof(RectTransform));
            midCol.transform.SetParent(card.transform, false);
            AnchorRect(midCol, new Vector2(0.32f, 0f), new Vector2(0.67f, 1f), new Vector2(0f, 1f), new Vector2(12f, -80f), new Vector2(-24f, -166f));

            var midHead = CreateText(midCol.transform, "FlowHeading", "ALUR MASAK & JUALAN", font, 21, TextAnchor.UpperLeft, wood, FontStyle.Bold);
            AnchorRect(midHead.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 30f));

            string flowBody =
                "<b>1. Beli & Bongkar:</b> Tekan <b>[Tab]</b> pesan kardus, tahan <b>[E]</b> untuk bongkar, buang kardus kosong.\n" +
                "<size=7> </size>\n" +
                "<b>2. Potong & Kulkas:</b> Potong di talenan. Simpan sisa ayam di <b>kulkas</b> agar tidak basi.\n" +
                "<size=7> </size>\n" +
                "<b>3. Cuci Tangan:</b> Habis potong ayam mentah, cuci tangan di <b>wastafel</b>.\n" +
                "<size=7> </size>\n" +
                "<b>4. Goreng & Kemas:</b> Masak di fryer/kompor, pilih saus <b>[Q]</b> di meja kemas, lalu tutup kotak.\n" +
                "<size=7> </size>\n" +
                "<b>5. Buka Jendela:</b> Tekan <b>[E]</b> di jendela saji buat mulai jualan (tutup <b>17:00</b>).";

            var midText = CreateText(midCol.transform, "FlowBody", flowBody, font, 18, TextAnchor.UpperLeft, warmSub, FontStyle.Normal);
            midText.supportRichText = true;
            midText.lineSpacing = 1.06f;
            AnchorRect(midText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(0f, -34f));

            // Divider 2
            var divider2 = new GameObject("DividerRight", typeof(RectTransform), typeof(Image));
            divider2.transform.SetParent(card.transform, false);
            divider2.GetComponent<Image>().color = new Color(0.23f, 0.14f, 0.08f, 0.22f);
            AnchorRect(divider2, new Vector2(0.68f, 0f), new Vector2(0.68f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(2f, -176f));

            // Right column: Hygiene & Penalties
            var rightCol = new GameObject("HygieneColumn", typeof(RectTransform));
            rightCol.transform.SetParent(card.transform, false);
            AnchorRect(rightCol, new Vector2(0.69f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(12f, -80f), new Vector2(-36f, -166f));

            var rightHead = CreateText(rightCol.transform, "HygieneHeading", "KEBERSIHAN (MIN 50%)", font, 21, TextAnchor.UpperLeft, gochujang, FontStyle.Bold);
            AnchorRect(rightHead.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 30f));

            string hygieneBody =
                "<color=#15803D><b>NAIKKAN HYGIENE:</b></color>\n" +
                "• Cuci tangan saat kotor: <b>+5%</b>\n" +
                "• Cuci Truk (Upgrade): <b>+15%</b>\n" +
                "• Deep Sanitizer (HP): <b>+25%</b>\n" +
                "• Ganti hari otomatis: <b>+20%</b>\n" +
                "<size=8> </size>\n" +
                "<color=#B91C1C><b>PENURUNAN HYGIENE:</b></color>\n" +
                "• Kemas tangan kotor: <b>-5%</b>\n" +
                "• Masakan gosong: <b>-5%</b>\n" +
                "• Ayam potong basi: <b>-3%</b>\n" +
                "• Ayam utuh basi: <b>-10%</b>\n" +
                "• Sampah menumpuk: <b>-2%</b>/item";

            var rightText = CreateText(rightCol.transform, "HygieneBody", hygieneBody, font, 18, TextAnchor.UpperLeft, ink, FontStyle.Normal);
            rightText.supportRichText = true;
            rightText.lineSpacing = 1.08f;
            AnchorRect(rightText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(0f, -34f));

            // Close Button
            var closeGo = new GameObject("CloseHowToPlayButton", typeof(RectTransform), typeof(Image), typeof(Button));
            closeGo.transform.SetParent(card.transform, false);
            AnchorRect(closeGo, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(260f, 52f));
            var closeImg = closeGo.GetComponent<Image>();
            closeImg.color = gochujang;
            var btnOutline = closeGo.AddComponent<Outline>();
            btnOutline.effectColor = ink;
            btnOutline.effectDistance = new Vector2(2f, -2f);

            var closeLabel = CreateText(closeGo.transform, "Label", "MENGERTI / TUTUP", font, 20, TextAnchor.MiddleCenter, paper, FontStyle.Bold);
            Stretch(closeLabel.gameObject);

            modal.closeButton = closeGo.GetComponent<Button>();
            modal.closeButton.targetGraphic = closeImg;
            modal.closeButton.onClick.AddListener(modal.Close);

            return modal;
        }

        static Text CreateText(Transform parent, string name, string content, Font font, int size, TextAnchor align, Color color, FontStyle style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var txt = go.GetComponent<Text>();
            txt.font = font;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.alignment = align;
            txt.color = color;
            txt.text = content;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        static void Stretch(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static void AnchorRect(GameObject go, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
