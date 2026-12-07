using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Implements IPlayerHand on PF_PlayerFPS.
    /// Carries either a Core ItemInstance (packaged meal, empty supply box, trash) OR a Person 2 FoodItem
    /// (whole chicken, drumstick, wing, boneless), anchoring it cleanly in front of the FPS camera and
    /// triggering ChefHandsAnimator poses.
    /// </summary>
    public class PlayerHand : MonoBehaviour, IPlayerHand
    {
        [SerializeField] Transform holdAnchor;
        [SerializeField] ChefHandsAnimator handsAnimator;

        ItemInstance heldItem;
        FoodItem heldFood;
        Camera mainCam;
        Camera viewModelCam;
        int viewModelLayer = -1;

        public ItemInstance HeldItem => heldItem;
        public FoodItem HeldFood => heldFood;
        public bool HasItem => heldItem != null || heldFood != null;

        public GameObject HeldObject
        {
            get
            {
                if (heldItem != null) return heldItem.gameObject;
                if (heldFood != null) return heldFood.gameObject;
                return null;
            }
        }

        public static string FormatFoodState(FoodState state) => state switch
        {
            FoodState.Raw => "Mentah",
            FoodState.Cut => "Potong",
            FoodState.Floured => "Bertepung",
            FoodState.Cooked => "Matang",
            FoodState.Burnt => "GOSONG!",
            FoodState.Spoiled => "BASI!",
            _ => state.ToString()
        };

        public string HeldDisplayName
        {
            get
            {
                if (heldFood != null) return $"{heldFood.DisplayName} ({FormatFoodState(heldFood.State)})";
                if (heldItem != null)
                {
                    string baseName = heldItem.data != null && !string.IsNullOrEmpty(heldItem.data.displayName)
                        ? heldItem.data.displayName
                        : heldItem.name;
                    return heldItem.isPackaged ? $"{baseName} [Dikemas]" : baseName;
                }
                return string.Empty;
            }
        }

        public ChefHandsAnimator HandsAnimator => handsAnimator;

        void Awake()
        {
            if (handsAnimator == null)
                handsAnimator = GetComponentInChildren<ChefHandsAnimator>(true);

            viewModelLayer = LayerMask.NameToLayer("ViewModel");
            foreach (var cam in GetComponentsInChildren<Camera>(true))
            {
                if (cam.name == "ViewModelCamera") viewModelCam = cam;
                else if (mainCam == null) mainCam = cam;
            }

            AttachHoldAnchorToRightHand();
        }

        void AttachHoldAnchorToRightHand()
        {
            if (holdAnchor == null || handsAnimator == null) return;
            var armR = handsAnimator.transform.Find("FP_Hands_Rig/FP_Root/Arm_R");
            if (armR == null) return;

            holdAnchor.SetParent(armR, false);
            holdAnchor.localPosition = new Vector3(0.06f, 0.58f, -0.05f);
            holdAnchor.localRotation = Quaternion.identity;
            holdAnchor.localScale = Vector3.one;
            if (viewModelLayer >= 0)
                holdAnchor.gameObject.layer = viewModelLayer;
        }

        void LateUpdate()
        {
            if (mainCam != null && holdAnchor != null && HasItem)
            {
                // Keep held food/boxes upright relative to the player's view while following Arm_R's animated position 1:1
                holdAnchor.rotation = mainCam.transform.rotation;
            }

            if (mainCam == null || viewModelCam == null) return;
            if (viewModelCam.enabled != mainCam.enabled)
                viewModelCam.enabled = mainCam.enabled;
            if (!Mathf.Approximately(viewModelCam.fieldOfView, mainCam.fieldOfView))
                viewModelCam.fieldOfView = mainCam.fieldOfView;
        }

        public bool TryGiveItem(ItemInstance item)
        {
            if (item == null || HasItem) return false;

            heldItem = item;
            heldFood = item.GetComponent<FoodItem>();
            AttachToHand(item.transform);
            SetPhysicsActive(item.gameObject, false);

            if (handsAnimator != null) handsAnimator.Pickup();
            return true;
        }

        public ItemInstance TakeItem()
        {
            if (heldItem == null) return null;

            var item = heldItem;
            heldItem = null;
            heldFood = null;
            item.transform.SetParent(null, true);
            SetLayerRecursive(item.gameObject, 0);
            SetPhysicsActive(item.gameObject, true);

            if (handsAnimator != null) handsAnimator.Place();
            return item;
        }

        public void ClearItem()
        {
            if (heldItem != null)
            {
                var go = heldItem.gameObject;
                heldItem = null;
                heldFood = null;
                Destroy(go);
                if (handsAnimator != null) handsAnimator.Place();
                return;
            }

            if (heldFood != null)
            {
                var go = heldFood.gameObject;
                heldFood = null;
                Destroy(go);
                if (handsAnimator != null) handsAnimator.Place();
            }
        }

        /// <summary>Picks up a Person 2 FoodItem (detaching it from its current ItemHolder if any).</summary>
        public bool TryGiveFood(FoodItem food)
        {
            if (food == null || HasItem) return false;

            if (food.Holder != null)
                food.Holder.Remove(food);

            if (food.State == FoodState.Raw)
                HandHygiene.MarkDirty();

            heldFood = food;
            heldItem = food.GetComponent<ItemInstance>();
            AttachToHand(food.transform);
            SetPhysicsActive(food.gameObject, false);

            if (handsAnimator != null)
                handsAnimator.Pickup();

            return true;
        }

        /// <summary>Releases the currently carried FoodItem so it can be placed into an ItemHolder.</summary>
        public FoodItem TakeFood()
        {
            if (heldFood == null) return null;

            var food = heldFood;
            heldFood = null;
            heldItem = null;
            food.transform.SetParent(null, true);
            SetLayerRecursive(food.gameObject, 0);
            SetPhysicsActive(food.gameObject, true);

            if (handsAnimator != null) handsAnimator.Place();
            return food;
        }

        void AttachToHand(Transform target)
        {
            var anchor = holdAnchor != null ? holdAnchor : transform;
            target.SetParent(anchor, false);
            target.localPosition = Vector3.zero;
            target.localRotation = Quaternion.identity;
            if (viewModelLayer >= 0)
                SetLayerRecursive(target.gameObject, viewModelLayer);
        }

        static void SetLayerRecursive(GameObject go, int layer)
        {
            if (go == null) return;
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = layer;
        }

        static void SetPhysicsActive(GameObject go, bool active)
        {
            foreach (var col in go.GetComponentsInChildren<Collider>(true))
                col.enabled = active;
            foreach (var rb in go.GetComponentsInChildren<Rigidbody>(true))
                rb.isKinematic = !active;
        }
    }
}
