using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Serving window IInteractable placed at the food truck counter (z ~ -1.25).
    /// Supports handing over a packaged ItemInstance from Person 1's IPlayerHand, OR
    /// pulling a sealed MenuRecipe directly from Person 2's AssemblyStation when empty-handed.
    /// </summary>
    public class ServingWindowInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] QueueManager queueManager;
        [SerializeField] AssemblyStation assemblyStation;

        public string Prompt => GetPrompt(null);

        void Start()
        {
            if (queueManager == null) queueManager = QueueManager.Instance ?? FindFirstObjectByType<QueueManager>();
            if (assemblyStation == null) assemblyStation = FindFirstObjectByType<AssemblyStation>();
        }

        public string GetPrompt(GameObject player)
        {
            var front = queueManager != null ? queueManager.FrontCustomer : null;
            if (front == null || !front.IsWaitingForOrder)
                return string.Empty;

            var hand = player != null ? player.GetComponent<IPlayerHand>() : null;
            if (hand != null && hand.HasItem && hand.HeldItem != null)
            {
                string heldName = hand.HeldItem.data != null ? hand.HeldItem.data.displayName : "Makanan";
                return $"[E] Sajikan {heldName} (Pesanan: {front.CurrentOrder.DisplayName})";
            }

            if (assemblyStation != null && assemblyStation.Packed != null)
            {
                return $"[E] Sajikan {assemblyStation.Packed.displayName} (Pesanan: {front.CurrentOrder.DisplayName})";
            }

            return $"Pesanan Customer: {front.CurrentOrder.DisplayName}";
        }

        public bool CanInteract(GameObject player)
        {
            var front = queueManager != null ? queueManager.FrontCustomer : null;
            if (front == null || !front.IsWaitingForOrder) return false;

            var hand = player != null ? player.GetComponent<IPlayerHand>() : null;
            if (hand != null && hand.HasItem && hand.HeldItem != null) return true;

            return assemblyStation != null && assemblyStation.Packed != null;
        }

        public void Interact(GameObject player)
        {
            var front = queueManager != null ? queueManager.FrontCustomer : null;
            if (front == null || !front.IsWaitingForOrder || OrderManager.Instance == null) return;

            var hand = player != null ? player.GetComponent<IPlayerHand>() : null;
            if (hand != null && hand.HasItem && hand.HeldItem != null)
            {
                ItemInstance held = hand.HeldItem;
                var result = OrderManager.Instance.TryServeItemInstance(front, held, out string msg);
                if (result != ServeResult.NotPackaged)
                {
                    ItemInstance taken = hand.TakeItem();
                    if (taken != null) Destroy(taken.gameObject);
                }
                KitchenFeedback.Say(msg);
                return;
            }

            if (assemblyStation != null && assemblyStation.Packed != null)
            {
                MenuRecipe packed = assemblyStation.TakePackedMeal();
                if (packed != null)
                {
                    OrderManager.Instance.TryServePackagedItem(front, packed.packagedItem, FoodState.Cooked, out string msg);
                    KitchenFeedback.Say(msg);
                }
            }
        }
    }
}
