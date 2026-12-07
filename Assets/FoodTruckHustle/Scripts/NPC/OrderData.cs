using System;
using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>Runtime active customer order tracked by OrderManager and displayed in HUD.</summary>
    [Serializable]
    public class OrderData
    {
        public string OrderId { get; }
        public ItemData RequestedItem { get; }
        public SauceType RequestedSauce { get; }
        public int RewardPrice { get; }
        public float BasePatience { get; }
        public float RemainingPatience { get; set; }
        public CustomerAI Customer { get; }

        public float Patience01 => BasePatience > 0f ? Mathf.Clamp01(RemainingPatience / BasePatience) : 0f;
        public string DisplayName
        {
            get
            {
                string baseName = RequestedItem != null ? RequestedItem.displayName : "Menu";
                return RequestedSauce != SauceType.None
                    ? $"{baseName} + {SauceUtility.GetDisplayName(RequestedSauce)}"
                    : $"{baseName} (Original)";
            }
        }
        public string ItemId => RequestedItem != null ? RequestedItem.itemId : string.Empty;

        public OrderData(string orderId, ItemData requestedItem, int rewardPrice, float basePatience, CustomerAI customer, SauceType requestedSauce = SauceType.None)
        {
            OrderId = orderId;
            RequestedItem = requestedItem;
            RequestedSauce = requestedSauce;
            RewardPrice = rewardPrice;
            BasePatience = Mathf.Max(5f, basePatience);
            RemainingPatience = BasePatience;
            Customer = customer;
        }

        public OrderEventData ToEventData(int tipAmount = 0, string reason = null)
        {
            return new OrderEventData(OrderId, RequestedItem, RewardPrice, BasePatience, tipAmount, reason);
        }
    }
}
