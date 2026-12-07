using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// Multi-slot Save / Load modal accessible from both Title Screen (Load / Delete)
    /// and Pause Menu (Save / Load / Delete). Displays Auto-Save plus 3 manual slots.
    /// </summary>
    public class SaveLoadModalUI : MonoBehaviour
    {
        static SaveLoadModalUI instance;
        static int lastClosedFrame = -10;

        public static bool IsOpen => instance != null && instance.gameObject.activeInHierarchy;
        public static bool IsOpenOrClosedThisFrame => IsOpen || Time.frameCount == lastClosedFrame;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            lastClosedFrame = -10;
        }

        struct SlotRow
        {
            public Text title;
            public Text detail;
            public Button saveBtn;
            public Button loadBtn;
            public Button deleteBtn;
        }

        bool allowSaving;
        Action onChangedCallback;
        Text headerTitle;
        Text statusText;
        SlotRow autoSaveRow;
        SlotRow[] manualRows;
        Button closeButton;

        public static void Show(Transform canvasRoot, bool allowSave, Action onChanged = null)
        {
            if (instance == null)
                instance = BuildModal(canvasRoot);

            instance.allowSaving = allowSave;
            instance.onChangedCallback = onChanged;
            instance.RefreshAll();
            instance.gameObject.SetActive(true);
            instance.transform.SetAsLastSibling();
            if (instance.closeButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(instance.closeButton.gameObject);
        }

        public static void HideIfOpen()
        {
            if (instance != null && instance.gameObject.activeSelf)
                instance.Close();
        }

        void Update()
        {
            if (!gameObject.activeInHierarchy) return;
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
                Close();
        }

        void Close()
        {
            lastClosedFrame = Time.frameCount;
            GameEvents.RaisePlaySfx("click");
            gameObject.SetActive(false);
        }

        void RefreshAll()
        {
            if (headerTitle != null)
                headerTitle.text = allowSaving ? "SIMPAN & MUAT PROGRES" : "MUAT PROGRES TERSIMPAN";

            if (statusText != null)
                statusText.text = allowSaving
                    ? "Pilih slot untuk menyimpan progres saat ini atau memuat slot lain."
                    : "Pilih Auto-Save atau salah satu slot tersimpan untuk melanjutkan.";

            // Auto-save row (slot 0)
            bool hasAuto = SaveSystem.Load(out var autoData);
            ApplyRow(autoSaveRow, "AUTO-SAVE (TERBARU)", hasAuto ? autoData : null, isAuto: true);

            // Manual slots 1..3
            for (int i = 0; i < manualRows.Length; i++)
            {
                int slot = i + 1;
                bool hasSlot = SaveSystem.LoadFromSlot(slot, out var data);
                ApplyRow(manualRows[i], $"SLOT {slot}", hasSlot ? data : null, isAuto: false);
            }
        }

        void ApplyRow(SlotRow row, string label, GameSaveData data, bool isAuto)
        {
            if (row.title != null) row.title.text = label;
            if (row.detail != null)
            {
                if (data == null)
                {
                    row.detail.text = "Slot kosong — belum ada data tersimpan";
                    row.detail.color = new Color(0.55f, 0.45f, 0.36f, 1f);
                }
                else
                {
                    var dist = SaveSystem.FindDistrictById(data.activeDistrictId);
                    string city = !string.IsNullOrEmpty(dist.displayName) ? dist.displayName : "Yogyakarta";
                    string ts = string.IsNullOrEmpty(data.savedAt) ? "-" : data.savedAt;
                    row.detail.text = $"Hari {data.currentDay}/{GameManager.MaxChallengeDays}  •  {city}  •  {CurrencyFormatter.FormatFull(data.balance)}  •  Hygiene {Mathf.RoundToInt(data.hygieneScore)}%  ({ts})";
                    row.detail.color = new Color(0.22f, 0.14f, 0.08f, 1f);
                }
            }

            if (row.saveBtn != null)
                row.saveBtn.gameObject.SetActive(allowSaving && !isAuto);

            if (row.loadBtn != null)
                row.loadBtn.interactable = data != null;

            if (row.deleteBtn != null)
                row.deleteBtn.interactable = data != null;
        }

        void OnSaveSlot(int slot)
        {
            if (GameManager.Instance == null) return;
            if (GameManager.Instance.SaveToSlot(slot))
            {
                RefreshAll();
                if (statusText != null) statusText.text = $"Berhasil menyimpan progres ke Slot {slot}!";
                onChangedCallback?.Invoke();
            }
        }

        void OnLoadSlot(int slot)
        {
            GameEvents.RaisePlaySfx("click");
            bool ok;
            if (slot == 0)
            {
                if (SaveSystem.Load(out var save) && save.needsCityPick && Application.CanStreamedLevelBeLoaded("MapSelect"))
                {
                    Close();
                    GameManager.OpenMapSelectFromSave(save);
                    return;
                }
                ok = GameManager.Instance != null && GameManager.Instance.LoadSavedGame();
            }
            else
            {
                ok = GameManager.Instance != null && GameManager.Instance.LoadFromSlot(slot);
            }

            if (ok)
                Close();
            else if (statusText != null)
                statusText.text = "Gagal memuat slot — data tidak ditemukan.";
        }

        void OnDeleteSlot(int slot)
        {
            GameEvents.RaisePlaySfx("trash");
            if (slot == 0) SaveSystem.DeleteSave();
            else SaveSystem.DeleteSlot(slot);
            RefreshAll();
            if (statusText != null)
                statusText.text = slot == 0 ? "Auto-Save dihapus." : $"Slot {slot} dihapus.";
            onChangedCallback?.Invoke();
        }

        static SaveLoadModalUI BuildModal(Transform parentCanvas)
        {
            Font displayFont = FindFont("Fredoka");
            Font bodyFont = FindFont("Nunito");

            var rootGo = new GameObject("SaveLoadModal_Overlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (parentCanvas != null) rootGo.transform.SetParent(parentCanvas, false);

            var canvas = rootGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 125;

            var scaler = rootGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var modal = rootGo.AddComponent<SaveLoadModalUI>();

            var scrim = new GameObject("Scrim", typeof(RectTransform), typeof(Image));
            scrim.transform.SetParent(rootGo.transform, false);
            Stretch(scrim);
            scrim.GetComponent<Image>().color = new Color(0.06f, 0.04f, 0.03f, 0.78f);

            var card = new GameObject("Card", typeof(RectTransform), typeof(Image), typeof(Outline));
            card.transform.SetParent(scrim.transform, false);
            AnchorRect(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 650f));
            card.GetComponent<Image>().color = new Color(0.99f, 0.95f, 0.88f, 1f);
            var cardOutline = card.GetComponent<Outline>();
            cardOutline.effectColor = new Color(0.24f, 0.14f, 0.07f, 1f);
            cardOutline.effectDistance = new Vector2(3f, -3f);

            // Header bar
            var header = new GameObject("Header", typeof(RectTransform), typeof(Image));
            header.transform.SetParent(card.transform, false);
            AnchorRect(header, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 74f));
            header.GetComponent<Image>().color = new Color(0.84f, 0.25f, 0.11f, 1f);

            modal.headerTitle = CreateText(header.transform, "Title", "SIMPAN & MUAT PROGRES", displayFont, 28, TextAnchor.MiddleCenter, Color.white);
            Stretch(modal.headerTitle.gameObject);

            // Rows container
            modal.autoSaveRow = BuildSlotRow(card.transform, "AutoSaveRow", -104f, displayFont, bodyFont,
                onSave: null,
                onLoad: () => modal.OnLoadSlot(0),
                onDelete: () => modal.OnDeleteSlot(0));

            modal.manualRows = new SlotRow[SaveSystem.SlotCount];
            for (int i = 0; i < SaveSystem.SlotCount; i++)
            {
                int slotNum = i + 1;
                modal.manualRows[i] = BuildSlotRow(card.transform, $"SlotRow_{slotNum}", -214f - (i * 106f), displayFont, bodyFont,
                    onSave: () => modal.OnSaveSlot(slotNum),
                    onLoad: () => modal.OnLoadSlot(slotNum),
                    onDelete: () => modal.OnDeleteSlot(slotNum));
            }

            // Status bar
            modal.statusText = CreateText(card.transform, "StatusText", "", bodyFont, 17, TextAnchor.MiddleCenter, new Color(0.42f, 0.25f, 0.12f, 1f));
            AnchorRect(modal.statusText.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 78f), new Vector2(880f, 30f));

            // Close button
            modal.closeButton = CreateButton(card.transform, "CloseBtn", "TUTUP [ESC]", displayFont, 19,
                new Color(0.24f, 0.15f, 0.09f, 1f), Color.white, new Vector2(220f, 48f));
            AnchorRect(modal.closeButton.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(220f, 48f));
            modal.closeButton.onClick.AddListener(modal.Close);

            return modal;
        }

        static SlotRow BuildSlotRow(Transform parent, string name, float topOffset, Font displayFont, Font bodyFont, Action onSave, Action onLoad, Action onDelete)
        {
            var rowGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline));
            rowGo.transform.SetParent(parent, false);
            AnchorRect(rowGo, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, topOffset), new Vector2(890f, 92f));
            rowGo.GetComponent<Image>().color = new Color(0.95f, 0.89f, 0.78f, 1f);
            var outl = rowGo.GetComponent<Outline>();
            outl.effectColor = new Color(0.75f, 0.63f, 0.48f, 1f);
            outl.effectDistance = new Vector2(1.5f, -1.5f);

            var title = CreateText(rowGo.transform, "SlotTitle", name, displayFont, 20, TextAnchor.MiddleLeft, new Color(0.20f, 0.12f, 0.06f, 1f));
            AnchorRect(title.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -12f), new Vector2(520f, 28f));

            var detail = CreateText(rowGo.transform, "SlotDetail", "", bodyFont, 15, TextAnchor.MiddleLeft, new Color(0.35f, 0.25f, 0.16f, 1f));
            AnchorRect(detail.gameObject, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 14f), new Vector2(560f, 32f));

            Button saveBtn = null;
            if (onSave != null)
            {
                saveBtn = CreateButton(rowGo.transform, "SaveBtn", "SIMPAN", displayFont, 16, new Color(0.92f, 0.56f, 0.08f, 1f), Color.white, new Vector2(96f, 44f));
                AnchorRect(saveBtn.gameObject, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-224f, 0f), new Vector2(96f, 44f));
                saveBtn.onClick.AddListener(() => onSave());
            }

            var loadBtn = CreateButton(rowGo.transform, "LoadBtn", "MUAT", displayFont, 16, new Color(0.18f, 0.56f, 0.28f, 1f), Color.white, new Vector2(94f, 44f));
            AnchorRect(loadBtn.gameObject, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-120f, 0f), new Vector2(94f, 44f));
            loadBtn.onClick.AddListener(() => onLoad?.Invoke());

            var deleteBtn = CreateButton(rowGo.transform, "DeleteBtn", "HAPUS", displayFont, 15, new Color(0.76f, 0.22f, 0.18f, 1f), Color.white, new Vector2(92f, 44f));
            AnchorRect(deleteBtn.gameObject, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-18f, 0f), new Vector2(92f, 44f));
            deleteBtn.onClick.AddListener(() => onDelete?.Invoke());

            return new SlotRow { title = title, detail = detail, saveBtn = saveBtn, loadBtn = loadBtn, deleteBtn = deleteBtn };
        }

        static Button CreateButton(Transform parent, string name, string label, Font font, int size, Color bg, Color fg, Vector2 dims)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = bg;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            var txt = CreateText(go.transform, "Label", label, font, size, TextAnchor.MiddleCenter, fg);
            Stretch(txt.gameObject);
            return btn;
        }

        static Text CreateText(Transform parent, string name, string content, Font font, int size, TextAnchor align, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var txt = go.GetComponent<Text>();
            txt.font = font;
            txt.fontSize = size;
            txt.alignment = align;
            txt.color = color;
            txt.text = content;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        static Font FindFont(string hint)
        {
            foreach (var t in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t != null && t.font != null && t.font.name.IndexOf(hint, StringComparison.OrdinalIgnoreCase) >= 0)
                    return t.font;
            foreach (var f in Resources.FindObjectsOfTypeAll<Font>())
                if (f != null && f.name.IndexOf(hint, StringComparison.OrdinalIgnoreCase) >= 0)
                    return f;
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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
