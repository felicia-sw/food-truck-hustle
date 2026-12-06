using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace FoodTruckHustle
{
    [Flags]
    public enum DayFailReason
    {
        None = 0,
        TooManyFailedOrders = 1 << 0,
        NegativeMargin = 1 << 1,
        LowHygiene = 1 << 2
    }

    [Serializable]
    public struct DailyRecapData
    {
        public int dayNumber;
        public int totalRevenue;
        public int totalExpenses;
        public int totalTips;
        public int netProfit;
        public int currentBalance;
        public int customersServed;
        public int customersLost;
        public float finalHygiene;
        public string hygieneGrade;
        public bool dayFailed;
        public DayFailReason failReasons;
    }

    /// <summary>
    /// Top-level game state machine (MainMenu -> Prep -> Open -> DayEnd / DayFailed, plus Paused).
    /// Coordinates KitchenOpenings, DayNightCycle, EconomyManager, HygieneManager, and UI.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        static GameSaveData pendingRunSnapshot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            HasPendingDistrict = false;
            PendingIsNewGame = false;
            ReturnGameplayScene = "Test_FullGame";
            pendingRunSnapshot = null;
        }

        public static bool HasPendingDistrict { get; private set; }
        public static DistrictOption PendingDistrict { get; private set; }
        public static bool PendingIsNewGame { get; private set; }
        public static string ReturnGameplayScene { get; private set; } = "Test_FullGame";
        public static int PendingDisplayDay => pendingRunSnapshot != null ? pendingRunSnapshot.currentDay + 1 : 1;
        public static int PendingDisplayBalance => pendingRunSnapshot != null ? pendingRunSnapshot.balance : 200;
        public static string PendingLastDistrictId => pendingRunSnapshot != null ? pendingRunSnapshot.activeDistrictId : string.Empty;

        public static void OpenMapSelect(bool isNewGame, string returnScene = null)
        {
            PendingIsNewGame = isNewGame;
            if (isNewGame)
            {
                pendingRunSnapshot = null;
            }
            else if (Instance != null)
            {
                pendingRunSnapshot = SaveSystem.CaptureCurrentState();
                SaveSystem.Save(pendingRunSnapshot);
            }

            ReturnGameplayScene = string.IsNullOrEmpty(returnScene)
                ? SceneManager.GetActiveScene().name
                : returnScene;
            if (string.IsNullOrEmpty(ReturnGameplayScene) || ReturnGameplayScene == "MapSelect")
                ReturnGameplayScene = "Test_FullGame";

            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("MapSelect");
        }

        public static void ReturnFromMapSelect(DistrictOption district)
        {
            PendingDistrict = district;
            HasPendingDistrict = true;
            Time.timeScale = 1f;
            string target = string.IsNullOrEmpty(ReturnGameplayScene) ? "Test_FullGame" : ReturnGameplayScene;
            SceneManager.LoadScene(target);
        }

        [Header("Startup")]
        [SerializeField] GameState initialState = GameState.MainMenu;
        [SerializeField] bool lockCursorDuringPlay = true;

        [Header("Day Fail Conditions (Storytelling)")]
        [SerializeField] bool enableDayFailState = true;
        [Tooltip("Gagal jika jumlah pesanan gagal lebih banyak daripada pesanan berhasil.")]
        [SerializeField] bool failWhenMoreOrdersFailed = true;
        [Tooltip("Gagal jika margin / laba bersih hari ini rugi (netProfit < 0).")]
        [SerializeField] bool failWhenMarginNegative = true;
        [Tooltip("Gagal jika skor hygiene akhir hari berada di bawah batas ini.")]
        [SerializeField, Range(0f, 100f)] float minHygieneToPass = 50f;
        [Tooltip("Jika aktif, ketiga syarat harus terpenuhi sekaligus. Jika nonaktif, salah satu saja sudah memicu state gagal.")]
        [SerializeField] bool requireAllFailConditions = false;

        [Header("Optional Scene References (auto-found if null)")]
        [SerializeField] KitchenOpenings kitchenOpenings;
        [SerializeField] DayNightCycle dayNightCycle;
        [SerializeField] InputActionReference pauseAction;

        public GameState CurrentState { get; private set; }
        public int CurrentDay { get; private set; } = 1;
        public DistrictOption ActiveDistrict { get; private set; } = DistrictOption.DefaultDistricts[0];
        public int CustomersServedToday { get; private set; }
        public int CustomersLostToday { get; private set; }
        public DailyRecapData LastRecap { get; private set; }

        GameState stateBeforePause = GameState.Prep;
        GameSaveData dayStartSnapshot;
        int paidRentToday;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        void OnEnable()
        {
            GameEvents.OnTimeOfDayChanged += HandleTimeOfDayChanged;
            GameEvents.OnOrderCompleted += HandleOrderCompleted;
            GameEvents.OnOrderFailed += HandleOrderFailed;
            if (pauseAction != null && pauseAction.action != null)
            {
                pauseAction.action.performed += HandlePausePerformed;
                pauseAction.action.Enable();
            }
        }

        void OnDisable()
        {
            GameEvents.OnTimeOfDayChanged -= HandleTimeOfDayChanged;
            GameEvents.OnOrderCompleted -= HandleOrderCompleted;
            GameEvents.OnOrderFailed -= HandleOrderFailed;
            if (pauseAction != null && pauseAction.action != null)
                pauseAction.action.performed -= HandlePausePerformed;
        }

        void Start()
        {
            if (kitchenOpenings == null) kitchenOpenings = FindAnyObjectByType<KitchenOpenings>();
            if (dayNightCycle == null) dayNightCycle = FindAnyObjectByType<DayNightCycle>();

            if (HasPendingDistrict)
            {
                HasPendingDistrict = false;
                var chosen = PendingDistrict;
                bool isNewGame = PendingIsNewGame;
                PendingIsNewGame = false;

                if (isNewGame)
                {
                    pendingRunSnapshot = null;
                    CurrentDay = 1;
                    EconomyManager.Instance?.ResetWallet();
                    HygieneManager.Instance?.ResetFull();
                }
                else if (pendingRunSnapshot != null)
                {
                    var snap = pendingRunSnapshot;
                    pendingRunSnapshot = null;
                    CurrentDay = snap.currentDay + 1;
                    EconomyManager.Instance?.SetBalance(snap.balance);
                    HygieneManager.Instance?.RestoreForNextDay(snap.hygieneScore, snap.isTruckClean);
                    var upg = FindAnyObjectByType<UpgradeSystemController>();
                    upg?.RestoreUpgrades(snap.isTruckClean, snap.hasSpeedBoots, snap.hasExtendedReach);
                    SaveSystem.RestoreFridgeContents(snap.fridgeItems);
                }
                else
                {
                    CurrentDay++;
                    HygieneManager.Instance?.ResetForNewDay();
                }

                ActiveDistrict = chosen;
                OrderManager.Instance?.SetActiveDistrict(chosen);
                StartPrepPhase();

                paidRentToday = 0;
                if (chosen.rentCost > 0 && EconomyManager.Instance != null && EconomyManager.Instance.TrySpendMoney(chosen.rentCost))
                    paidRentToday = chosen.rentCost;

                CaptureDayStartCheckpoint(saveToDisk: true);

                string rentToast = chosen.rentCost > 0 ? $" (Sewa -${chosen.rentCost})" : " (Sewa Gratis)";
                KitchenFeedback.Say($"Hari {CurrentDay} di {chosen.displayName}{rentToast} • Populer: {chosen.popularMenuLabel}");
                return;
            }

            SetState(initialState, force: true);
        }

        void Update()
        {
            // Fallback ESC listener when InputActionReference isn't bound (e.g. Test_NPC sandbox)
            if (pauseAction == null && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                TogglePause();

            // Per AGENTS.md: opening the serving shutter during Prep automatically transitions to Open
            if (CurrentState == GameState.Prep && kitchenOpenings != null && kitchenOpenings.IsOpenForBusiness)
                StartOpenPhase();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void HandlePausePerformed(InputAction.CallbackContext _) => TogglePause();

        void HandleTimeOfDayChanged(float t01, string _)
        {
            if (CurrentState == GameState.Open && t01 >= 1f)
                EndDay();
        }

        void HandleOrderCompleted(OrderEventData _) => CustomersServedToday++;
        void HandleOrderFailed(OrderEventData _) => CustomersLostToday++;

        public void StartNewGame()
        {
            pendingRunSnapshot = null;
            paidRentToday = 0;
            CurrentDay = 1;
            EconomyManager.Instance?.ResetWallet();
            HygieneManager.Instance?.ResetFull();
            StartPrepPhase();
            CaptureDayStartCheckpoint(saveToDisk: true);
        }

        public bool LoadSavedGame()
        {
            if (!SaveSystem.Load(out var save)) return false;

            pendingRunSnapshot = null;
            paidRentToday = 0;
            CurrentDay = Mathf.Max(1, save.currentDay);
            ActiveDistrict = SaveSystem.FindDistrictById(save.activeDistrictId);
            OrderManager.Instance?.SetActiveDistrict(ActiveDistrict);

            ClearKitchenForRetry(preserveFridge: false);

            EconomyManager.Instance?.SetBalance(save.balance);
            HygieneManager.Instance?.RestoreForNextDay(save.hygieneScore, save.isTruckClean, dailyRecovery: 0f);

            var upg = FindAnyObjectByType<UpgradeSystemController>();
            upg?.RestoreUpgrades(save.isTruckClean, save.hasSpeedBoots, save.hasExtendedReach);
            SaveSystem.RestoreFridgeContents(save.fridgeItems);

            StartPrepPhase();
            CaptureDayStartCheckpoint(saveToDisk: false);
            GameEvents.RaisePlaySfx("save");
            KitchenFeedback.Say($"Progres dimuat: Hari {CurrentDay} di {ActiveDistrict.displayName} (${save.balance})");
            return true;
        }

        void CaptureDayStartCheckpoint(bool saveToDisk)
        {
            dayStartSnapshot = SaveSystem.CaptureCurrentState();
            if (saveToDisk)
                SaveSystem.Save(dayStartSnapshot);
        }

        public void StartPrepPhase()
        {
            CustomersServedToday = 0;
            CustomersLostToday = 0;
            EconomyManager.Instance?.ResetDailyStats();

            if (kitchenOpenings != null && kitchenOpenings.IsOpenForBusiness)
                kitchenOpenings.CloseForBusiness();

            if (dayNightCycle != null)
            {
                dayNightCycle.Running = false;
                dayNightCycle.SetTime(0f);
            }

            SetState(GameState.Prep);
        }

        public void StartOpenPhase()
        {
            if (CurrentState == GameState.Open) return;

            if (kitchenOpenings != null && !kitchenOpenings.IsOpenForBusiness)
                kitchenOpenings.OpenForBusiness();

            if (dayNightCycle != null)
                dayNightCycle.Restart();

            GameEvents.RaisePlaySfx("open");
            SetState(GameState.Open);
        }

        public void EndDay()
        {
            if (CurrentState == GameState.DayEnd || CurrentState == GameState.DayFailed) return;

            if (kitchenOpenings != null && kitchenOpenings.IsOpenForBusiness)
                kitchenOpenings.CloseForBusiness();

            if (dayNightCycle != null)
                dayNightCycle.Running = false;

            var econ = EconomyManager.Instance;
            var hyg = HygieneManager.Instance;

            var recap = new DailyRecapData
            {
                dayNumber = CurrentDay,
                totalRevenue = econ != null ? econ.DailyIncome : 0,
                totalExpenses = econ != null ? econ.DailyExpenses : 0,
                totalTips = econ != null ? econ.DailyTips : 0,
                netProfit = econ != null ? econ.DailyNetProfit : 0,
                currentBalance = econ != null ? econ.Balance : 0,
                customersServed = CustomersServedToday,
                customersLost = CustomersLostToday,
                finalHygiene = hyg != null ? hyg.HygieneScore : 100f,
                hygieneGrade = hyg != null ? hyg.GetGrade() : "A"
            };

            recap.failReasons = EvaluateDayFail(recap);
            recap.dayFailed = enableDayFailState && recap.failReasons != DayFailReason.None;
            LastRecap = recap;

            if (recap.dayFailed)
            {
                GameEvents.RaisePlaySfx("fail");
                SetState(GameState.DayFailed);
            }
            else
            {
                var nextDaySave = SaveSystem.CaptureCurrentState(dayOverride: CurrentDay + 1);
                nextDaySave.hygieneScore = Mathf.Clamp(nextDaySave.hygieneScore + 20f, 0f, 100f);
                SaveSystem.Save(nextDaySave);
                GameEvents.RaisePlaySfx("day_end");
                SetState(GameState.DayEnd);
            }
        }

        public DayFailReason EvaluateDayFail(DailyRecapData recap)
        {
            DayFailReason triggered = DayFailReason.None;
            DayFailReason enabledMask = DayFailReason.None;

            if (failWhenMoreOrdersFailed)
            {
                enabledMask |= DayFailReason.TooManyFailedOrders;
                if (recap.customersLost > recap.customersServed)
                    triggered |= DayFailReason.TooManyFailedOrders;
            }

            if (failWhenMarginNegative)
            {
                enabledMask |= DayFailReason.NegativeMargin;
                if (recap.netProfit < 0)
                    triggered |= DayFailReason.NegativeMargin;
            }

            if (minHygieneToPass > 0f)
            {
                enabledMask |= DayFailReason.LowHygiene;
                if (recap.finalHygiene < minHygieneToPass)
                    triggered |= DayFailReason.LowHygiene;
            }

            if (requireAllFailConditions)
                return (enabledMask != DayFailReason.None && triggered == enabledMask) ? triggered : DayFailReason.None;

            return triggered;
        }

        [ContextMenu("Test Trigger Day Fail (Storytelling)")]
        void DebugTriggerDayFail()
        {
            TriggerDayFailForTesting(DayFailReason.TooManyFailedOrders | DayFailReason.NegativeMargin | DayFailReason.LowHygiene);
        }

        public void TriggerDayFailForTesting(DayFailReason simulatedReasons)
        {
            if (kitchenOpenings != null && kitchenOpenings.IsOpenForBusiness)
                kitchenOpenings.CloseForBusiness();
            if (dayNightCycle != null)
                dayNightCycle.Running = false;

            var econ = EconomyManager.Instance;
            var hyg = HygieneManager.Instance;

            LastRecap = new DailyRecapData
            {
                dayNumber = CurrentDay,
                totalRevenue = econ != null ? econ.DailyIncome : 15,
                totalExpenses = econ != null ? Mathf.Max(econ.DailyExpenses, 42) : 42,
                totalTips = econ != null ? econ.DailyTips : 0,
                netProfit = (simulatedReasons & DayFailReason.NegativeMargin) != 0 ? -27 : (econ != null ? econ.DailyNetProfit : 0),
                currentBalance = econ != null ? econ.Balance : 173,
                customersServed = (simulatedReasons & DayFailReason.TooManyFailedOrders) != 0 ? 1 : CustomersServedToday,
                customersLost = (simulatedReasons & DayFailReason.TooManyFailedOrders) != 0 ? 4 : CustomersLostToday,
                finalHygiene = (simulatedReasons & DayFailReason.LowHygiene) != 0 ? 32f : (hyg != null ? hyg.HygieneScore : 100f),
                hygieneGrade = (simulatedReasons & DayFailReason.LowHygiene) != 0 ? "D" : (hyg != null ? hyg.GetGrade() : "A"),
                dayFailed = true,
                failReasons = simulatedReasons
            };

            GameEvents.RaisePlaySfx("fail");
            SetState(GameState.DayFailed);
        }

        public void StartNextDay()
        {
            SelectDistrictAndStartNextDay(ActiveDistrict);
        }

        public void SelectDistrictAndStartNextDay(DistrictOption district)
        {
            ActiveDistrict = district;
            OrderManager.Instance?.SetActiveDistrict(district);
            CurrentDay++;
            HygieneManager.Instance?.ResetForNewDay();
            ResetKitchenForNewDay();
            StartPrepPhase();

            paidRentToday = 0;
            if (district.rentCost > 0 && EconomyManager.Instance != null && EconomyManager.Instance.TrySpendMoney(district.rentCost))
                paidRentToday = district.rentCost;

            CaptureDayStartCheckpoint(saveToDisk: true);

            string rentToast = district.rentCost > 0 ? $" (Sewa -${district.rentCost})" : " (Sewa Gratis)";
            KitchenFeedback.Say($"Hari {CurrentDay} di {district.displayName}{rentToast} • Populer: {district.popularMenuLabel}");
        }

        void ResetKitchenForNewDay()
        {
            HandHygiene.Wash();

            foreach (var fryer in FindObjectsByType<FryerStation>())
                if (fryer != null) fryer.ResetStation();

            foreach (var stove in FindObjectsByType<StoveStation>())
                if (stove != null) stove.ResetStation();

            // Clear burnt or spoiled leftovers while preserving fresh stock stored in the fridge
            foreach (var food in FindObjectsByType<FoodItem>())
            {
                if (food == null) continue;
                if (food.State == FoodState.Burnt || food.State == FoodState.Spoiled)
                {
                    food.Holder?.Remove(food);
                    Destroy(food.gameObject);
                }
            }

            foreach (var box in FindObjectsByType<SupplyBoxInteractable>())
            {
                if (box != null && box.IsEmpty)
                    Destroy(box.gameObject);
            }
        }

        public void RestartDay()
        {
            Time.timeScale = 1f;

            var econ = EconomyManager.Instance;
            if (econ != null)
            {
                // Revert today's income and non-rent operational expenses while keeping permanent upgrade costs & paid rent accounted for
                int nonRentExpenses = Mathf.Max(0, econ.DailyExpenses - paidRentToday);
                paidRentToday = 0;
                int restored = Mathf.Max(econ.Balance - econ.DailyIncome + nonRentExpenses, 30);
                econ.SetBalance(restored);
            }

            if (dayStartSnapshot != null)
            {
                // Clean kitchen completely and restore exact day-start fridge stock (prevents wipe AND duplication)
                ClearKitchenForRetry(preserveFridge: false);
                SaveSystem.RestoreFridgeContents(dayStartSnapshot.fridgeItems);
            }
            else
            {
                ClearKitchenForRetry(preserveFridge: true);
            }

            if (CurrentState == GameState.DayFailed)
            {
                // Reset hygiene score to 100 so retry isn't soft-locked, while preserving permanent Clean Exterior upgrade
                HygieneManager.Instance?.ResetScorePreserveTruck(100f);
            }
            else if (dayStartSnapshot != null)
            {
                HygieneManager.Instance?.ResetScorePreserveTruck(dayStartSnapshot.hygieneScore);
            }

            StartPrepPhase();
        }

        void ClearKitchenForRetry(bool preserveFridge = true)
        {
            HandHygiene.Wash();

            foreach (var fryer in FindObjectsByType<FryerStation>())
                if (fryer != null) fryer.ResetStation();

            foreach (var stove in FindObjectsByType<StoveStation>())
                if (stove != null) stove.ResetStation();

            var hand = FindAnyObjectByType<PlayerHand>();
            if (hand != null && hand.HasItem)
            {
                var heldObj = hand.HeldObject;
                hand.ClearItem();
                if (heldObj != null) Destroy(heldObj);
            }

            var assembly = FindAnyObjectByType<AssemblyStation>();
            if (assembly != null && assembly.Packed != null)
                assembly.TakePackedMeal();

            // Use DestroyAll() instead of while(TakeLast()) so closed Fridges (CanTake == false) never infinite-loop!
            var holders = FindObjectsByType<ItemHolder>();
            foreach (var holder in holders)
            {
                if (holder == null) continue;
                if (preserveFridge && holder is FridgeStorage) continue;
                holder.DestroyAll();
            }

            var looseFoods = FindObjectsByType<FoodItem>();
            foreach (var food in looseFoods)
            {
                if (food == null) continue;
                if (preserveFridge && food.Holder is FridgeStorage) continue;
                Destroy(food.gameObject);
            }

            var boxes = FindObjectsByType<SupplyBoxInteractable>();
            foreach (var box in boxes)
            {
                if (box != null && box.IsUnpacked)
                    Destroy(box.gameObject);
            }
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            if (dayNightCycle != null) dayNightCycle.Running = false;
            SetState(GameState.MainMenu);
        }

        public void TogglePause()
        {
            if (HowToPlayModalUI.IsOpenOrClosedThisFrame)
            {
                HowToPlayModalUI.HideIfOpen();
                return;
            }

            if (CurrentState == GameState.Prep || CurrentState == GameState.Open)
            {
                var supplier = SupplierUIController.Instance ?? FindAnyObjectByType<SupplierUIController>();
                if (supplier != null && supplier.IsOpen)
                {
                    supplier.SetOpen(false);
                    return;
                }

                stateBeforePause = CurrentState;
                SetState(GameState.Paused);
            }
            else if (CurrentState == GameState.Paused)
            {
                SetState(stateBeforePause);
            }
        }

        public void ResumeGame()
        {
            if (CurrentState == GameState.Paused)
                SetState(stateBeforePause);
        }

        public void SetState(GameState next, bool force = false)
        {
            if (!force && CurrentState == next) return;

            CurrentState = next;
            Time.timeScale = next == GameState.Paused ? 0f : 1f;

            bool gameplayActive = next == GameState.Prep || next == GameState.Open;
            if (lockCursorDuringPlay)
            {
                Cursor.lockState = gameplayActive ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !gameplayActive;
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            GameEvents.RaiseGameStateChanged(CurrentState);
        }
    }
}
