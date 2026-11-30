using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Delivered supply box (PF_SupplyBox_S / M / L).
    /// 1. Sealed: Hold E to rip tape and unpack flaps (plays OpenCloseAnimator.Open; ClutterItem starts counting).
    /// 2. Open with stock: Tap E to pull one FoodItem into PlayerHand (then store in FridgeStorage or CuttingStation).
    /// 3. Empty: Tap E to pick up the empty box (ItemInstance) and carry it to PF_TrashBin to clear clutter.
    /// </summary>
    [RequireComponent(typeof(ItemInstance))]
    public class SupplyBoxInteractable : MonoBehaviour, IInteractable
    {
        [Header("Box Setup")]
        [SerializeField] string boxLabel = "Supply Box";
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
                return $"Unpack {boxLabel} ({remainingCount}x {(contentsItem != null ? contentsItem.displayName : "Chicken")})";

            if (remainingCount > 0)
            {
                string itemName = contentsItem != null ? contentsItem.displayName : "Chicken";
                return handFull
                    ? $"Hands full ({remainingCount}x {itemName} left in box)"
                    : $"Take {itemName} ({remainingCount} left)";
            }

            return handFull
                ? "Empty Box (free your hands to pick up & trash)"
                : $"Pick up Empty {boxLabel} (Trash)";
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
                GameEvents.RaisePlaySfx("unpack");
                KitchenFeedback.Say($"{boxLabel} unpacked! Store fresh chicken in the fridge.");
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
                    GameEvents.RaisePlaySfx("pickup");
                    if (remainingCount == 0)
                        KitchenFeedback.Say($"{boxLabel} is now empty — toss it in the Trash Bin to avoid clutter!");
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
    }
}
