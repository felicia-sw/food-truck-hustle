using System;
using System.Reflection;
using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Decoupled bridge to Person 3's EconomyManager.
    /// In MainScene (when EconomyManager is present), delegates TrySpendMoney / Balance directly to it.
    /// In isolated Test_Player.unity (when EconomyManager does not exist yet), runs a standalone $200 wallet.
    /// </summary>
    public class PlayerEconomyBridge : MonoBehaviour
    {
        [SerializeField] int fallbackStartingMoney = 600000;

        public static PlayerEconomyBridge Instance { get; private set; }

        int currentBalance;
        Component externalEconomy;
        MethodInfo trySpendMethod;
        MethodInfo trySpendWithFlagMethod;
        MethodInfo addMoneyMethod;
        PropertyInfo balanceProp;
        FieldInfo balanceField;

        public int Balance
        {
            get
            {
                if (externalEconomy != null)
                {
                    if (balanceProp != null) return Convert.ToInt32(balanceProp.GetValue(externalEconomy));
                    if (balanceField != null) return Convert.ToInt32(balanceField.GetValue(externalEconomy));
                }
                return currentBalance;
            }
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            currentBalance = fallbackStartingMoney;
            BindExternalEconomy();
        }

        void OnEnable()
        {
            GameEvents.OnMoneyChanged += OnExternalMoneyChanged;
        }

        void OnDisable()
        {
            GameEvents.OnMoneyChanged -= OnExternalMoneyChanged;
        }

        void Start()
        {
            if (externalEconomy == null) BindExternalEconomy();
            if (externalEconomy == null)
                GameEvents.RaiseMoneyChanged(currentBalance);
        }

        void OnExternalMoneyChanged(int total)
        {
            currentBalance = total;
        }

        public bool TrySpendMoney(int amount) => TrySpendMoney(amount, true);

        public bool TrySpendMoney(int amount, bool countAsDailyExpense)
        {
            if (amount <= 0) return true;

            if (externalEconomy == null) BindExternalEconomy();
            if (externalEconomy != null)
            {
                if (trySpendWithFlagMethod != null)
                    return (bool)trySpendWithFlagMethod.Invoke(externalEconomy, new object[] { amount, countAsDailyExpense });
                if (trySpendMethod != null)
                    return (bool)trySpendMethod.Invoke(externalEconomy, new object[] { amount });
            }

            if (currentBalance < amount) return false;
            currentBalance -= amount;
            GameEvents.RaiseMoneyChanged(currentBalance);
            return true;
        }

        public void AddMoney(int amount)
        {
            if (amount <= 0) return;

            if (externalEconomy == null) BindExternalEconomy();
            if (externalEconomy != null && addMoneyMethod != null)
            {
                addMoneyMethod.Invoke(externalEconomy, new object[] { amount });
                return;
            }

            currentBalance += amount;
            GameEvents.RaiseMoneyChanged(currentBalance);
        }

        void BindExternalEconomy()
        {
            var behaviours = FindObjectsByType<MonoBehaviour>();
            foreach (var mb in behaviours)
            {
                if (mb == null) continue;
                var t = mb.GetType();
                if (t.Name != "EconomyManager") continue;

                var spend = t.GetMethod("TrySpendMoney", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(int) }, null)
                         ?? t.GetMethod("TrySpend", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(int) }, null);
                if (spend == null || spend.ReturnType != typeof(bool)) continue;

                externalEconomy = mb;
                trySpendMethod = spend;
                var spendWithFlag = t.GetMethod("TrySpendMoney", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(int), typeof(bool) }, null);
                trySpendWithFlagMethod = (spendWithFlag != null && spendWithFlag.ReturnType == typeof(bool)) ? spendWithFlag : null;
                addMoneyMethod = t.GetMethod("AddMoney", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(int) }, null);
                balanceProp = t.GetProperty("Money") ?? t.GetProperty("Balance") ?? t.GetProperty("CurrentMoney");
                balanceField = t.GetField("money") ?? t.GetField("balance") ?? t.GetField("currentMoney");
                return;
            }
        }
    }
}
