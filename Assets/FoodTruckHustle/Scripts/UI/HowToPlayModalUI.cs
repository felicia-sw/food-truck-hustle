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
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Color ink = new Color(0.23f, 0.14f, 0.08f, 1f);
            Color paper = new Color(1f, 0.96f, 0.90f, 1f);
            Color gochujang = new Color(0.85f, 0.22f, 0.12f, 1f);
            Color wood = new Color(0.35f, 0.21f, 0.12f, 1f);
            Color warmSub = new Color(0.45f, 0.30f, 0.18f, 1f);

            var root = new GameObject("HowToPlay_Modal", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(canvasRoot, false);
            Stretch(root);
            root.GetComponent<Image>().color = new Color(0.08f, 0.05f, 0.03f, 0.82f);

            var modal = root.AddComponent<HowToPlayModalUI>();

            var card = new GameObject("HowToPlayCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(root.transform, false);
            AnchorRect(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 560f));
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
            AnchorRect(headerBar, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 68f));

            var title = CreateText(headerBar.transform, "Title", "CARA MAIN & KONTROL", font, 28, TextAnchor.MiddleCenter, paper, FontStyle.Bold);
            Stretch(title.gameObject);

            // Left column: Controls
            var leftCol = new GameObject("ControlsColumn", typeof(RectTransform));
            leftCol.transform.SetParent(card.transform, false);
            AnchorRect(leftCol, new Vector2(0f, 0f), new Vector2(0.47f, 1f), new Vector2(0f, 1f), new Vector2(32f, -88f), new Vector2(-42f, -172f));

            var leftHead = CreateText(leftCol.transform, "ControlsHeading", "KONTROL UTAMA", font, 20, TextAnchor.UpperLeft, gochujang, FontStyle.Bold);
            AnchorRect(leftHead.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 30f));

            string controlsBody =
                "<b>[W A S D]</b>  —  Berjalan di dalam truk\n\n" +
                "<b>[Mouse]</b>  —  Arahkan pandangan\n\n" +
                "<b>[E] / [Klik Kiri]</b>  —  Ambil, taruh, dan interaksi\n" +
                "<i>(Tahan untuk memotong ayam / cuci tangan)</i>\n\n" +
                "<b>[Q]</b>  —  Tambah / ganti saus di Meja Kemas (+bonus)\n\n" +
                "<b>[Tab] / [P]</b>  —  Buka HP (Beli stok & Upgrade)\n\n" +
                "<b>[ESC]</b>  —  Jeda permainan / Tutup menu";

            var leftText = CreateText(leftCol.transform, "ControlsBody", controlsBody, font, 17, TextAnchor.UpperLeft, ink, FontStyle.Normal);
            leftText.supportRichText = true;
            leftText.lineSpacing = 1.25f;
            AnchorRect(leftText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(0f, -38f));

            // Center divider
            var divider = new GameObject("CenterDivider", typeof(RectTransform), typeof(Image));
            divider.transform.SetParent(card.transform, false);
            divider.GetComponent<Image>().color = new Color(0.23f, 0.14f, 0.08f, 0.22f);
            AnchorRect(divider, new Vector2(0.49f, 0f), new Vector2(0.49f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(2f, -184f));

            // Right column: Gameplay Loop
            var rightCol = new GameObject("FlowColumn", typeof(RectTransform));
            rightCol.transform.SetParent(card.transform, false);
            AnchorRect(rightCol, new Vector2(0.51f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(14f, -88f), new Vector2(-46f, -172f));

            var rightHead = CreateText(rightCol.transform, "FlowHeading", "ALUR MASAK & JUALAN", font, 20, TextAnchor.UpperLeft, wood, FontStyle.Bold);
            AnchorRect(rightHead.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 30f));

            string flowBody =
                "<b>1. Beli Stok:</b> Tekan <b>[Tab]</b> untuk pesan Ayam Utuh.\n\n" +
                "<b>2. Potong & Simpan:</b> Potong di Talenan. Simpan sisa potongan di <b>Kulkas</b> agar tidak basi.\n\n" +
                "<b>3. Cuci Tangan:</b> Setelah potong ayam mentah, cuci tangan di <b>Wastafel</b> (indikator merah).\n\n" +
                "<b>4. Goreng & Kemas:</b> Goreng di Fryer lalu kemas ke kotak takeout di Meja Assembly.\n\n" +
                "<b>5. Buka Toko:</b> Buka Jendela Saji <b>[E]</b> saat sudah siap melayani pelanggan!";

            var rightText = CreateText(rightCol.transform, "FlowBody", flowBody, font, 17, TextAnchor.UpperLeft, warmSub, FontStyle.Normal);
            rightText.supportRichText = true;
            rightText.lineSpacing = 1.22f;
            AnchorRect(rightText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(0f, -38f));

            // Close Button
            var closeGo = new GameObject("CloseHowToPlayButton", typeof(RectTransform), typeof(Image), typeof(Button));
            closeGo.transform.SetParent(card.transform, false);
            AnchorRect(closeGo, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(240f, 50f));
            var closeImg = closeGo.GetComponent<Image>();
            closeImg.color = gochujang;
            var btnOutline = closeGo.AddComponent<Outline>();
            btnOutline.effectColor = ink;
            btnOutline.effectDistance = new Vector2(2f, -2f);

            var closeLabel = CreateText(closeGo.transform, "Label", "MENGERTI / TUTUP", font, 18, TextAnchor.MiddleCenter, paper, FontStyle.Bold);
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
