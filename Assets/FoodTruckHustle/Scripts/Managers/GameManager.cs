using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FoodTruckHustle
{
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
    }

    /// <summary>
    /// Top-level game state machine (MainMenu -> Prep -> Open -> DayEnd, plus Paused).
    /// Coordinates KitchenOpenings, DayNightCycle, EconomyManager, HygieneManager, and UI.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Startup")]
        [SerializeField] GameState initialState = GameState.MainMenu;
        [SerializeField] bool lockCursorDuringPlay = true;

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
            if (kitchenOpenings == null) kitchenOpenings = FindFirstObjectByType<KitchenOpenings>();
            if (dayNightCycle == null) dayNightCycle = FindFirstObjectByType<DayNightCycle>();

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
            CurrentDay = 1;
            EconomyManager.Instance?.ResetWallet();
            HygieneManager.Instance?.ResetFull();
            StartPrepPhase();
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
            if (CurrentState == GameState.DayEnd) return;

            if (kitchenOpenings != null && kitchenOpenings.IsOpenForBusiness)
                kitchenOpenings.CloseForBusiness();

            if (dayNightCycle != null)
                dayNightCycle.Running = false;

            var econ = EconomyManager.Instance;
            var hyg = HygieneManager.Instance;

            LastRecap = new DailyRecapData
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

            GameEvents.RaisePlaySfx("day_end");
            SetState(GameState.DayEnd);
        }

        public void StartNextDay()
        {
            SelectDistrictAndStartNextDay(ActiveDistrict);
        }

        public void SelectDistrictAndStartNextDay(DistrictOption district)
        {
            if (district.rentCost > 0 && EconomyManager.Instance != null)
                EconomyManager.Instance.TrySpendMoney(district.rentCost);

            ActiveDistrict = district;
            OrderManager.Instance?.SetActiveDistrict(district);
            CurrentDay++;
            HygieneManager.Instance?.ResetForNewDay();
            StartPrepPhase();
            KitchenFeedback.Say($"Hari {CurrentDay} di {district.displayName} • Populer: {district.popularMenuLabel}");
        }

        public void RestartDay()
        {
            Time.timeScale = 1f;
            StartPrepPhase();
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            if (dayNightCycle != null) dayNightCycle.Running = false;
            SetState(GameState.MainMenu);
        }

        public void TogglePause()
        {
            if (CurrentState == GameState.Prep || CurrentState == GameState.Open)
            {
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
