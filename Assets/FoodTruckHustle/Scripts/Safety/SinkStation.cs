using System.Collections;
using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Sink (EQP-09). Interact opens the faucet (water effect comes from the handle's OpenCloseAnimator),
    /// waits `washSeconds`, closes it and cleans the chef's hands. Washing dirty hands gives a small bonus.
    /// </summary>
    public class SinkStation : MonoBehaviour, IInteractable
    {
        [SerializeField] OpenCloseAnimator faucetHandle;
        [SerializeField] float washSeconds = 3f;
        [SerializeField] float cleanBonus = 5f;

        public bool Washing { get; private set; }

        public string Prompt => Washing ? "Mencuci tangan..." : HandHygiene.Dirty ? "Cuci tangan" : "Cuci tangan (sudah bersih)";

        public bool CanInteract(GameObject player) => !Washing;

        public void Interact(GameObject player)
        {
            if (CanInteract(player)) StartCoroutine(Wash());
        }

        IEnumerator Wash()
        {
            Washing = true;
            if (faucetHandle != null) faucetHandle.Open();
            GameEvents.RaisePlaySfx("wash");
            yield return new WaitForSeconds(washSeconds);
            if (faucetHandle != null) faucetHandle.Close();
            bool wasDirty = HandHygiene.Dirty;
            HandHygiene.Wash();
            if (wasDirty)
            {
                float bonus = cleanBonus <= 1.01f ? 5f : cleanBonus;
                GameEvents.RaiseHygieneDelta(bonus, "Cuci tangan");
                KitchenFeedback.Say($"Tangan sudah bersih (+{bonus:0}% Hygiene)");
            }
            else
            {
                KitchenFeedback.Say("Tangan sudah bersih");
            }
            Washing = false;
        }

        void OnDisable() => Washing = false;
    }
}
