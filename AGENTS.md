# Food Truck Hustle — Team Architecture & Shared Contracts

Shared reference for **Person 1**, **Person 2**, and **Person 3** (plus AI coding agents) working in parallel on **Food Truck Hustle**.

- **Engine:** Unity 6 (`6000.6.10f1`, URP `17.6.0`)
- **Primary Namespace:** `FoodTruckHustle` (used across Animation API, Core contracts, Cooking, Player, NPC, Managers, and UI so all modules interoperate cleanly)
- **Theme:** Korean Fried Chicken Food Truck
- **Packages:** `com.unity.inputsystem`, `com.unity.ugui` (includes TextMeshPro), `com.unity.ai.navigation` (`NavMeshSurface` for NPC queues)

---

## 1. Standard Folder Structure

```text
Assets/FoodTruckHustle/
  Animations/         # Split .anim clips (from Animation API)
  Audio/              # SFX & ambience clips (managed by Person 3 AudioManager)
  Data/
    Items/            # ItemData ScriptableObjects (Person 2 assets + prices/icons)
    Recipes/          # MenuRecipe ScriptableObjects (Person 2)
  Materials/          # Materials (including Food/ & FX/)
  Models/             # Exported FBX & OBJ assets
  Prefabs/            # Deliverable prefabs from Person 1, 2, 3
  Scenes/
    Animation_Test.unity  # Animation API verification
    Test_Player.unity     # Person 1 isolated sandbox
    Test_Cooking.unity    # Person 2 isolated sandbox
    Test_NPC.unity        # Person 3 isolated sandbox
    MainScene.unity       # Final integrated game scene (ONLY Person 3 edits)
  Scripts/
    Core/             # Shared contracts (IInteractable, ItemData, ItemInstance, GameEvents)
    Player/           # Person 1
    Cooking/          # Person 2 (plus Safety/ & Environment/)
    NPC/              # Person 3
    Managers/         # Person 3
    UI/               # Person 3 (Supplier/Upgrade UI by Person 1)
```

---

## 2. Shared Core Contracts (`Assets/FoodTruckHustle/Scripts/Core/`)

All core types live in `namespace FoodTruckHustle`. **Do not break existing signatures** — Person 2's completed cooking/safety/environment branch compiles against these directly.

### `IInteractable.cs`
- `enum InteractMode { Tap, Hold }` *(named `InteractMode` to avoid shadowing `UnityEditor.InteractionMode`)*
- `interface IInteractable`:
  - Required: `string Prompt { get; }`, `bool CanInteract(GameObject player)`, `void Interact(GameObject player)`
  - Optional defaults (override when needed): `InteractMode Mode => InteractMode.Tap`, `float HoldDuration => 0f`, `string GetPrompt(GameObject player) => Prompt`
  - Note: Person 2's `CuttingStation.Interact(player)` performs one chop and supports repeated calls while holding the interact key.
- `interface IPlayerHand` (implemented by Person 1 on `PF_PlayerFPS`, accessed via `player.GetComponent<IPlayerHand>()`):
  - `ItemInstance HeldItem { get; }`, `bool HasItem { get; }`, `GameObject HeldObject { get; }`
  - `bool TryGiveItem(ItemInstance item)`, `ItemInstance TakeItem()`, `void ClearItem()`

### `ItemData.cs` & `ItemInstance.cs`
- `enum FoodState { Raw, Cut, Floured, Cooked, Burnt, Spoiled }`
- `enum ItemCategory { Ingredient, CookedFood, PackagedMeal, SupplyBox, Trash }`
- `class ItemData : ScriptableObject` (`Create > Food Truck Hustle > Item`):
  - `itemId`, `displayName`, `category`, `buyPrice`, `sellPrice`, `icon`, `prefab`, `needsFridge`
