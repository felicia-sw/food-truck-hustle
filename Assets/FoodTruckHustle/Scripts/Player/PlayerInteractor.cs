using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FoodTruckHustle
{
    /// <summary>
    /// Center-screen raycast interaction controller for PF_PlayerFPS.
    /// Supports:
    /// - IInteractable (Tap, Hold with HoldDuration, and continuous hold-to-chop on CuttingStation)
    /// - Picking up / placing Person 2 FoodItems across ItemHolders (CuttingBoard, Fryer, Stove, Assembly, Fridge)
    /// - Taking sealed packaged meals from AssemblyStation as an ItemInstance ready for ServingWindow or TrashBin
    /// - Emitting GameEvents.OnInteractPromptChanged(prompt, holdProgress01) for Person 3's HUD
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] Camera playerCamera;
        [SerializeField] InputActionAsset inputActions;
        [SerializeField] PlayerHand playerHand;
        [SerializeField] PlayerFPSController fpsController;

        [Header("Raycast Settings")]
        [SerializeField] float interactRange = 1.75f;
        [SerializeField] LayerMask interactMask = ~(1 << 2); // ignore Unity's Ignore Raycast layer (2)

        InputAction interactAction;

        IInteractable currentHoldTarget;
        float holdTimer;
        string lastPrompt = null;

        // [G] carry-all: take every raw/cut chicken piece from a board/fridge, or put down as many as fit.
        bool carryAllDown;
        string carryHint = string.Empty;
        float lastProgress = -1f;
        readonly RaycastHit[] hitBuffer = new RaycastHit[16];
        int lastHitCount;
        Ray lastRay;

        public float InteractRange
        {
            get => interactRange;
            set => interactRange = Mathf.Max(1f, value);
        }

        void Awake()
        {
            if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
            if (playerHand == null) playerHand = GetComponent<PlayerHand>();
            if (fpsController == null) fpsController = GetComponent<PlayerFPSController>();

            if (inputActions != null)
            {
                var playerMap = inputActions.FindActionMap("Player", true);
                interactAction = playerMap.FindAction("Interact", false);
            }
        }

        void OnEnable()
        {
            interactAction?.Enable();
        }

        void OnDisable()
        {
            interactAction?.Disable();
            EmitPrompt(string.Empty, 0f);
        }

        void Update()
        {
            carryHint = string.Empty;
            carryAllDown = Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame;

            if (AlthafGorengEasterEggUI.IsOpen || (fpsController != null && !fpsController.ControlsEnabled))
            {
                ResetHold();
                EmitPrompt(string.Empty, 0f);
                return;
            }

            if (playerCamera == null) return;

            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            lastRay = ray;
            int hitCount = Physics.RaycastNonAlloc(ray, hitBuffer, interactRange, interactMask, QueryTriggerInteraction.Collide);
            lastHitCount = hitCount;
            if (hitCount == 0)
            {
                ResetHold();
                EmitPrompt(string.Empty, 0f);
                return;
            }

            // Insertion sort by distance (zero allocation, hitCount <= 16)
            for (int i = 1; i < hitCount; i++)
            {
                var key = hitBuffer[i];
                int j = i - 1;
                while (j >= 0 && hitBuffer[j].distance > key.distance)
                {
                    hitBuffer[j + 1] = hitBuffer[j];
                    j--;
                }
                hitBuffer[j + 1] = key;
            }

            // Walk sorted hits from nearest to farthest:
            // - Skip hits inside the camera origin or on the player's own colliders.
            // - Ignore non-interactable triggers so they never block stations behind them.
            // - Stop at solid non-interactable geometry (walls/counters) so players cannot reach through walls.
            // - When empty-handed, prefer a directly reachable FoodItem (whose holder allows taking, e.g. not behind a closed fridge door).
            GameObject bestHit = null;
            GameObject firstInteractableHit = null;
            bool emptyHanded = playerHand != null && !playerHand.HasItem;

            for (int i = 0; i < hitCount; i++)
            {
                var h = hitBuffer[i];
                if (h.distance <= 0.01f) continue;
                if (h.collider.transform.IsChildOf(transform)) continue;

                var go = h.collider.gameObject;
                var hitFood = go.GetComponentInParent<FoodItem>();
                var hitInteractable = go.GetComponentInParent<IInteractable>();
                var hitHolder = go.GetComponentInParent<ItemHolder>();

                bool isRelevant = hitFood != null || hitInteractable != null || hitHolder != null;
                if (!isRelevant)
                {
                    if (h.collider.isTrigger) continue; // ignore decorative/zone triggers
                    break; // solid wall or counter blocks anything behind it
                }

                if (emptyHanded && hitFood != null && !IsStationManagedFood(hitFood) && (hitFood.Holder == null || hitFood.Holder.CanTake))
                {
                    bestHit = go;
                    break;
                }

                if (firstInteractableHit == null)
                    firstInteractableHit = go;
            }

            if (bestHit == null)
                bestHit = firstInteractableHit;

            if (bestHit == null)
            {
                ResetHold();
                EmitPrompt(string.Empty, 0f);
                return;
            }

            bool primaryDown = interactAction != null && interactAction.WasPressedThisFrame();
            bool primaryHeld = interactAction != null && interactAction.IsPressed();
            bool secondaryDown = (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
                              || (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame);

            ProcessTarget(bestHit, primaryDown, primaryHeld, secondaryDown);
        }

        static bool IsStationManagedFood(FoodItem food)
        {
            if (food == null || food.Holder == null) return false;
            if (food.Holder is AssemblyStation asm && asm.Packed == null) return true;
            return food.Holder is FryerStation || food.Holder is StoveStation;
        }

        FoodItem ResolveTargetedFood(ItemHolder holder, FoodItem directHitFood)
        {
            if (holder == null || holder.Items.Count == 0) return null;
            if (directHitFood != null && directHitFood.Holder == holder) return directHitFood;

            // Check if the cursor ray directly hit any FoodItem inside this holder (even behind the holder's outer BoxCollider).
            for (int i = 0; i < lastHitCount; i++)
            {
                var h = hitBuffer[i];
                if (h.distance <= 0.01f) continue;
                if (h.collider.transform.IsChildOf(transform)) continue;

                var go = h.collider.gameObject;
                var hitFood = go.GetComponentInParent<FoodItem>();
                if (hitFood != null && hitFood.Holder == holder)
                    return hitFood;

                bool isRelevant = hitFood != null
                    || go.GetComponentInParent<IInteractable>() != null
                    || go.GetComponentInParent<ItemHolder>() != null;
                if (!isRelevant && !h.collider.isTrigger)
                    break;
            }

            // Fallback: pick the item inside the holder closest to the center-screen cursor ray.
            FoodItem closest = null;
            float bestSqrDist = float.MaxValue;
            for (int i = 0; i < holder.Items.Count; i++)
            {
                var item = holder.Items[i];
                if (item == null) continue;
                Vector3 toItem = item.transform.position - lastRay.origin;
                float proj = Vector3.Dot(toItem, lastRay.direction);
                if (proj < 0f) continue;
                float sqrDist = (toItem - lastRay.direction * proj).sqrMagnitude;
                if (sqrDist < bestSqrDist)
                {
                    bestSqrDist = sqrDist;
                    closest = item;
                }
            }

            return closest != null ? closest : holder.Items[holder.Items.Count - 1];
        }

        static FoodItem TakeSpecific(ItemHolder holder, FoodItem target)
        {
            if (holder == null || !holder.CanTake) return null;
            if (target != null && target.Holder == holder && holder.Remove(target))
                return target;
            return holder.TakeLast();
        }

        void ProcessTarget(GameObject hitObj, bool primaryDown, bool primaryHeld, bool secondaryDown)
        {
            var interactable = hitObj.GetComponentInParent<IInteractable>();
            var holder = hitObj.GetComponentInParent<ItemHolder>();
            var food = hitObj.GetComponentInParent<FoodItem>();

            if (food != null && food.Holder != null)
            {
                if (holder == null) holder = food.Holder;
                if (interactable == null) interactable = food.Holder as IInteractable;
            }

            if (HandleCarryAll(holder)) return;

            // 1. Holding a FoodItem and aiming at an ItemHolder that accepts it -> Place directly with E/LMB!
            if (playerHand != null && playerHand.HeldFood != null && holder != null)
            {
                // If it's a closed fridge, let primary interact open the fridge door first.
                var fridge = holder as FridgeStorage;
                if (fridge != null && !fridge.IsOpen)
                {
                    HandleStandardInteractable(fridge, primaryDown, primaryHeld);
                    return;
                }

                // Full (e.g. fryer basket with 4 pieces): say so, and fall through so E still works the station
                // itself (lower the basket, close the fridge) while food is in hand.
                if (holder.IsFull && holder.Accepts(playerHand.HeldFood))
                    carryHint = $"PENUH ({holder.Items.Count}/{holder.Capacity})";
                else if (holder.Accepts(playerHand.HeldFood))
                {
                    ResetHold();
                    int carrying = playerHand.CarryCount;
                    EmitPrompt($"[E] Letakkan {playerHand.HeldFood.DisplayName}"
                        + (carrying > 1 ? $"  |  [G] Letakkan semua ({carrying})" : ""), 0f);
                    if (carryAllDown && carrying > 1)
                    {
                        int placed = 0;
                        while (playerHand.HeldFood != null && holder.Accepts(playerHand.HeldFood))
                        {
                            var next = playerHand.TakeFood();
                            if (next == null) break;
                            if (!holder.TryPlace(next)) { playerHand.ReturnToFront(next); break; }
                            placed++;
                        }
                        if (placed > 0)
                        {
                            GameEvents.RaisePlaySfx("place");
                            if (playerHand.HasItem) KitchenFeedback.Say($"{placed} diletakkan, tempat penuh");
                        }
                        return;
                    }
                    if (primaryDown || secondaryDown)
                    {
                        var item = playerHand.TakeFood();
                        if (item != null)
                        {
                            if (!holder.TryPlace(item))
                                playerHand.ReturnToFront(item);
                            else
                                GameEvents.RaisePlaySfx("place");
                        }
                    }
                    return;
                }
            }

            // 2. Empty-handed aiming directly at a FoodItem collider -> Pick up with E/LMB (unless it's a whole chicken ready to chop on CuttingStation, or inside an active Assembly/Fryer/Stove station).
            if (playerHand != null && !playerHand.HasItem && food != null && !IsStationManagedFood(food))
            {
                var cutting = food.Holder as CuttingStation;
                bool isChoppableOnBoard = cutting != null && food.IsWhole && food.State != FoodState.Spoiled;

                if (isChoppableOnBoard)
                {
                    // Stay on the chop branch even during the brief busy window between chops so E never accidentally picks up the chicken mid-chop.
                    string chopPrompt = !string.IsNullOrEmpty(cutting.Prompt) ? cutting.Prompt : $"Potong {food.DisplayName}";
                    EmitPrompt($"[Tahan E] {chopPrompt}  |  [Klik Kanan] Ambil {food.DisplayName}", cutting.Progress01);
                    if (primaryHeld)
                    {
                        if (cutting.CanInteract(gameObject))
                        {
                            cutting.Interact(gameObject);
                            GameEvents.RaisePlaySfx("chop");
                        }
                    }
                    else if (secondaryDown && cutting.CanInteract(gameObject) && (food.Holder == null || food.Holder.CanTake))
                    {
                        playerHand.TryGiveFood(food);
                        GameEvents.RaisePlaySfx("pickup");
                    }
                    return;
                }

                if (food.Holder == null || food.Holder.CanTake)
                {
                    ResetHold();
                    EmitPrompt($"[E] Ambil {food.DisplayName} ({PlayerHand.FormatFoodState(food.State)})", 0f);
                    if (primaryDown || secondaryDown)
                    {
                        playerHand.TryGiveFood(food);
                        GameEvents.RaisePlaySfx("pickup");
                    }
                    return;
                }
            }

            // 3. Packed AssemblyStation -> Take sealed meal as a carried ItemInstance (for ServingWindow or TrashBin).
            if (interactable is AssemblyStation assembly && assembly.Packed != null && playerHand != null && !playerHand.HasItem)
            {
                ResetHold();
                string sauceTag = assembly.PackedSauce != SauceType.None ? $" + {SauceUtility.GetDisplayName(assembly.PackedSauce)}" : "";
                EmitPrompt($"[E] Ambil {assembly.Packed.displayName}{sauceTag}", 0f);
                if (primaryDown)
                {
                    var meal = assembly.TakePackedMeal(out SauceType mealSauce);
                    if (meal != null)
                    {
                        var packedGo = SpawnCarriedMeal(meal, mealSauce);
                        playerHand.TryGiveItem(packedGo);
                        GameEvents.RaisePlaySfx("pickup");
                    }
                }
                return;
            }

            // 3b. Open FridgeStorage with items inside -> [E] directly grabs the chicken piece, [RMB/R] closes the door!
            if (interactable is FridgeStorage openFridge && openFridge.IsOpen && openFridge.Items.Count > 0 && playerHand != null && !playerHand.HasItem)
            {
                ResetHold();
                var targetFood = ResolveTargetedFood(openFridge, food);
                string itemLabel = targetFood != null ? targetFood.DisplayName : "Item";
                EmitPrompt($"[E] Ambil {itemLabel} ({openFridge.Items.Count} di kulkas)  |  [Klik Kanan / R] Tutup kulkas", 0f);
                if (primaryDown)
                {
                    var taken = TakeSpecific(openFridge, targetFood);
                    if (taken != null)
                    {
                        playerHand.TryGiveFood(taken);
                        GameEvents.RaisePlaySfx("pickup");
                    }
                }
                else if (secondaryDown)
                {
                    openFridge.Interact(gameObject);
                }
                return;
            }

            // 3c. AssemblyStation with cooked items -> allow [Q] to add/cycle Korean Fried Chicken sauce before sealing!
            if (interactable is AssemblyStation openAssembly && openAssembly.Packed == null && openAssembly.Items.Count > 0)
            {
                bool sauceKeyDown = Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame;
                if (sauceKeyDown)
                {
                    openAssembly.CycleSauce();
                    return;
                }
            }

            // 3d. Secret Deep-Fryer Easter Egg ("Althaf Goreng" Breaking News) on [F] — one-time prompt so it stays out of the way; replayable in Settings.
            bool canOfferFryerEasterEgg = interactable is FryerStation && !AlthafGorengEasterEggUI.HasBeenTriggered;
            if (canOfferFryerEasterEgg && Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
            {
                ResetHold();
                AlthafGorengEasterEggUI.Trigger();
                return;
            }

            // 4. Standard IInteractable (plus optional RMB/R take-from-holder shortcut on stations that are also ItemHolders).
            if (interactable != null)
            {
                bool canTakeFromHolder = holder != null && holder.CanTake && holder.Items.Count > 0 && playerHand != null && !playerHand.HasItem;
                FoodItem targetedFood = canTakeFromHolder ? ResolveTargetedFood(holder, food) : null;

                if (secondaryDown && canTakeFromHolder)
                {
                    var taken = TakeSpecific(holder, targetedFood);
                    if (taken != null)
                    {
                        playerHand.TryGiveFood(taken);
                        GameEvents.RaisePlaySfx("pickup");
                    }
                    return;
                }

                if (interactable.CanInteract(gameObject))
                {
                    string takeLabel = targetedFood != null ? targetedFood.DisplayName : "item";
                    string extra = interactable is AssemblyStation
                        ? "  |  [Q] Tambah/Ganti Saus" + (canTakeFromHolder ? $"  |  [Klik Kanan] Ambil {takeLabel}" : "")
                        : (canTakeFromHolder ? $"  |  [Klik Kanan] Ambil {takeLabel}" : string.Empty);
                    if (canOfferFryerEasterEgg)
                        extra += "  |  [F] Masuk penggorengan (???)";
                    HandleStandardInteractable(interactable, primaryDown, primaryHeld, extra);
                    return;
                }

                // CuttingStation mid-chop: keep showing chop progress instead of falling through to pickup on E.
                if (interactable is CuttingStation busyCutting && !string.IsNullOrEmpty(busyCutting.Prompt))
                {
                    EmitPrompt($"[Tahan E] {busyCutting.Prompt}", busyCutting.Progress01);
                    return;
                }

                // Station can't perform its primary interact right now, but has an item we can take.
                if (canTakeFromHolder && targetedFood != null)
                {
                    ResetHold();
                    string takePrompt = $"[E] Ambil {targetedFood.DisplayName} ({PlayerHand.FormatFoodState(targetedFood.State)})";
                    if (canOfferFryerEasterEgg) takePrompt += "  |  [F] Masuk penggorengan (???)";
                    EmitPrompt(takePrompt, 0f);
                    if (primaryDown)
                    {
                        var taken = TakeSpecific(holder, targetedFood);
                        if (taken != null)
                        {
                            playerHand.TryGiveFood(taken);
                            GameEvents.RaisePlaySfx("pickup");
                        }
                    }
                    return;
                }

                string passivePrompt = interactable.GetPrompt(gameObject);
                if (canOfferFryerEasterEgg)
                    passivePrompt = string.IsNullOrEmpty(passivePrompt)
                        ? "[F] Masuk penggorengan (???)"
                        : $"{passivePrompt}  |  [F] Masuk penggorengan (???)";
                ResetHold();
                EmitPrompt(passivePrompt, 0f);
                return;
            }

            // 5. Plain ItemHolder without IInteractable.
            if (holder != null && holder.CanTake && holder.Items.Count > 0 && playerHand != null && !playerHand.HasItem)
            {
                ResetHold();
                var targetedFood = ResolveTargetedFood(holder, food);
                EmitPrompt($"[E] Ambil {targetedFood.DisplayName}", 0f);
                if (primaryDown || secondaryDown)
                {
                    var taken = TakeSpecific(holder, targetedFood);
                    if (taken != null)
                    {
                        playerHand.TryGiveFood(taken);
                        GameEvents.RaisePlaySfx("pickup");
                    }
                }
                return;
            }

            ResetHold();
            EmitPrompt(string.Empty, 0f);
        }

        void HandleStandardInteractable(IInteractable target, bool primaryDown, bool primaryHeld, string suffix = "")
        {
            string basePrompt = target.GetPrompt(gameObject);

            // Person 2 CuttingStation supports holding interact to keep chopping.
            if (target is CuttingStation cutting)
            {
                string prompt = string.IsNullOrEmpty(basePrompt) ? string.Empty : $"[Tahan E] {basePrompt}{suffix}";
                EmitPrompt(prompt, cutting.Progress01);
                if (primaryHeld && cutting.CanInteract(gameObject))
                {
                    cutting.Interact(gameObject);
                    GameEvents.RaisePlaySfx("chop");
                }
                return;
            }

            if (target.Mode == InteractMode.Hold && target.HoldDuration > 0.01f)
            {
                if (currentHoldTarget != target)
                {
                    currentHoldTarget = target;
                    holdTimer = 0f;
                }

                if (primaryHeld)
                {
                    holdTimer += Time.deltaTime;
                    float progress = Mathf.Clamp01(holdTimer / target.HoldDuration);
                    EmitPrompt($"[Tahan E] {basePrompt}{suffix}", progress);

                    if (holdTimer >= target.HoldDuration)
                    {
                        holdTimer = 0f;
                        currentHoldTarget = null;
                        target.Interact(gameObject);
                    }
                }
                else
                {
                    holdTimer = 0f;
                    EmitPrompt($"[Tahan E] {basePrompt}{suffix}", 0f);
                }
                return;
            }

            // Tap interaction
            ResetHold();
            string tapPrompt = string.IsNullOrEmpty(basePrompt) ? string.Empty : $"[E] {basePrompt}{suffix}";
            EmitPrompt(tapPrompt, 0f);
            if (primaryDown)
                target.Interact(gameObject);
        }

        static ItemInstance SpawnCarriedMeal(MenuRecipe recipe, SauceType sauce = SauceType.None)
        {
            GameObject visual = null;
            if (recipe.packagedItem != null && recipe.packagedItem.prefab != null)
                visual = Instantiate(recipe.packagedItem.prefab);

            if (visual == null)
            {
                visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
                visual.transform.localScale = new Vector3(0.22f, 0.11f, 0.16f);
                var r = visual.GetComponent<Renderer>();
                if (r != null) r.material.color = new Color(0.86f, 0.68f, 0.42f);
            }

            visual.name = recipe.packagedItem != null ? recipe.packagedItem.displayName : recipe.displayName;
            var inst = visual.GetComponent<ItemInstance>();
            if (inst == null) inst = visual.AddComponent<ItemInstance>();
            inst.data = recipe.packagedItem;
            inst.foodState = FoodState.Cooked;
            inst.sauce = sauce;
            inst.menuRecipeId = recipe.packagedItem != null ? recipe.packagedItem.itemId : recipe.name;
            inst.isPackaged = true;

            // Visual sauce sticker/ribbon on top of the sealed box so player can tell the sauce at a glance
            if (sauce != SauceType.None)
            {
                var sticker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                sticker.name = "SauceLabelRibbon";
                var col = sticker.GetComponent<Collider>();
                if (col != null) Destroy(col);
                sticker.transform.SetParent(visual.transform, false);

                Bounds b = new Bounds(visual.transform.position, new Vector3(0.20f, 0.10f, 0.15f));
                var rends = visual.GetComponentsInChildren<Renderer>(true);
                bool hasBounds = false;
                foreach (var r in rends)
                {
                    if (r == null || r.gameObject == sticker) continue;
                    if (!hasBounds) { b = r.bounds; hasBounds = true; }
                    else b.Encapsulate(r.bounds);
                }
                Vector3 localTop = visual.transform.InverseTransformPoint(new Vector3(b.center.x, b.max.y + 0.004f, b.center.z));
                Vector3 invScale = visual.transform.lossyScale;
                float sx = Mathf.Abs(invScale.x) > 0.001f ? (b.size.x * 0.82f) / invScale.x : 0.16f;
                float sy = Mathf.Abs(invScale.y) > 0.001f ? 0.008f / invScale.y : 0.008f;
                float sz = Mathf.Abs(invScale.z) > 0.001f ? (b.size.z * 0.34f) / invScale.z : 0.05f;
                sticker.transform.localPosition = localTop;
                sticker.transform.localScale = new Vector3(sx, sy, sz);

                var sr = sticker.GetComponent<Renderer>();
                if (sr != null)
                {
                    var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    var mat = new Material(shader);
                    Color sc = SauceUtility.GetStickerColor(sauce);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", sc);
                    else mat.color = sc;
                    sr.sharedMaterial = mat;
                }
            }

            return inst;
        }

        void ResetHold()
        {
            currentHoldTarget = null;
            holdTimer = 0f;
        }

        /// <summary>
        /// [G] take-all from a cutting board or open fridge: every raw/cut chicken piece that fits in the
        /// hand's FIFO stack. Cookers and the takeout box are skipped (food there is being cooked or packed).
        /// Sets carryHint so whatever prompt this target shows also lists [G]. Returns true if G was used.
        /// </summary>
        bool HandleCarryAll(ItemHolder holder)
        {
            if (playerHand == null || holder == null || !holder.CanTake) return false;
            if (holder is AssemblyStation) return false;
            bool fromCooker = holder is Cooker;   // fryer/pan: only finished (cooked) pieces, basket must be up (CanTake)
            // Holding food the holder accepts: G means "put all" (handled where E places food).
            if (playerHand.HeldFood != null && holder.Accepts(playerHand.HeldFood)) return false;

            int room = playerHand.HasItem ? PlayerHand.MaxCarry - playerHand.CarryCount : PlayerHand.MaxCarry;
            int group = playerHand.HeldFood != null ? PlayerHand.StackGroup(playerHand.HeldFood) : -1;
            var takeable = new List<FoodItem>();
            foreach (var it in holder.Items)
            {
                if (takeable.Count >= room) break;
                int g = PlayerHand.StackGroup(it);
                if (g < 0) continue;
                if (fromCooker && g != 1) continue;          // still cooking: leave it in
                if (group < 0) group = g;                    // first piece decides: raw and cooked never mix
                if (g != group) continue;
                if (holder is CuttingStation && it.IsWhole) continue;   // a whole chicken on the board is for chopping
                takeable.Add(it);
            }
            if (takeable.Count == 0 || (playerHand.HasItem && !playerHand.CanStack(takeable[0]))) return false;
            if (!playerHand.HasItem && takeable.Count < 2) return false;   // one piece: plain E is enough

            carryHint = $"[G] Ambil semua ({takeable.Count})";
            if (!carryAllDown) return false;

            int taken = 0;
            foreach (var it in takeable)
                if (playerHand.TryStackFood(it)) taken++;
            if (taken > 0)
            {
                GameEvents.RaisePlaySfx("pickup");
                EmitPrompt($"Bawa {playerHand.CarryCount} potong ayam{(group == 1 ? " matang" : "")}", 0f);
            }
            return taken > 0;
        }

        void EmitPrompt(string prompt, float progress01)
        {
            if (!string.IsNullOrEmpty(carryHint))
                prompt = string.IsNullOrEmpty(prompt) ? carryHint : $"{prompt}  |  {carryHint}";
            if (prompt == lastPrompt && Mathf.Abs(progress01 - lastProgress) < 0.005f) return;
            lastPrompt = prompt;
            lastProgress = progress01;
            GameEvents.RaiseInteractPromptChanged(prompt, progress01);
        }
    }
}
