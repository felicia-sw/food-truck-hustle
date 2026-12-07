using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Central wallet &amp; daily financial ledger.
    /// Compatible with Person 1's PlayerEconomyBridge (Balance / Money / TrySpendMoney / AddMoney).
    /// </summary>
    public class EconomyManager : MonoBehaviour
    {
        public static EconomyManager Instance { get; private set; }

        [SerializeField] int startingMoney = 600000;

        public int Balance { get; private set; }
        public int Money => Balance;
        public int DailyIncome { get; private set; }
        public int DailyExpenses { get; private set; }
        public int DailyTips { get; private set; }
        public int DailyNetProfit => DailyIncome - DailyExpenses;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Balance = startingMoney;
        }

        void Start()
        {
            GameEvents.RaiseMoneyChanged(Balance);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public bool CanAfford(int amount) => amount <= 0 || Balance >= amount;

        public bool TrySpendMoney(int amount) => TrySpendMoney(amount, true);

        public bool TrySpendMoney(int amount, bool countAsDailyExpense)
        {
            if (amount <= 0) return true;
            if (Balance < amount)
            {
                GameEvents.RaisePlaySfx("error");
                return false;
            }

            Balance -= amount;
            if (countAsDailyExpense)
                DailyExpenses += amount;
            GameEvents.RaiseMoneyChanged(Balance);
            GameEvents.RaisePlaySfx("cash");
            return true;
        }

        public void SetBalance(int newBalance)
        {
            Balance = Mathf.Max(0, newBalance);
            GameEvents.RaiseMoneyChanged(Balance);
        }

        public void AddMoney(int amount)
        {
            AddMoney(amount, 0);
        }

        public void AddMoney(int baseAmount, int tipAmount)
        {
            int total = Mathf.Max(0, baseAmount) + Mathf.Max(0, tipAmount);
            if (total <= 0) return;

            Balance += total;
            DailyIncome += total;
            DailyTips += Mathf.Max(0, tipAmount);
            GameEvents.RaiseMoneyChanged(Balance);
            GameEvents.RaisePlaySfx("cash");
        }

        public void ResetDailyStats()
        {
            DailyIncome = 0;
            DailyExpenses = 0;
            DailyTips = 0;
        }

        public void ResetWallet()
        {
            Balance = startingMoney;
            ResetDailyStats();
            GameEvents.RaiseMoneyChanged(Balance);
        }
    }
}