- `class ItemInstance : MonoBehaviour` (own file for Inspector attachment):
  - `data`, `foodState`, `menuRecipeId`, `isPackaged`, plus `isSpoiled`, `isBurnt`, `isCooked`
  - Note: Person 2 world cooking pieces use `FoodItem` (`Data`, `State`, `Holder`) inside `ItemHolder` (`TryPlace`, `TakeLast`). Person 1's hand supports moving `FoodItem`s between `ItemHolder`s and carrying `ItemInstance`s (packaged meals, supply boxes, trash).

### `GameEvents.cs` (Event Bus)
| Event | Emitter(s) | Listener(s) | Purpose |
| :--- | :--- | :--- | :--- |
| `OnGameStateChanged(GameState)` | P3 | P1, P2, P3 | Sync `MainMenu`, `Prep`, `Open`, `DayEnd`, `Paused` (lock FPS look/move when not `Prep`/`Open`). |
| `OnInteractPromptChanged(string, float)` | P1 | P3 | Crosshair prompt text & hold progress `0..1`. |
| `OnMoneyChanged(int total)` | P3 | P1, P3 | Update HUD & Supplier/Upgrade UI balance (P1 spends via `EconomyManager.TrySpendMoney(int)`). |
| `HygieneChanged(float delta)` / `OnHygieneDelta(float delta, string reason)` | P1, P2 | P3 | Auto-bridged! P2 calls `RaiseHygieneChanged(delta)`, P1 calls `RaiseHygieneDelta(delta, reason)`. P3's `HygieneManager` listens to `OnHygieneDelta`. |
| `OnHygieneChanged(float score0To100)` | P3 | P3, P2 | Broadcast clamped `0..100` hygiene score to HUD & NPC patience drain. |
| `OnTruckCleanlinessChanged(bool isClean)` | P1 | P3 | Exterior dirty vs clean upgrade; affects NPC patience & tips. |
| `TimeOfDayChanged(float t01)` / `OnTimeOfDayChanged(float t01, string clock)` | P2 | P3, P2 | Auto-bridged! P2's `DayNightCycle` emits `t01` (`0..1`), automatically formatting `"11:00"`–`"17:00"` for HUD and `DayEnd` at `t01 >= 1`. |
| `FoodPrepared(ItemData, FoodState)` | P2 | P3 | Raised by `AssemblyStation` when a takeout box is sealed. |
| `OnOrderCreated` / `OnOrderCompleted` / `OnOrderFailed(OrderEventData)` | P3 | P3 | Update active order HUD, play SFX, and track Daily Recap stats. |
| `OnPlaySfx(string sfxId)` | P1, P2, P3 | P3 | Play global SFX (`chop`, `fry`, `trash`, `cash`, `click`, etc.) via `AudioManager`. |

---

## 3. Canonical Menu, `itemId` & Balance Defaults

Aligned with Person 2's completed `Data/Items/` and `Data/Recipes/` assets (no renaming required for Person 2):

| Asset | `itemId` | Display Name | Category | `needsFridge` | Default Price |
| :--- | :--- | :--- | :--- | :---: | :--- |
| `Item_WholeChicken` | `whole_chicken` | Ayam Utuh | `Ingredient` | `true` | Buy `$12` |
| `Item_Drumstick` | `drumstick` | Drumstick | `Ingredient` | `true` | Cut result |
| `Item_Wing` | `wing` | Sayap | `Ingredient` | `true` | Cut result |
| `Item_Boneless` | `boneless` | Boneless | `Ingredient` | `true` | Cut result |
| `Item_Box_Drumstick` | `box_drumstick` | Box Drumstick | `PackagedMeal` | `false` | Sell `$15` |
| `Item_Box_Wings` | `box_wings` | Box Sayap | `PackagedMeal` | `false` | Sell `$16` |
| `Item_Box_Boneless` | `box_boneless` | Box Boneless | `PackagedMeal` | `false` | Sell `$18` |
| `Item_Box_Combo` | `box_combo` | Box Combo | `PackagedMeal` | `false` | Sell `$25` |

