using System.Reflection;
using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Makes the 3D EQP-15_POS_Counter interactable so the player opens the Supplier &amp; Upgrade UI
    /// directly from the cashier terminal (replacing the unmodeled smartphone prop).
    /// Binds to Person 1's SupplierUIController.SetOpen(bool) via reflection so this compiles
    /// cleanly even in isolated Person 3 branches before MainScene integration.
    /// </summary>
    public class POSCounterInteractable : MonoBehaviour, IInteractable
    {
        Component supplierController;
        MethodInfo setOpenMethod;
        PropertyInfo isOpenProp;

        public string Prompt => "[E] Buka Kasir POS (Supplier & Upgrade)";

        public bool CanInteract(GameObject player)
        {
            if (GameManager.Instance == null) return true;
            var s = GameManager.Instance.CurrentState;
            return s == GameState.Prep || s == GameState.Open;
        }

        public void Interact(GameObject player)
        {
            if (supplierController == null) BindSupplierUI();

            if (supplierController != null && setOpenMethod != null)
            {
                bool currentlyOpen = isOpenProp != null && (bool)isOpenProp.GetValue(supplierController);
                bool nextOpen = !currentlyOpen;
                setOpenMethod.Invoke(supplierController, new object[] { nextOpen });
                if (nextOpen)
                {
                    var rt = supplierController.GetComponentInChildren<RectTransform>();
                    if (rt != null) StartCoroutine(UIJuiceAnimator.PopScale(rt, 0.82f, 0.24f));
                }
                return;
            }

            GameEvents.RaisePlaySfx("click");
            KitchenFeedback.Say("Kasir POS: Supplier & Upgrade (otomatis terhubung ke PF_SupplierUI di MainScene)");
        }

        void BindSupplierUI()
        {
            var behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            foreach (var mb in behaviours)
            {
                if (mb == null || mb.GetType().Name != "SupplierUIController") continue;
                var m = mb.GetType().GetMethod("SetOpen", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(bool) }, null);
                if (m == null) continue;

                supplierController = mb;
                setOpenMethod = m;
                isOpenProp = mb.GetType().GetProperty("IsOpen", BindingFlags.Public | BindingFlags.Instance);
                return;
            }
        }
    }
}
