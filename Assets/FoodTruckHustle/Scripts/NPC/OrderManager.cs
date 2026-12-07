using System;
using System.Collections.Generic;
using UnityEngine;

namespace FoodTruckHustle
{
    public enum ServeResult
    {
        Success,
        NoActiveOrder,
        WrongItem,
        NotPackaged,
        BurntOrSpoiled
    }

    /// <summary>
    /// Generates random customer orders from canonical ItemData menu assets,
    /// validates served meals (checking itemId, FoodState, and packaging),
    /// awards payment + speed/clean-truck tips, and applies hygiene penalties on bad food.
    /// </summary>
    public class OrderManager : MonoBehaviour
    {
        public static OrderManager Instance { get; private set; }

        [Header("Menu Catalog (PackagedMeal ItemData)")]
        [SerializeField] ItemData[] menuItems;

        [Header("Patience & Tip Balance")]
        [SerializeField] float minPatienceSeconds = 110f;
        [SerializeField] float maxPatienceSeconds = 150f;
        [SerializeField] float fastServePatienceThreshold = 0.55f;
        [SerializeField] int fastServeTip = 6000;
        [SerializeField] int baseCleanTruckTip = 3000;
        [SerializeField] int cleanTruckTipBonus = 5000;
        [SerializeField] float badFoodHygienePenalty = 12f;
        [SerializeField] float lostCustomerHygienePenalty = 5f;

        readonly List<OrderData> activeOrders = new List<OrderData>();
        int nextOrderSeq = 1;
        string preferredMenuItemId = string.Empty;
        float districtPatienceMultiplier = 1f;
        float districtTipMultiplier = 1f;
        float districtPopularMenuWeight = 0.50f;
        DistrictOption activeDistrict = DistrictOption.DefaultDistricts[0];

        public IReadOnlyList<OrderData> ActiveOrders => activeOrders;
        public int CurrentStreak { get; private set; }

        public void SetActiveDistrict(DistrictOption district)
        {
            activeDistrict = district;
            preferredMenuItemId = district.popularMenuItemId ?? string.Empty;
            districtPatienceMultiplier = district.patienceMultiplier > 0.2f ? district.patienceMultiplier : 1f;
            districtTipMultiplier = district.tipMultiplier > 0.1f ? district.tipMultiplier : 1f;
            districtPopularMenuWeight = district.popularMenuWeight > 0.05f ? Mathf.Clamp01(district.popularMenuWeight) : 0.50f;
        }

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
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
        }

        void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void HandleGameStateChanged(GameState state)
        {
            if (state == GameState.Prep || state == GameState.MainMenu)
                ClearOrders();
        }

        public void SetMenuItems(ItemData[] items)
        {
            menuItems = items;
        }

        public OrderData CreateOrderForCustomer(CustomerAI customer)
        {
            ItemData chosen = PickRandomMenuItem();
            if (chosen == null)
            {
                Debug.LogWarning("[OrderManager] No menu items configured.");
                return null;
            }

            int day = GameManager.Instance != null ? GameManager.Instance.CurrentDay : 1;
            float dayTighten = Mathf.Clamp((day - 1) * 3f, 0f, 18f);
            float patience = (UnityEngine.Random.Range(minPatienceSeconds, maxPatienceSeconds) - dayTighten) * districtPatienceMultiplier;
            int price = chosen.sellPrice > 0 ? chosen.sellPrice : 15;
            SauceType requestedSauce = SauceUtility.RandomOrderSauce();

            var order = new OrderData($"ORD-{nextOrderSeq++:000}", chosen, price, Mathf.Max(75f, patience), customer, requestedSauce);
            activeOrders.Add(order);
            GameEvents.RaiseOrderCreated(order.ToEventData());
            return order;
        }

