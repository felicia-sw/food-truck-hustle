using System;
using System.Collections.Generic;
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
        public bool graceDayApplied;
        public DayFailReason failReasons;
    }

    /// <summary>
    /// Top-level game state machine (MainMenu -> Prep -> Open -> DayEnd / DayFailed, plus Paused).
    /// Coordinates KitchenOpenings, DayNightCycle, EconomyManager, HygieneManager, and UI.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public const int InitialCapital = 600000;
        public const int VictoryTargetCash = 1500000;
        public const int MotherTreatmentGoal = VictoryTargetCash; // Backwards-compatible alias
        public const int MaxChallengeDays = 5;

        static GameSaveData pendingRunSnapshot;
        static bool pendingSnapshotHasDailyRecovery;
        static readonly Dictionary<string, CityProfitRecord> cityHistory = new Dictionary<string, CityProfitRecord>(StringComparer.OrdinalIgnoreCase);

        public static bool HasSeenPrologue { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            HasPendingDistrict = false;
            PendingIsNewGame = false;
            ReturnGameplayScene = "Test_FullGame";
            pendingRunSnapshot = null;
            pendingSnapshotHasDailyRecovery = false;
            cityHistory.Clear();
            HasSeenPrologue = false;
        }

        public static bool HasPendingDistrict { get; private set; }
        public static DistrictOption PendingDistrict { get; private set; }
        public static bool PendingIsNewGame { get; private set; }
        public static string ReturnGameplayScene { get; private set; } = "Test_FullGame";
        public static int PendingDisplayDay => pendingRunSnapshot != null ? pendingRunSnapshot.currentDay + 1 : 1;
        public static int PendingDisplayBalance => pendingRunSnapshot != null ? pendingRunSnapshot.balance : InitialCapital;
        public static string PendingLastDistrictId => pendingRunSnapshot != null ? pendingRunSnapshot.activeDistrictId : string.Empty;

        public static bool TryGetCityHistory(string cityId, out CityProfitRecord record)
        {
            if (string.IsNullOrEmpty(cityId))
            {
                record = default;
                return false;
            }
            return cityHistory.TryGetValue(cityId, out record) && record.visits > 0;
        }

        public static bool TryGetCityBestProfit(string cityId, out int profit)
        {
            if (TryGetCityHistory(cityId, out var rec))
            {
                profit = rec.bestProfit;
                return true;
            }
            profit = 0;
            return false;
        }

        public static bool IsBestProfitCity(string cityId) => false; // Discovery design: player compares history themselves

        void RecordCityShift(string cityId, int revenue, int netProfit, int servedToday)
        {
            if (string.IsNullOrEmpty(cityId)) return;
            cityHistory.TryGetValue(cityId, out var rec);
            rec.cityId = cityId;
            rec.visits++;
            rec.lastRevenue = revenue;
            rec.lastProfit = netProfit;
            rec.bestProfit = rec.visits == 1 ? netProfit : Mathf.Max(rec.bestProfit, netProfit);
            rec.totalServed += Mathf.Max(0, servedToday);

            string observedTop = GetTopOrderedMenuToday();
            if (!string.IsNullOrEmpty(observedTop))
                rec.topOrderedMenu = observedTop;

            cityHistory[cityId] = rec;
        }

        static void RestoreCityRecords(CityProfitRecord[] records)
        {
            cityHistory.Clear();
            if (records == null) return;
            foreach (var rec in records)
            {
                if (!string.IsNullOrEmpty(rec.cityId))
                {
                    var normalized = rec;
                    if (normalized.visits <= 0) normalized.visits = 1;
                    cityHistory[normalized.cityId] = normalized;
                }
            }
        }

        static void GetBestCity(out string displayName, out int bestProfit)
        {
            string bestId = null;
            bestProfit = int.MinValue;
            foreach (var kv in cityHistory)
            {
                if (kv.Value.visits > 0 && kv.Value.bestProfit > bestProfit)
                {
                    bestProfit = kv.Value.bestProfit;
                    bestId = kv.Key;
                }
            }

            if (string.IsNullOrEmpty(bestId))
            {
                displayName = Instance != null ? Instance.ActiveDistrict.displayName : "Yogyakarta";
                bestProfit = 0;
            }
            else
            {
                displayName = SaveSystem.FindDistrictById(bestId).displayName;
            }
        }

        public CityProfitRecord[] ExportCityRecords()
        {
            if (cityHistory.Count == 0) return Array.Empty<CityProfitRecord>();
            var list = new CityProfitRecord[cityHistory.Count];
            int i = 0;
            foreach (var kv in cityHistory)
                list[i++] = kv.Value;
            return list;
        }

        public static void OpenMapSelect(bool isNewGame, string returnScene = null)
        {
            PendingIsNewGame = isNewGame;
            pendingSnapshotHasDailyRecovery = false;
            if (isNewGame)
            {
                pendingRunSnapshot = null;
                cityHistory.Clear();
                StorySubtitleController.ResetStoryForNewGame();
            }
            else if (Instance != null)
            {
                pendingRunSnapshot = SaveSystem.CaptureCurrentState();
                var diskSave = SaveSystem.CaptureCurrentState(dayOverride: Instance.CurrentDay + 1);
                diskSave.hygieneScore = Mathf.Clamp(diskSave.hygieneScore + 20f, 0f, 100f);
                diskSave.needsCityPick = true;
                SaveSystem.Save(diskSave);
            }

            ReturnGameplayScene = string.IsNullOrEmpty(returnScene)
                ? SceneManager.GetActiveScene().name
                : returnScene;
            if (string.IsNullOrEmpty(ReturnGameplayScene) || ReturnGameplayScene == "MapSelect")
                ReturnGameplayScene = "Test_FullGame";

            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneFader.FadeToScene("MapSelect");
        }

        public static void OpenMapSelectFromSave(GameSaveData save, string returnScene = null)
        {
            if (save == null)
            {
                OpenMapSelect(isNewGame: true, returnScene);
                return;
            }

            PendingIsNewGame = false;
            pendingSnapshotHasDailyRecovery = true;
            RestoreCityRecords(save.cityRecords);

            // Store snapshot with currentDay - 1 so PendingDisplayDay and Start() (snap.currentDay + 1) land on save.currentDay
            pendingRunSnapshot = new GameSaveData
            {
                version = save.version,
                currentDay = Mathf.Max(0, save.currentDay - 1),
                balance = save.balance,
                hygieneScore = save.hygieneScore,
                isTruckClean = save.isTruckClean,
                hasSpeedBoots = save.hasSpeedBoots,
                hasExtendedReach = save.hasExtendedReach,
                needsCityPick = true,
                victoryReached = save.victoryReached,
                totalCustomersServed = save.totalCustomersServed,
                activeDistrictId = save.activeDistrictId,
                fridgeItems = save.fridgeItems ?? Array.Empty<SavedFridgeItem>(),
                cityRecords = save.cityRecords ?? Array.Empty<CityProfitRecord>()
            };

            ReturnGameplayScene = string.IsNullOrEmpty(returnScene)
                ? SceneManager.GetActiveScene().name
                : returnScene;
            if (string.IsNullOrEmpty(ReturnGameplayScene) || ReturnGameplayScene == "MapSelect")
                ReturnGameplayScene = "Test_FullGame";

            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneFader.FadeToScene("MapSelect");
        }

        public static void ReturnFromMapSelect(DistrictOption district)
        {
            PendingDistrict = district;
            HasPendingDistrict = true;
            Time.timeScale = 1f;
            string target = string.IsNullOrEmpty(ReturnGameplayScene) ? "Test_FullGame" : ReturnGameplayScene;
            SceneFader.FadeToScene(target);
        }

        [Header("Startup")]
        [SerializeField] GameState initialState = GameState.MainMenu;
        [SerializeField] bool lockCursorDuringPlay = true;

        [Header("Day Fail Conditions (Storytelling)")]
        [SerializeField] bool enableDayFailState = true;
        [Tooltip("Hari ke-1 aman (hanya peringatan di rekap, tidak langsung gagal).")]
        [SerializeField] bool graceDayOne = true;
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
        [Tooltip("Real seconds the truck stays open each day (11:00-17:00 on the HUD clock). 0 keeps the scene's DayNightCycle value.")]
        [SerializeField] float openPhaseSeconds = 300f;
        [SerializeField] InputActionReference pauseAction;

        public GameState CurrentState { get; private set; }
        public int CurrentDay { get; private set; } = 1;
        public DistrictOption ActiveDistrict { get; private set; } = DistrictOption.DefaultDistricts[0];
        public int CustomersServedToday { get; private set; }
        public int CustomersLostToday { get; private set; }
        public int TotalCustomersServed { get; private set; }
        public bool VictoryReached { get; private set; }
        public DailyRecapData LastRecap { get; private set; }

        GameState stateBeforePause = GameState.Prep;
        GameSaveData dayStartSnapshot;
        int paidRentToday;
        bool emergencyGrantUsedToday;
        bool oneHourWarningShown;
        bool closingSoonWarningShown;
        bool lowHygieneWarningShown;
        float stockSoftLockCheckTimer;
        readonly Dictionary<string, int> todayOrderCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        public int TotalBoxesSold { get; private set; }
        public int TotalPiecesSold { get; private set; }
        public float CumulativeHygieneScore { get; private set; }
        public int CompletedDaysCount { get; private set; }
        public bool ChallengeDeadlineFailed { get; private set; }
        public float AverageHygieneScore => CompletedDaysCount > 0
            ? CumulativeHygieneScore / CompletedDaysCount
            : (HygieneManager.Instance != null ? HygieneManager.Instance.HygieneScore : 100f);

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
            GameEvents.OnHygieneChanged += HandleHygieneChanged;
            GameEvents.OnOrderCreated += HandleOrderCreated;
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
            GameEvents.OnHygieneChanged -= HandleHygieneChanged;
            GameEvents.OnOrderCreated -= HandleOrderCreated;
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
                    pendingSnapshotHasDailyRecovery = false;
                    cityHistory.Clear();
                    CurrentDay = 1;
                    TotalCustomersServed = 0;
                    TotalBoxesSold = 0;
                    TotalPiecesSold = 0;
                    CumulativeHygieneScore = 0f;
                    CompletedDaysCount = 0;
                    ChallengeDeadlineFailed = false;
                    VictoryReached = false;
                    EconomyManager.Instance?.ResetWallet();
                    HygieneManager.Instance?.ResetFull();
                    StorySubtitleController.ResetStoryForNewGame();
                    TutorialManager.ResetProgress();
                }
                else
                {
                    var snap = pendingRunSnapshot;
                    bool fromDiskFallback = false;
                    if (snap == null && SaveSystem.Load(out var diskSnap))
                    {
                        snap = diskSnap;
                        fromDiskFallback = true;
                    }

                    if (snap == null)
                    {
                        CurrentDay = 1;
                        EconomyManager.Instance?.ResetWallet();
                        HygieneManager.Instance?.ResetFull();
                    }
                    else
                    {
                        bool alreadyRecovered = pendingSnapshotHasDailyRecovery || fromDiskFallback;
                        pendingRunSnapshot = null;
                        pendingSnapshotHasDailyRecovery = false;
                        CurrentDay = fromDiskFallback
                            ? Mathf.Max(1, snap.currentDay)
                            : Mathf.Max(1, snap.currentDay + 1);
                        TotalCustomersServed = snap.totalCustomersServed;
                        TotalBoxesSold = snap.totalBoxesSold;
                        TotalPiecesSold = snap.totalPiecesSold;
                        CumulativeHygieneScore = snap.cumulativeHygieneScore;
                        CompletedDaysCount = snap.completedDaysCount;
                        HasSeenPrologue = snap.hasSeenPrologue || HasSeenPrologue;
                        ChallengeDeadlineFailed = false;
                        VictoryReached = snap.victoryReached;
                        if (snap.cityRecords != null && snap.cityRecords.Length > 0)
                            RestoreCityRecords(snap.cityRecords);
                        EconomyManager.Instance?.SetBalance(snap.balance);
                        HygieneManager.Instance?.RestoreForNextDay(snap.hygieneScore, snap.isTruckClean, dailyRecovery: alreadyRecovered ? 0f : 20f);
                        var upg = FindAnyObjectByType<UpgradeSystemController>();
                        upg?.RestoreUpgrades(snap.isTruckClean, snap.hasSpeedBoots, snap.hasExtendedReach);
                        SaveSystem.RestoreFridgeContents(snap.fridgeItems);
                        if (fromDiskFallback && !snap.needsCityPick)
                            SaveSystem.RestoreKitchenItems(snap.kitchenItems);
                    }
                }

                // Clear any scene-baked starter supply crates on subsequent days so players don't get free chickens daily
                if (CurrentDay > 1)
                {
                    foreach (var box in FindObjectsByType<SupplyBoxInteractable>())
                        if (box != null) Destroy(box.gameObject);
                }

                ActiveDistrict = chosen;
                OrderManager.Instance?.SetActiveDistrict(chosen);
                StartPrepPhase();

                paidRentToday = 0;
                if (chosen.rentCost > 0 && EconomyManager.Instance != null && EconomyManager.Instance.TrySpendMoney(chosen.rentCost))
                    paidRentToday = chosen.rentCost;

                EnsureMinimumOperatingFunds();
                CaptureDayStartCheckpoint(saveToDisk: true);
                StorySubtitleController.EnsureInstance().TriggerDayOpening(CurrentDay, chosen);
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

            if (!emergencyGrantUsedToday
                && (CurrentState == GameState.Prep || CurrentState == GameState.Open)
                && EconomyManager.Instance != null
                && EconomyManager.Instance.Balance < 66000)
            {
                stockSoftLockCheckTimer -= Time.unscaledDeltaTime;
                if (stockSoftLockCheckTimer <= 0f)
                {
                    stockSoftLockCheckTimer = 0.5f;
                    EnsureMinimumOperatingFunds();
                }
            }
        }

        void OnApplicationQuit()
        {
            // Auto-save current mid-day progress (day, balance, hygiene, upgrades, fridge & kitchen items)
            // so stopping/quitting and clicking Continue resumes right where the player left off.
            if (CurrentState == GameState.Prep || CurrentState == GameState.Open || CurrentState == GameState.Paused)
            {
                var snap = SaveSystem.CaptureCurrentState();
                snap.needsCityPick = false;
                SaveSystem.Save(snap);
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void HandlePausePerformed(InputAction.CallbackContext _) => TogglePause();

        void HandleTimeOfDayChanged(float t01, string _)
        {
            if (CurrentState != GameState.Open) return;

            if (!oneHourWarningShown && t01 >= 5f / 6f && t01 < 11f / 12f)
            {
                oneHourWarningShown = true;
                KitchenFeedback.Say("1 jam lagi tutup (17:00)! Pastikan hygiene ≥ 50% & selesaikan pesanan.");
            }

            if (!closingSoonWarningShown && t01 >= 11f / 12f && t01 < 1f)
            {
                closingSoonWarningShown = true;
                KitchenFeedback.Say("30 menit lagi tutup (17:00)! Segera selesaikan pesanan.");
            }

            if (t01 >= 1f)
                EndDay();
        }

        void HandleHygieneChanged(float score)
        {
            if (score >= 50f)
            {
                lowHygieneWarningShown = false;
                return;
            }

            if (!lowHygieneWarningShown && (CurrentState == GameState.Prep || CurrentState == GameState.Open))
            {
                lowHygieneWarningShown = true;
                KitchenFeedback.Say("Hygiene di bawah 50%! Cuci tangan & buang sampah sebelum 17:00 agar tidak gagal.");
            }
        }

        void HandleOrderCreated(OrderEventData data)
        {
            string label = data.RequestedItem != null && !string.IsNullOrEmpty(data.RequestedItem.displayName)
                ? data.RequestedItem.displayName
                : null;
            if (string.IsNullOrEmpty(label)) return;
            todayOrderCounts.TryGetValue(label, out int c);
            todayOrderCounts[label] = c + 1;
        }

        string GetTopOrderedMenuToday()
        {
            string best = null;
            int max = 0;
            foreach (var kv in todayOrderCounts)
            {
                if (kv.Value > max)
                {
                    max = kv.Value;
                    best = kv.Key;
                }
            }
            return best;
        }

        void EnsureMinimumOperatingFunds()
        {
            const int cheapestCrateCost = 66000;
            const int emergencyGrant = 75000;
            if (emergencyGrantUsedToday) return;

            var econ = EconomyManager.Instance;
            if (econ == null || econ.Balance >= cheapestCrateCost) return;

            if (HasUsableStockForAnyRecipe()) return;

            emergencyGrantUsedToday = true;
            econ.SetBalance(econ.Balance + emergencyGrant);
            KitchenFeedback.Say($"Dana darurat UMKM: +{CurrencyFormatter.FormatFull(emergencyGrant)} biar Althaf tetap bisa beli stok.");
        }

        bool HasUsableStockForAnyRecipe()
        {
            var assemblies = FindObjectsByType<AssemblyStation>();
            foreach (var assembly in assemblies)
            {
                if (assembly != null && assembly.Packed != null)
                    return true;
            }

            var hand = FindAnyObjectByType<PlayerHand>();
            if (hand != null && hand.HasItem && hand.HeldItem != null
                && hand.HeldItem.isPackaged && !hand.HeldItem.isBurnt && !hand.HeldItem.isSpoiled)
            {
                return true;
            }

            foreach (var box in FindObjectsByType<SupplyBoxInteractable>())
            {
                if (box != null && box.RemainingCount > 0)
                    return true;
            }

            var uniqueFoods = new HashSet<FoodItem>();
            foreach (var food in FindObjectsByType<FoodItem>())
            {
                if (food != null) uniqueFoods.Add(food);
            }
            foreach (var fridge in FindObjectsByType<FridgeStorage>())
            {
                if (fridge == null || fridge.Items == null) continue;
                foreach (var food in fridge.Items)
                {
                    if (food != null) uniqueFoods.Add(food);
                }
            }

            var usableCounts = new Dictionary<ItemData, int>();
            int totalUsablePieces = 0;

            foreach (var food in uniqueFoods)
            {
                if (food == null || food.State == FoodState.Burnt || food.State == FoodState.Spoiled)
                    continue;

                if (food.IsWhole)
                {
                    foreach (var cutPrefab in food.CutResults)
                    {
                        if (cutPrefab == null || cutPrefab.Data == null) continue;
                        usableCounts.TryGetValue(cutPrefab.Data, out int cur);
                        usableCounts[cutPrefab.Data] = cur + 1;
                        totalUsablePieces++;
                    }
                }
                else if (food.Data != null)
                {
                    if (string.Equals(food.Data.itemId, "whole_chicken", StringComparison.OrdinalIgnoreCase))
                        return true;

                    usableCounts.TryGetValue(food.Data, out int cur);
                    usableCounts[food.Data] = cur + 1;
                    totalUsablePieces++;
                }
            }

            bool hasAnyRecipe = false;
            foreach (var assembly in assemblies)
            {
                if (assembly == null || assembly.Menu == null) continue;
                foreach (var recipe in assembly.Menu)
                {
                    if (recipe == null || recipe.ingredients == null || recipe.ingredients.Length == 0)
                        continue;
                    hasAnyRecipe = true;
                    if (CanSatisfyRecipe(recipe, usableCounts))
                        return true;
                }
            }

            return !hasAnyRecipe && totalUsablePieces >= 2;
        }

        static bool CanSatisfyRecipe(MenuRecipe recipe, Dictionary<ItemData, int> usableCounts)
        {
            if (recipe == null || recipe.ingredients == null || recipe.ingredients.Length == 0)
                return false;

            var required = new Dictionary<ItemData, int>();
            foreach (var ing in recipe.ingredients)
            {
                if (ing.item == null || ing.count <= 0) continue;
                required.TryGetValue(ing.item, out int cur);
                required[ing.item] = cur + ing.count;
            }

            if (required.Count == 0) return false;

            foreach (var kv in required)
            {
                if (!usableCounts.TryGetValue(kv.Key, out int have) || have < kv.Value)
                    return false;
            }
            return true;
        }

        void HandleOrderCompleted(OrderEventData data)
        {
            CustomersServedToday++;
            TotalCustomersServed++;
            TotalBoxesSold++;
            bool isCombo = data.RequestedItem != null &&
                           string.Equals(data.RequestedItem.itemId, "box_combo", StringComparison.OrdinalIgnoreCase);
            TotalPiecesSold += isCombo ? 6 : 2;

            if (data.RequestedItem != null && !string.IsNullOrEmpty(data.RequestedItem.displayName))
            {
                todayOrderCounts.TryGetValue(data.RequestedItem.displayName, out int c);
                if (c == 0) todayOrderCounts[data.RequestedItem.displayName] = 1;
            }
        }
        void HandleOrderFailed(OrderEventData _) => CustomersLostToday++;

        public void StartNewGame()
        {
            pendingRunSnapshot = null;
            pendingSnapshotHasDailyRecovery = false;
            cityHistory.Clear();
            paidRentToday = 0;
            CurrentDay = 1;
            TotalCustomersServed = 0;
            TotalBoxesSold = 0;
            TotalPiecesSold = 0;
            CumulativeHygieneScore = 0f;
            CompletedDaysCount = 0;
            ChallengeDeadlineFailed = false;
            VictoryReached = false;
            ClearKitchenForRetry(preserveFridge: false);
            (QueueManager.Instance ?? FindAnyObjectByType<QueueManager>())?.ClearAllCustomersImmediately();
            EconomyManager.Instance?.ResetWallet();
            HygieneManager.Instance?.ResetFull();
            FindAnyObjectByType<UpgradeSystemController>()?.RestoreUpgrades(false, false, false);
            StorySubtitleController.ResetStoryForNewGame();
            TutorialManager.ResetProgress();
            StartPrepPhase();
            CaptureDayStartCheckpoint(saveToDisk: true);
            StorySubtitleController.EnsureInstance().TriggerDayOpening(CurrentDay, ActiveDistrict);
        }

        public bool LoadSavedGame()
        {
            if (!SaveSystem.Load(out var save)) return false;
            return LoadSavedGameData(save);
        }

        public bool SaveToSlot(int slotIndex)
        {
            var data = SaveSystem.CaptureCurrentState();
            bool ok = SaveSystem.SaveToSlot(slotIndex, data);
            if (ok)
            {
                GameEvents.RaisePlaySfx("save");
                KitchenFeedback.Say($"Progres disimpan ke Slot {slotIndex}!");
            }
            return ok;
        }

        public bool LoadFromSlot(int slotIndex)
        {
            if (!SaveSystem.LoadFromSlot(slotIndex, out var save)) return false;
            if (save.needsCityPick && Application.CanStreamedLevelBeLoaded("MapSelect"))
            {
                OpenMapSelectFromSave(save);
                return true;
            }
            return LoadSavedGameData(save);
        }

        public bool LoadSavedGameData(GameSaveData save)
        {
            if (save == null) return false;

            pendingRunSnapshot = null;
            pendingSnapshotHasDailyRecovery = false;
            paidRentToday = 0;
            CurrentDay = Mathf.Max(1, save.currentDay);
            TotalCustomersServed = save.totalCustomersServed;
            TotalBoxesSold = save.totalBoxesSold > 0 ? save.totalBoxesSold : save.totalCustomersServed;
            TotalPiecesSold = save.totalPiecesSold;
            CumulativeHygieneScore = save.cumulativeHygieneScore;
            CompletedDaysCount = save.completedDaysCount;
            HasSeenPrologue = save.hasSeenPrologue || HasSeenPrologue;
            ChallengeDeadlineFailed = false;
            VictoryReached = save.victoryReached;
            RestoreCityRecords(save.cityRecords);
            ActiveDistrict = SaveSystem.FindDistrictById(save.activeDistrictId);
            OrderManager.Instance?.SetActiveDistrict(ActiveDistrict);

            ClearKitchenForRetry(preserveFridge: false);
            (QueueManager.Instance ?? FindAnyObjectByType<QueueManager>())?.ClearAllCustomersImmediately();

            EconomyManager.Instance?.SetBalance(save.balance);
            HygieneManager.Instance?.RestoreForNextDay(save.hygieneScore, save.isTruckClean, dailyRecovery: 0f);

            var upg = FindAnyObjectByType<UpgradeSystemController>();
            upg?.RestoreUpgrades(save.isTruckClean, save.hasSpeedBoots, save.hasExtendedReach);
            SaveSystem.RestoreFridgeContents(save.fridgeItems);
            SaveSystem.RestoreKitchenItems(save.kitchenItems);

            StartPrepPhase();
            CaptureDayStartCheckpoint(saveToDisk: true);
            StorySubtitleController.EnsureInstance();
            GameEvents.RaisePlaySfx("save");
            KitchenFeedback.Say($"Progres dimuat: Hari {CurrentDay} di {ActiveDistrict.displayName} ({CurrencyFormatter.FormatFull(save.balance)})");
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
            emergencyGrantUsedToday = false;
            oneHourWarningShown = false;
            closingSoonWarningShown = false;
            lowHygieneWarningShown = false;
            stockSoftLockCheckTimer = 0.5f;
            todayOrderCounts.Clear();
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
            {
                // Set here, not in the binary Test_FullGame scene (210 s there), so balance stays a text diff
                if (openPhaseSeconds > 0f) dayNightCycle.DayLengthSeconds = openPhaseSeconds;
                dayNightCycle.Restart();
            }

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
            bool hitWinTarget = !VictoryReached && recap.currentBalance >= VictoryTargetCash && CurrentDay <= MaxChallengeDays;
            bool missedFiveDayDeadline = !VictoryReached && !hitWinTarget && CurrentDay >= MaxChallengeDays && recap.currentBalance < VictoryTargetCash;
            bool isGraceDay = graceDayOne && CurrentDay == 1;

            ChallengeDeadlineFailed = missedFiveDayDeadline;
            recap.graceDayApplied = isGraceDay && !hitWinTarget && enableDayFailState && recap.failReasons != DayFailReason.None;
            recap.dayFailed = missedFiveDayDeadline || (!isGraceDay && !hitWinTarget && enableDayFailState && recap.failReasons != DayFailReason.None);
            LastRecap = recap;

            if (recap.dayFailed)
            {
                GameEvents.RaisePlaySfx("fail");
                // Tampilkan DailyRecap dulu agar pemain tahu penyebab gagalnya sebelum masuk layar DayFailed
                SetState(GameState.DayEnd);
            }
            else
            {
                CumulativeHygieneScore += recap.finalHygiene;
                CompletedDaysCount++;
                RecordCityShift(ActiveDistrict.districtId, recap.totalRevenue, recap.netProfit, recap.customersServed);
                bool newlyWon = hitWinTarget;
                if (newlyWon) VictoryReached = true;

                var nextDaySave = SaveSystem.CaptureCurrentState(dayOverride: CurrentDay + 1);
                nextDaySave.hygieneScore = Mathf.Clamp(nextDaySave.hygieneScore + 20f, 0f, 100f);
                nextDaySave.needsCityPick = true;
                SaveSystem.Save(nextDaySave);

                GameEvents.RaisePlaySfx("day_end");
                SetState(GameState.DayEnd);

                if (newlyWon)
                {
                    GetBestCity(out string bestCityName, out int bestCityProfit);
                    VictoryStoryUI.Show(
                        CurrentDay,
                        recap.currentBalance,
                        bestCityName,
                        bestCityProfit,
                        TotalBoxesSold,
                        TotalPiecesSold,
                        AverageHygieneScore);
                }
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

        public void ProceedToDayFailed()
        {
            if (CurrentState == GameState.DayFailed) return;
            SetState(GameState.DayFailed);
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

            EnsureMinimumOperatingFunds();
            CaptureDayStartCheckpoint(saveToDisk: true);
            StorySubtitleController.EnsureInstance().TriggerDayOpening(CurrentDay, district);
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

            if (ChallengeDeadlineFailed)
            {
                ChallengeDeadlineFailed = false;
                StartNewGame();
                return;
            }

            var econ = EconomyManager.Instance;
            if (econ != null)
            {
                // Revert today's income and non-rent operational expenses while keeping permanent upgrade costs & paid rent accounted for
                int nonRentExpenses = Mathf.Max(0, econ.DailyExpenses - paidRentToday);
                paidRentToday = 0;
                int restored = Mathf.Max(econ.Balance - econ.DailyIncome + nonRentExpenses, 75000);
                econ.SetBalance(restored);
            }

            if (dayStartSnapshot != null)
            {
                // The retried day's sales must not stay in the run totals shown on the ending screens
                TotalCustomersServed = dayStartSnapshot.totalCustomersServed;
                TotalBoxesSold = dayStartSnapshot.totalBoxesSold;
                TotalPiecesSold = dayStartSnapshot.totalPiecesSold;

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

            (QueueManager.Instance ?? FindAnyObjectByType<QueueManager>())?.ClearAllCustomersImmediately();
            StartPrepPhase();
            TutorialManager.RestartForRetriedDay();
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
            if (AlthafGorengEasterEggUI.IsOpenOrClosedThisFrame)
            {
                AlthafGorengEasterEggUI.CloseIfOpen();
                return;
            }

            if (SettingsModalUI.IsOpenOrClosedThisFrame)
            {
                SettingsModalUI.HideIfOpen();
                return;
            }

            if (SaveLoadModalUI.IsOpenOrClosedThisFrame)
            {
                SaveLoadModalUI.HideIfOpen();
                return;
            }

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

            if (next == GameState.DayFailed)
            {
                GameEvents.RaiseInteractPromptChanged(string.Empty, 0f);
                HowToPlayModalUI.HideIfOpen();
                var supplier = SupplierUIController.Instance ?? FindAnyObjectByType<SupplierUIController>();
                if (supplier != null && supplier.IsOpen) supplier.SetOpen(false);
                foreach (var tp in FindObjectsByType<TutorialPanel>())
                {
                    if (tp != null) tp.Hide();
                }
            }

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
