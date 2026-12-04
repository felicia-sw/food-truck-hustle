using System.Collections;
using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Trash Bin (PF_TrashBin / PRP-13_TrashBin_Rig).
    /// Discards any held item (empty supply boxes, spoiled/burnt food, raw/cooked leftovers, packaged meals),
    /// animates the lid open/close, and emits OnPlaySfx("trash").
    /// </summary>
    public class TrashBinInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] OpenCloseAnimator lidAnimator;
        [SerializeField] float lidOpenSeconds = 1.1f;

        Coroutine closeRoutine;

        public string Prompt => GetPrompt(null);

        void Awake()
        {
            if (lidAnimator == null) lidAnimator = GetComponentInChildren<OpenCloseAnimator>(true);
        }

        public string GetPrompt(GameObject player)
        {
            if (player == null) return "Tempat Sampah";

            var playerHand = player.GetComponent<PlayerHand>();
            if (playerHand != null && playerHand.HasItem)
                return $"Buang {playerHand.HeldDisplayName}";

            var hand = player.GetComponent<IPlayerHand>();
            if (hand != null && hand.HasItem)
                return "Buang barang di tangan";

            return "Tempat Sampah (pegang barang untuk membuang)";
        }

        public bool CanInteract(GameObject player)
        {
            if (player == null) return false;
            var hand = player.GetComponent<IPlayerHand>();
            return hand != null && hand.HasItem;
        }

        public void Interact(GameObject player)
        {
            if (!CanInteract(player)) return;

            var playerHand = player.GetComponent<PlayerHand>();
            string itemName = playerHand != null ? playerHand.HeldDisplayName : "item";

            var hand = player.GetComponent<IPlayerHand>();
            if (playerHand != null && playerHand.HandsAnimator != null)
                playerHand.HandsAnimator.Place();

            hand.ClearItem();
            GameEvents.RaisePlaySfx("trash");
            KitchenFeedback.Say($"Membuang {itemName}");

            if (lidAnimator != null)
            {
                if (closeRoutine != null) StopCoroutine(closeRoutine);
                closeRoutine = StartCoroutine(OpenAndCloseLid());
            }
        }

        IEnumerator OpenAndCloseLid()
        {
            float openDur = lidAnimator.Open();
            yield return new WaitForSeconds(Mathf.Max(openDur, lidOpenSeconds));
            lidAnimator.Close();
            closeRoutine = null;
        }
    }
}