        public ServeResult TryServeItemInstance(CustomerAI targetCustomer, ItemInstance item, out string feedback)
        {
            if (item == null)
            {
                feedback = "Tidak ada makanan yang dipegang.";
                return ServeResult.WrongItem;
            }

            if (item.isBurnt || item.isSpoiled)
            {
                return HandleBadFood(targetCustomer, item.isBurnt ? "Makanan gosong!" : "Makanan basi!", out feedback);
            }

            if (!item.isPackaged && (item.data == null || item.data.category != ItemCategory.PackagedMeal))
            {
                feedback = "Makanan belum dikemas ke dalam kotak takeout!";
                GameEvents.RaisePlaySfx("error");
                return ServeResult.NotPackaged;
            }

            string servedId = !string.IsNullOrEmpty(item.menuRecipeId)
                ? item.menuRecipeId
                : (item.data != null ? item.data.itemId : string.Empty);

            return ValidateAndComplete(targetCustomer, servedId, item.foodState, out feedback, item.sauce);
        }

        public ServeResult TryServePackagedItem(CustomerAI targetCustomer, ItemData packagedItem, FoodState state, out string feedback, SauceType sauce = SauceType.None)
        {
            if (packagedItem == null)
            {
                feedback = "Makanan tidak valid.";
                return ServeResult.WrongItem;
            }

            if (state == FoodState.Burnt || state == FoodState.Spoiled)
                return HandleBadFood(targetCustomer, state == FoodState.Burnt ? "Makanan gosong!" : "Makanan basi!", out feedback);

            return ValidateAndComplete(targetCustomer, packagedItem.itemId, state, out feedback, sauce);
        }

        ServeResult ValidateAndComplete(CustomerAI targetCustomer, string servedItemId, FoodState state, out string feedback, SauceType sauce = SauceType.None)
        {
            OrderData order = targetCustomer != null ? targetCustomer.CurrentOrder : (activeOrders.Count > 0 ? activeOrders[0] : null);
            if (order == null)
            {
                feedback = "Belum ada pelanggan yang memesan di jendela.";
                return ServeResult.NoActiveOrder;
            }

            if (state != FoodState.Cooked && state != FoodState.Raw) // PackagedMeal defaults may leave Raw on dummy ItemInstance
            {
                return HandleBadFood(order.Customer, "Makanan tidak layak saji!", out feedback);
            }

            bool matches = string.Equals(order.ItemId, servedItemId, StringComparison.OrdinalIgnoreCase);
            if (!matches)
            {
                feedback = $"Salah menu! Pelanggan memesan {order.DisplayName}.";
                FailOrder(order, feedback);
                return ServeResult.WrongItem;
            }

            bool sauceMatched = sauce == order.RequestedSauce;
            int sauceBonus = sauceMatched
                ? (order.RequestedSauce != SauceType.None ? SauceUtility.GetBonusPrice(sauce) : 3000)
                : 0;
            int speedTip = order.Patience01 >= fastServePatienceThreshold
                ? Mathf.RoundToInt(fastServeTip * districtTipMultiplier)
                : 0;
            bool isTruckClean = HygieneManager.Instance != null && HygieneManager.Instance.IsTruckClean;
            int cleanTip = baseCleanTruckTip + (isTruckClean ? cleanTruckTipBonus : 0);

            if (sauceMatched) CurrentStreak++;
            else CurrentStreak = 0;

            int streakBonus = CurrentStreak >= 3 ? Mathf.Min(CurrentStreak - 2, 4) * 3000 : 0;
            int tip = sauceMatched
                ? (sauceBonus + speedTip + cleanTip + streakBonus)
                : Mathf.RoundToInt((speedTip + cleanTip) * 0.4f);

            activeOrders.Remove(order);
            EconomyManager.Instance?.AddMoney(order.RewardPrice, tip);
            if (streakBonus > 0) GameEvents.RaisePlaySfx("streak");
            GameEvents.RaiseOrderCompleted(order.ToEventData(tip, sauceMatched ? "Tepat & saus pas!" : "Saus kurang cocok"));
            order.Customer?.OnOrderServed(happy: sauceMatched);

            if (!sauceMatched)
            {
                feedback = $"Saus kurang cocok! Minta {SauceUtility.GetDisplayName(order.RequestedSauce)}, dikasih {SauceUtility.GetDisplayName(sauce)} (bonus saus hangus). +{CurrencyFormatter.FormatFull(order.RewardPrice)}";
            }
            else
            {
                string sauceNote = sauce != SauceType.None ? $" • Saus pas (+{CurrencyFormatter.FormatCompact(sauceBonus)})" : " • Original pas!";
                string streakNote = streakBonus > 0 ? $" • STREAK x{CurrentStreak} (+{CurrencyFormatter.FormatCompact(streakBonus)})" : string.Empty;
                feedback = tip > 0
                    ? $"Pesanan {order.DisplayName} selesai{sauceNote}{streakNote}! +{CurrencyFormatter.FormatFull(order.RewardPrice)} (+{CurrencyFormatter.FormatFull(tip)} tip)"
                    : $"Pesanan {order.DisplayName} selesai! +{CurrencyFormatter.FormatFull(order.RewardPrice)}";
            }
            return ServeResult.Success;
        }