- **Starting Money:** `$200`
- **Day Length:** `3–4` minutes real-time (`11:00–17:00`; Person 2's `DayNightCycle` defaults to `300s`, configurable in Inspector to `180–240s`).
- **`Prep -> Open` Trigger:** Opening the serving shutter (`ENV_Shutter` / `KitchenOpenings.OpenForBusiness()`) automatically transitions `GameManager` from `Prep` to `Open`.

---

## 4. Shared Input Bindings (`Assets/InputSystem_Actions.inputactions`)

`Player` action map:
- **`Move`:** `WASD` / Arrow Keys / Left Stick
- **`Look`:** Mouse Delta (`<Pointer>/delta`) / Right Stick
- **`Interact`:** `E` / Left Mouse Button (`<Mouse>/leftButton`) / Gamepad North (raw button — `PlayerInteractor` handles both `Tap` and `Hold`)
- **`Phone`:** `Tab` / `P` (toggle Person 1 Supplier & Upgrade UI)
- **`Pause`:** `ESC` / Gamepad Start (toggle Person 3 Pause Menu)

---

## 5. Prefab Handoff Matrix & Integration Rules

| Owner | Deliverables for `MainScene.unity` | Integration Requirements |
| :--- | :--- | :--- |
| **Person 1** | `PF_PlayerFPS`, `PF_SupplierUI`, `PF_UpgradeSystem`, `PF_SupplyBox_S/M/L`, `PF_TrashBin` | Raycast calls `IInteractable` and emits `OnInteractPromptChanged`; interacts with Person 2's `ItemHolder`/`FoodItem` & attaches `ClutterItem` to boxes; buys via `EconomyManager.TrySpendMoney()`; locks camera/movement when `GameState != Prep && != Open`; emits `OnTruckCleanlinessChanged(true)` on exterior clean. |
| **Person 2** *(Complete)* | `CuttingStation`, `FryerStation`, `StoveStation`, `AssemblyStation`, `FridgeStorage`, `SinkStation`, `DayNightCycle`, `CabinLights`, `KitchenOpenings`, `Prefabs/Food/*`, `Prefabs/FX/*`, `Data/Items/*`, `Data/Recipes/*` | Already implements `IInteractable`, emits `FoodPrepared`, `HygieneChanged`, `TimeOfDayChanged`, provides `AssemblyStation.TakePackedMeal()`, `KitchenFeedback.Message`, and `HandHygiene.Dirty`. |
| **Person 3** | `PF_Customer`, `PF_ServingWindow`, `PF_GameManagers` (`GameManager`, `EconomyManager`, `HygieneManager`, `AudioManager`), `PF_MainCanvasUI`, `MainScene.unity`, Build `.exe` | Consumes `OnHygieneDelta`, `OnTimeOfDayChanged`, `OnInteractPromptChanged`, `OnTruckCleanlinessChanged`, `FoodPrepared`, `OnPlaySfx`; populates `buyPrice`/`sellPrice`/`icon`/`category` on `Data/Items/Item_*.asset`; bakes `NavMeshSurface` in `MainScene.unity`. |

### Scene Ownership Rule
- **ONLY Person 3** edits `Assets/FoodTruckHustle/Scenes/MainScene.unity`.
- Person 1 works in `Scenes/Test_Player.unity`; Person 2 works in `Scenes/Test_Cooking.unity`; Person 3 tests in `Scenes/Test_NPC.unity`.

---

## 6. Git Workflow

Follow [CONTRIBUTING.md](CONTRIBUTING.md) (never push directly to `main`, commit all `.meta` files, use Conventional Commits):
1. Merge `feature/core-contracts` → `main` (PR).
2. Merge `feature/cooking-safety-environment` → `main` (PR — already includes Person 2's cooking, safety, lighting, food assets, and particles).
3. Person 1 and Person 3 pull updated `main`, then create:
   - `feature/person1-player`
   - `feature/person3-npc-ui`
   - (If Person 2 needs small fixes later: `feature/person2-cooking` or `fix/...` from `main`).
