using System.Collections.Generic;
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

        // FIFO stack of extra raw/cut chicken carried behind heldFood. heldFood is always the front piece,
        // so every IPlayerHand caller still sees exactly one held item; placing it moves the next one forward.
        public const int MaxCarry = 6;
        const float StackSpacing = 0.07f;
        readonly List<FoodItem> carried = new List<FoodItem>();
        Camera mainCam;
        Camera viewModelCam;
        int viewModelLayer = -1;

        public ItemInstance HeldItem => heldItem;
        public FoodItem HeldFood => heldFood;
        public bool HasItem => heldItem != null || heldFood != null;

        /// <summary>Pieces waiting behind the one in hand.</summary>
        public int ExtraCount { get { carried.RemoveAll(f => f == null); return carried.Count; } }
        /// <summary>All pieces held: the one in hand plus the ones waiting behind it.</summary>
        public int CarryCount => (heldFood != null ? 1 : 0) + ExtraCount;

        /// <summary>Front piece first, then the rest in order.</summary>
        public IEnumerable<FoodItem> AllHeldFood
        {
            get
            {
                if (heldFood != null) yield return heldFood;
                foreach (var f in carried) if (f != null) yield return f;
            }
        }

        /// <summary>
        /// Chicken that can be stacked: raw/cut (group 0) or cooked (group 1). Burnt/spoiled food, boxes and meals
        /// go one at a time. -1 = not stackable.
        /// </summary>
        public static int StackGroup(FoodItem food)
        {
            if (food == null || food.Data == null || !food.Data.needsFridge) return -1;
            if (food.State == FoodState.Raw || food.State == FoodState.Cut) return 0;
            if (food.State == FoodState.Cooked) return 1;
            return -1;
        }

        public static bool IsStackable(FoodItem food) => StackGroup(food) >= 0;

        /// <summary>True when one more piece like this could join what is held. Raw and cooked never mix.</summary>
        public bool CanStack(FoodItem food)
        {
            int group = StackGroup(food);
            if (group < 0) return false;
            if (!HasItem) return true;
            return heldFood != null && StackGroup(heldFood) == group && CarryCount < MaxCarry;
        }

        /// <summary>Adds a piece to the back of the held stack (or into the empty hand).</summary>
        public bool TryStackFood(FoodItem food)
        {
            if (!CanStack(food)) return false;
            if (!HasItem) return TryGiveFood(food);

            if (food.Holder != null) food.Holder.Remove(food);
            if (food.State == FoodState.Raw) HandHygiene.MarkDirty();
            carried.Add(food);
            AttachToHand(food.transform);
            SetPhysicsActive(food.gameObject, false);
            LayoutCarried();
            return true;
        }

        /// <summary>Puts a piece back at the front (used when placing it failed).</summary>
        public void ReturnToFront(FoodItem food)
        {
            if (food == null) return;
            if (heldFood != null)
            {
                carried.Insert(0, heldFood);
                heldFood = null;
                heldItem = null;
            }
            heldFood = food;
            heldItem = food.GetComponent<ItemInstance>();
            AttachToHand(food.transform);
            SetPhysicsActive(food.gameObject, false);
            LayoutCarried();
        }

        void PromoteNext()
        {
            carried.RemoveAll(f => f == null);
            if (carried.Count == 0) return;
            var next = carried[0];
            carried.RemoveAt(0);
            heldFood = next;
            heldItem = next.GetComponent<ItemInstance>();
            next.transform.localPosition = Vector3.zero;
            LayoutCarried();
        }

        void LayoutCarried()
        {
            for (int i = 0; i < carried.Count; i++)
                if (carried[i] != null)
                    carried[i].transform.localPosition = new Vector3(0f, StackSpacing * (i + 1), 0f);
        }

        /// <summary>Destroys everything held, stack included (Restart Day).</summary>
        public void ClearAll()
        {
            foreach (var f in carried) if (f != null) Destroy(f.gameObject);
            carried.Clear();
            ClearItem();
        }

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
                if (heldFood != null)
                {
                    int extra = ExtraCount;
                    return $"{heldFood.DisplayName} ({FormatFoodState(heldFood.State)})" + (extra > 0 ? $" +{extra}" : "");
                }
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
            var savedScale = item.transform.localScale;
            item.transform.SetParent(null, true);
            item.transform.localScale = savedScale;
            SetLayerRecursive(item.gameObject, 0);
            SetPhysicsActive(item.gameObject, true);

            PromoteNext();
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
                PromoteNext();
                if (handsAnimator != null) handsAnimator.Place();
                return;
            }

            if (heldFood != null)
            {
                var go = heldFood.gameObject;
                heldFood = null;
                Destroy(go);
                PromoteNext();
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
            var savedScale = food.transform.localScale;
            food.transform.SetParent(null, true);
            food.transform.localScale = savedScale;
            SetLayerRecursive(food.gameObject, 0);
            SetPhysicsActive(food.gameObject, true);

            PromoteNext();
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
