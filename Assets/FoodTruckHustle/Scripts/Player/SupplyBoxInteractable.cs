using System.Collections.Generic;
using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Delivered supply box (PF_SupplyBox_S / M / L).
    /// 1. Sealed: Hold E to rip tape and unpack flaps (plays OpenCloseAnimator.Open; ClutterItem starts counting
    ///    and visible preview chickens appear inside the open box).
    /// 2. Open with stock: Tap E to pull one FoodItem into PlayerHand (then store in FridgeStorage or CuttingStation).
    /// 3. Empty: Tap E to pick up the empty box (ItemInstance) and carry it to PF_TrashBin to clear clutter.
    /// </summary>
    [RequireComponent(typeof(ItemInstance))]
    public class SupplyBoxInteractable : MonoBehaviour, IInteractable
    {
        [Header("Box Setup")]
        [SerializeField] string boxLabel = "Kardus Stok";
        [SerializeField] OpenCloseAnimator boxAnimator;
        [SerializeField] ClutterItem clutterItem;
        [SerializeField] float unpackHoldDuration = 0.75f;

        [Header("Contents")]
        [SerializeField] ItemData contentsItem;
        [SerializeField] FoodItem foodPrefab;
        [SerializeField] int initialCount = 2;

        ItemInstance itemInstance;
        int remainingCount;
        bool unpacked;
        readonly List<GameObject> previewItems = new List<GameObject>();

        public int RemainingCount => remainingCount;
        public bool IsUnpacked => unpacked;
        public bool IsEmpty => unpacked && remainingCount <= 0;

        public InteractMode Mode => !unpacked ? InteractMode.Hold : InteractMode.Tap;
        public float HoldDuration => !unpacked ? unpackHoldDuration : 0f;

        public string Prompt => GetPrompt(null);

        void Awake()
        {
            itemInstance = GetComponent<ItemInstance>();
            if (boxAnimator == null) boxAnimator = GetComponentInChildren<OpenCloseAnimator>(true);
            if (clutterItem == null) clutterItem = GetComponentInChildren<ClutterItem>(true);
            remainingCount = Mathf.Max(0, initialCount);

            if (itemInstance != null)
            {
                itemInstance.isPackaged = false;
                if (itemInstance.data == null) itemInstance.data = contentsItem;
            }
        }

        public string GetPrompt(GameObject player)
        {
            var hand = player != null ? player.GetComponent<PlayerHand>() : null;
            bool handFull = hand != null && hand.HasItem;

            if (!unpacked)
                return $"Bongkar {boxLabel} ({remainingCount}x {(contentsItem != null ? contentsItem.displayName : "Ayam")})";

            if (remainingCount > 0)
            {
                string itemName = contentsItem != null ? contentsItem.displayName : "Ayam";
                return handFull
                    ? $"Tangan penuh (sisa {remainingCount}x {itemName} di kardus)"
                    : $"Ambil {itemName} (sisa {remainingCount})";
            }

            return handFull
                ? "Kardus Kosong (kosongkan tangan untuk mengambil & membuang)"
                : $"Ambil {boxLabel} Kosong (Sampah)";
        }

        public bool CanInteract(GameObject player)
        {
            if (!unpacked) return true;

            var hand = player != null ? player.GetComponent<PlayerHand>() : null;
            if (hand != null && hand.HasItem) return false;
            return true;
        }

        public void Interact(GameObject player)
        {
            if (!CanInteract(player)) return;

            if (!unpacked)
            {
                unpacked = true;
                if (boxAnimator != null) boxAnimator.Open();
                SpawnPreviewItems();
                GameEvents.RaisePlaySfx("unpack");
                KitchenFeedback.Say($"{boxLabel} dibongkar! Simpan ayam segar di kulkas.");
                return;
            }

            var hand = player != null ? player.GetComponent<PlayerHand>() : null;
            if (hand == null || hand.HasItem) return;

            if (remainingCount > 0)
            {
                if (foodPrefab == null)
                {
                    Debug.LogWarning($"[SupplyBoxInteractable] Missing foodPrefab on {name}");
                    return;
                }

                var spawned = Instantiate(foodPrefab, transform.position + Vector3.up * 0.25f, Quaternion.identity);
                if (hand.TryGiveFood(spawned))
                {
                    remainingCount--;
                    RemoveOnePreviewItem();
                    GameEvents.RaisePlaySfx("pickup");
                    if (remainingCount == 0)
                        KitchenFeedback.Say($"{boxLabel} sudah kosong — buang ke Tempat Sampah agar tidak menumpuk!");
                }
                else
                {
                    Destroy(spawned.gameObject);
                }
                return;
            }

            // Empty box: let player carry it to TrashBin (shrunk slightly in hand so it doesn't block view).
            if (itemInstance != null)
            {
                transform.localScale = Vector3.one * 0.45f;
                if (hand.TryGiveItem(itemInstance))
                    GameEvents.RaisePlaySfx("pickup");
            }
        }

        void SpawnPreviewItems()
        {
            if (foodPrefab == null || remainingCount <= 0) return;

            int cols = remainingCount <= 2 ? 2 : 3;
            float spacing = 0.11f;

            for (int i = 0; i < remainingCount; i++)
            {
                var preview = Instantiate(foodPrefab.gameObject, transform);
                preview.name = $"PreviewChicken_{i + 1}";

                // Disable gameplay scripts & colliders on preview copies so they don't spoil or block box raycasts.
                foreach (var col in preview.GetComponentsInChildren<Collider>(true)) col.enabled = false;
                foreach (var spoil in preview.GetComponentsInChildren<Spoilage>(true)) Destroy(spoil);
                foreach (var fi in preview.GetComponentsInChildren<FoodItem>(true)) Destroy(fi);

                int colIdx = i % cols;
                int rowIdx = i / cols;
                float x = (colIdx - (cols - 1) * 0.5f) * spacing;
                float z = (rowIdx - 0.5f) * spacing * 0.8f;
                preview.transform.localPosition = new Vector3(x, 0.08f, z);
                preview.transform.localRotation = Quaternion.Euler(0f, i * 40f, 0f);
                preview.transform.localScale = Vector3.one * 0.72f;
                previewItems.Add(preview);
            }
        }

        void RemoveOnePreviewItem()
        {
            if (previewItems.Count == 0) return;
            int last = previewItems.Count - 1;
            if (previewItems[last] != null) Destroy(previewItems[last]);
            previewItems.RemoveAt(last);
        }
    }
}