        ServeResult HandleBadFood(CustomerAI targetCustomer, string reason, out string feedback)
        {
            feedback = $"{reason} Pelanggan marah & kebersihan turun!";
            GameEvents.RaiseHygieneDelta(-badFoodHygienePenalty, reason);

            OrderData order = targetCustomer != null ? targetCustomer.CurrentOrder : (activeOrders.Count > 0 ? activeOrders[0] : null);
            if (order != null)
                FailOrder(order, reason);
            else
                GameEvents.RaisePlaySfx("angry");

            return ServeResult.BurntOrSpoiled;
        }

        public void FailOrder(OrderData order, string reason)
        {
            if (order == null) return;
            CurrentStreak = 0;
            activeOrders.Remove(order);
            GameEvents.RaiseHygieneDelta(-lostCustomerHygienePenalty, reason);
            GameEvents.RaiseOrderFailed(order.ToEventData(0, reason));
            order.Customer?.OnOrderServed(happy: false);
        }

        public void ClearOrders()
        {
            CurrentStreak = 0;
            activeOrders.Clear();
        }

        ItemData PickRandomMenuItem()
        {
            if (menuItems == null || menuItems.Length == 0) return null;

            // Weighted 4-menu city distribution (e.g. Yogya 50/20/15/15, Surabaya 15/15/15/55)
            float totalWeight = 0f;
            for (int i = 0; i < menuItems.Length; i++)
                totalWeight += GetWeightForItem(menuItems[i]);

            if (totalWeight > 0.001f)
            {
                float roll = UnityEngine.Random.value * totalWeight;
                float accum = 0f;
                for (int i = 0; i < menuItems.Length; i++)
                {
                    if (menuItems[i] == null) continue;
                    accum += GetWeightForItem(menuItems[i]);
                    if (roll <= accum)
                        return menuItems[i];
                }
            }

            // Fallback: preferred menu weight
            if (!string.IsNullOrEmpty(preferredMenuItemId) && UnityEngine.Random.value < districtPopularMenuWeight)
            {
                foreach (var item in menuItems)
                {
                    if (item != null && string.Equals(item.itemId, preferredMenuItemId, StringComparison.OrdinalIgnoreCase))
                        return item;
                }
            }

            int tries = 0;
            while (tries++ < 8)
            {
                var candidate = menuItems[UnityEngine.Random.Range(0, menuItems.Length)];
                if (candidate != null) return candidate;
            }
            return null;
        }

        float GetWeightForItem(ItemData item)
        {
            if (item == null || string.IsNullOrEmpty(item.itemId)) return 0f;
            float w = item.itemId.ToLowerInvariant() switch
            {
                "box_drumstick" => activeDistrict.drumstickWeight,
                "box_wings"     => activeDistrict.wingsWeight,
                "box_boneless"  => activeDistrict.bonelessWeight,
                "box_combo"     => activeDistrict.comboWeight,
                _               => 0.15f
            };
            return w > 0f ? w : 0.15f;
        }
    }
}
