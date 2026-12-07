using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace FoodTruckHustle
{
    /// <summary>
    /// Guided first shift: walks a new player through ordering stock, unpacking, the fridge, cutting, frying,
    /// washing hands, packing, opening the shop and serving the first customer.
    ///
    /// It only reads existing game state and events (no other system depends on it), runs while the game is in
    /// Prep or Open, and is remembered in PlayerPrefs once finished or skipped.
    /// Keys: [Enter] skip the current step, [F1] skip the whole tutorial (or replay it once finished).
    /// Spawned automatically by <see cref="TutorialBootstrap"/>; it never needs to be placed in a scene.
    /// </summary>
    public class TutorialManager : MonoBehaviour
    {
        const string DoneKey = "FoodTruckHustle.TutorialDone";
        const float CheckInterval = 0.2f;   // how often step conditions are polled
        const float RefreshInterval = 0.5f; // how often the scene is re-scanned for spawned boxes and food

        [Tooltip("Pixel font for the toast. Empty = Unity's built-in font.")]
        [SerializeField] Font font;
        [SerializeField] Material arrowMaterial;
        [SerializeField] float welcomeAutoAdvanceSeconds = 8f;
        [SerializeField] float finishCloseSeconds = 6f;

        public static bool IsCompleted
        {
            get => PlayerPrefs.GetInt(DoneKey, 0) == 1;
            private set { PlayerPrefs.SetInt(DoneKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Forget that the tutorial was finished, so it runs again from step 0 at the next Prep phase.</summary>
        public static void ResetProgress()
        {
            IsCompleted = false;
            var active = FindAnyObjectByType<TutorialManager>();
            if (active != null)
            {
                active.running = false;
                active.index = -1;
                active.Hide();
            }
        }

        /// <summary>
        /// Called after Restart Day has cleared the kitchen. An unfinished tutorial starts again from
        /// step 1, because the steps it already counted (buying, cutting, cooking) were wiped.
        /// </summary>
        public static void RestartForRetriedDay()
        {
            if (IsCompleted) return;
            var active = FindAnyObjectByType<TutorialManager>();
            if (active == null || !active.running) return;
            if (IsGameplayState()) active.Begin();
            else { active.running = false; active.index = -1; active.Hide(); }
        }

        readonly List<TutorialStep> steps = new List<TutorialStep>();
        TutorialPanel panel;
        TutorialArrow arrow;
        int index = -1;
        float stepElapsed, nextCheck, nextRefresh;   // stepElapsed only counts time spent in Prep/Open
        bool running;

        // Scene lookups, refreshed every RefreshInterval because boxes and food are spawned during play.
        Transform player;
        Vector3 playerStart;
        PlayerHand hand;
        SupplierUIController phone;
        POSCounterInteractable posCounter;
        FridgeStorage fridge;
        CuttingStation board;
        FryerStation[] fryers = new FryerStation[0];
        StoveStation[] stoves = new StoveStation[0];
        SinkStation sink;
        TrashBinInteractable trash;
        AssemblyStation packing;
        ServingWindowInteractable servingWindow;
        KitchenOpenings openings;
        SupplyBoxInteractable[] boxes = new SupplyBoxInteractable[0];
        FoodItem[] food = new FoodItem[0];

        // Event flags and counters captured when a step starts.
        int boxCountAtBegin;
        bool mealPacked, orderServed;

        void Awake()
        {
            panel = TutorialPanel.Create(transform, font);
            arrow = TutorialArrow.Create(transform, arrowMaterial);
            BuildSteps();
        }

        void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleStateChanged;
            GameEvents.FoodPrepared += HandleFoodPrepared;
            GameEvents.OnOrderCompleted += HandleOrderCompleted;
        }

        void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleStateChanged;
            GameEvents.FoodPrepared -= HandleFoodPrepared;
            GameEvents.OnOrderCompleted -= HandleOrderCompleted;
        }

        void Start()
        {
            if (GameManager.Instance != null) HandleStateChanged(GameManager.Instance.CurrentState);
            else Hide();
        }

        void HandleFoodPrepared(ItemData _, FoodState __) => mealPacked = true;
        void HandleOrderCompleted(OrderEventData _) => orderServed = true;

        void HandleStateChanged(GameState state)
        {
            bool playing = state == GameState.Prep || state == GameState.Open;
            if (!playing) { Hide(); return; }
            if (IsCompleted) return;
            if (!running) Begin();
            else ShowCurrent();
        }

        void Begin()
        {
            running = true;
            RefreshScene();
            playerStart = player != null ? player.position : Vector3.zero;
            boxCountAtBegin = boxes.Length;   // so a box bought before the "order" step still counts
            mealPacked = orderServed = false;
            GoTo(0);
        }

        void Update()
        {
            HandleKeys();
            if (!running || !IsGameplayState()) return;
            stepElapsed += Time.unscaledDeltaTime;
            panel.SetCovered(phone != null && phone.IsOpen);

            if (Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + RefreshInterval;
                RefreshScene();
                arrow.SetTarget(steps[index].Target?.Invoke());
            }
            if (Time.unscaledTime >= nextCheck)
            {
                nextCheck = Time.unscaledTime + CheckInterval;
                if (steps[index].IsDone()) Advance();
            }
        }

        void HandleKeys()
        {
            var kb = Keyboard.current;
            if (kb == null || !IsGameplayState()) return;

            if (kb.f1Key.wasPressedThisFrame)
            {
                if (running) Finish();
                else { ResetProgress(); Begin(); }
            }
            else if (running && !UiHasFocus() && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
            {
                Advance();
            }
        }

        // Enter also submits a focused uGUI button (e.g. buying on the phone); don't skip a step then.
        // Only treat EventSystem selection as active when that UI object is still visible in the hierarchy.
        bool UiHasFocus() =>
            (phone != null && phone.IsOpen) ||
            (EventSystem.current != null
                && EventSystem.current.currentSelectedGameObject != null
                && EventSystem.current.currentSelectedGameObject.activeInHierarchy);

        void Advance()
        {
            if (index + 1 >= steps.Count) Finish();
            else GoTo(index + 1);
        }

        void GoTo(int next)
        {
            // Skip steps that do not apply right now (e.g. hands are already clean).
            while (next < steps.Count && steps[next].SkipIf != null && steps[next].SkipIf()) next++;
            if (next >= steps.Count) { Finish(); return; }

            index = next;
            stepElapsed = 0f;
            steps[index].OnEnter?.Invoke();
            nextCheck = Time.unscaledTime + CheckInterval;
            ShowCurrent();
            GameEvents.RaisePlaySfx("click");
        }

        void ShowCurrent()
        {
            var step = steps[index];
            panel.Show(step.Title, step.Body, index + 1, steps.Count);
            arrow.SetTarget(step.Target?.Invoke());
        }

        void Finish()
        {
            running = false;
            IsCompleted = true;
            Hide();
        }

        void Hide()
        {
            panel.Hide();
            arrow.SetTarget(null);
        }

        static bool IsGameplayState()
        {
            var gm = GameManager.Instance;
            return gm != null && (gm.CurrentState == GameState.Prep || gm.CurrentState == GameState.Open);
        }

        float StepElapsed => stepElapsed;

        // ------------------------------------------------------------------ scene lookups

        void RefreshScene()
        {
            if (player == null)
            {
                var controller = FindAnyObjectByType<PlayerFPSController>();
                if (controller != null) player = controller.transform;
            }
            if (hand == null) hand = FindAnyObjectByType<PlayerHand>();
            if (phone == null) phone = FindAnyObjectByType<SupplierUIController>();
            if (posCounter == null) posCounter = FindAnyObjectByType<POSCounterInteractable>();
            if (fridge == null) fridge = FindAnyObjectByType<FridgeStorage>();
            if (board == null) board = FindAnyObjectByType<CuttingStation>();
            if (fryers.Length == 0) fryers = FindObjectsByType<FryerStation>();
            if (stoves.Length == 0) stoves = FindObjectsByType<StoveStation>();
            if (sink == null) sink = FindAnyObjectByType<SinkStation>();
            if (trash == null) trash = FindAnyObjectByType<TrashBinInteractable>();
            if (packing == null) packing = FindAnyObjectByType<AssemblyStation>();
            if (servingWindow == null) servingWindow = FindAnyObjectByType<ServingWindowInteractable>();
            if (openings == null) openings = FindAnyObjectByType<KitchenOpenings>();
            boxes = FindObjectsByType<SupplyBoxInteractable>();
            food = FindObjectsByType<FoodItem>();
        }

        static Transform Of(Component c) => c != null ? c.transform : null;

        // '??' skips Unity's destroyed-object check, so pick the first live object explicitly.
        static Transform FirstAlive(Transform a, Transform b) => a != null ? a : b;

        bool AnyFood(System.Func<FoodItem, bool> predicate) => food.Any(f => f != null && predicate(f));
        static bool IsPiece(FoodItem f) => f.State == FoodState.Cut || f.State == FoodState.Floured ||
                                           f.State == FoodState.Cooked || f.State == FoodState.Burnt;
        bool AnyFryerDown => fryers.Any(f => f != null && f.IsDown);
        bool AnyStoveHeatingWithFood => stoves.Any(s => s != null && s.IsHeating && s.Items.Count > 0);
        bool HoldingPackagedMeal => hand != null && hand.HeldItem != null && hand.HeldItem.isPackaged;
        Transform SealedBox => Of(boxes.FirstOrDefault(b => b != null && !b.IsUnpacked));
        Transform StockedBox => Of(boxes.FirstOrDefault(b => b != null && b.IsUnpacked && !b.IsEmpty));
        Transform FryerWithFood => FirstAlive(Of(fryers.FirstOrDefault(f => f != null && f.Items.Count > 0)),
                                              Of(fryers.FirstOrDefault(f => f != null)));
        Transform ActiveCookerTarget => FirstAlive(
            Of(fryers.FirstOrDefault(f => f != null && f.Items.Count > 0)),
            FirstAlive(Of(stoves.FirstOrDefault(s => s != null && s.Items.Count > 0)),
                       Of(fryers.FirstOrDefault(f => f != null))));

        // ------------------------------------------------------------------ the steps

        // Short, Minecraft-hint style text: one action per step, keys named plainly.
        void BuildSteps()
        {
            steps.Add(new TutorialStep(
                "Gerak",
                "Tekan W A S D untuk jalan. Gerakkan mouse untuk melihat.",
                isDone: () => StepElapsed >= welcomeAutoAdvanceSeconds ||
                              (player != null && Vector3.Distance(player.position, playerStart) > 1f)));

            steps.Add(new TutorialStep(
                "Pesan bahan",
                "Tekan Tab untuk buka HP (atau E di kasir). Beli Kardus Kecil (isi 2 ayam utuh).",
                isDone: () => boxes.Length > boxCountAtBegin || boxes.Any(b => b != null && b.IsUnpacked),
                target: () => Of(posCounter)));

            steps.Add(new TutorialStep(
                "Bongkar kardus",
                "Tutup HP (Tab). Tahan E di kardus sampai terbuka.",
                isDone: () => boxes.Any(b => b != null && b.IsUnpacked),
                target: () => SealedBox));

            steps.Add(new TutorialStep(
                "Ambil ayam",
                "Tekan E di kardus untuk ambil 1 ayam utuh.",
                isDone: () => (hand != null && hand.HeldFood != null) || AnyFood(f => f.Holder != null && f.IsWhole) || AnyFood(IsPiece) || mealPacked,
                target: () => StockedBox));

            steps.Add(new TutorialStep(
                "Simpan di kulkas",
                "Ayam mentah basi setelah 90 detik di luar kulkas. Buka kulkas (E), lalu taruh ayamnya (E).",
                isDone: () => (fridge != null && fridge.Items.Count > 0) || BoardHasFood || AnyFood(IsPiece) || mealPacked,
                target: () => Of(fridge)));

            steps.Add(new TutorialStep(
                "Ke talenan",
                "Ambil ayam dari kulkas (E), lalu taruh di talenan (E).",
                isDone: () => BoardHasFood || AnyFood(IsPiece) || mealPacked,
                target: () => (hand != null && hand.HeldFood != null)
                    ? Of(board)
                    : (fridge != null && fridge.Items.Count > 0 ? Of(fridge) : FirstAlive(StockedBox, Of(board)))));

            steps.Add(new TutorialStep(
                "Potong ayam",
                "Tahan E di talenan sampai ayam terpotong jadi beberapa bagian.",
                isDone: () => AnyFood(IsPiece) || mealPacked,
                target: () => Of(board)));

            steps.Add(new TutorialStep(
                "Goreng",
                "Ambil 2 drumstick/sayap dari talenan, taruh di fryer, lalu tekan E untuk mencelup. (Boneless di panci)",
                isDone: () => AnyFryerDown || AnyStoveHeatingWithFood || AnyFood(f => f.State == FoodState.Cooked || f.State == FoodState.Burnt) || mealPacked,
                target: () => (hand != null && hand.HeldFood != null) || fryers.Any(f => f != null && f.Items.Count > 0) || stoves.Any(s => s != null && s.Items.Count > 0)
                    ? ActiveCookerTarget
                    : FirstAlive(BoardHasFood ? Of(board) : null, ActiveCookerTarget)));

            steps.Add(new TutorialStep(
                "Angkat",
                "Tunggu bar masak penuh (keemasan), lalu tekan E untuk angkat. Jangan sampai gosong!",
                isDone: () => (!AnyFryerDown && !AnyStoveHeatingWithFood && AnyFood(f => f.State == FoodState.Cooked || f.State == FoodState.Burnt)) || mealPacked,
                target: () => ActiveCookerTarget));

            // Only shown when something burnt: burnt food cannot be packed, so without this the player gets stuck.
            steps.Add(new TutorialStep(
                "Gosong!",
                "Ayam gosong tidak bisa dijual. Buang ke tempat sampah (E), lalu goreng potongan lain sampai keemasan.",
                isDone: () => !AnyFood(f => f.State == FoodState.Burnt) && !AnyFryerDown && (AnyFood(f => f.State == FoodState.Cooked) || mealPacked),
                target: () => AnyFood(f => f.State == FoodState.Burnt) ? Of(trash) : ActiveCookerTarget,
                skipIf: () => !AnyFood(f => f.State == FoodState.Burnt)));

            steps.Add(new TutorialStep(
                "Cuci tangan",
                "Tangan kotor habis pegang ayam mentah. Tekan E di wastafel.",
                isDone: () => !HandHygiene.Dirty,
                target: () => Of(sink),
                skipIf: () => !HandHygiene.Dirty));

            steps.Add(new TutorialStep(
                "Kemas",
                "Taruh 2 ayam matang sejenis (mis. 2 drumstick/sayap) ke kotak takeout, tekan [Q] untuk saus, lalu E untuk tutup.",
                isDone: () => mealPacked || (packing != null && packing.Packed != null) || HoldingPackagedMeal,
                target: () => Of(packing),
                onEnter: () => mealPacked = false));

            steps.Add(new TutorialStep(
                "Buka toko",
                "Tekan E di loket / rolling shutter untuk buka toko. Jam mulai jalan setelah toko buka.",
                isDone: () => GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Open,
                target: () => FirstAlive(Of(servingWindow), Of(openings))));

            steps.Add(new TutorialStep(
                "Layani pelanggan",
                "Cek pesanan di atas layar. Bawa kemasan yang cocok ke loket, lalu tekan E.",
                isDone: () => orderServed,
                target: () => Of(servingWindow),
                onEnter: () => orderServed = false));

            steps.Add(new TutorialStep(
                "Tutorial selesai!",
                "Layani pelanggan sampai jam 17:00. Tekan F1 kapan saja untuk mengulang tutorial.",
                isDone: () => StepElapsed >= finishCloseSeconds));
        }

        bool BoardHasFood => board != null && board.Items.Count > 0;
    }
}
