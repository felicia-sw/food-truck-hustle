using System;
using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Truck &amp; player upgrade manager (PF_UpgradeSystem).
    /// Handles Truck Exterior Cleaning (fires GameEvents.OnTruckCleanlinessChanged(true) + hygiene bonus),
    /// Chef Boots (+25% walk speed), Extended Reach (+0.9m interact range), and repeatable Deep Sanitizer.
    /// </summary>
    public class UpgradeSystemController : MonoBehaviour
    {
        [Header("Upgrade Prices")]
        [SerializeField] int cleanExteriorPrice = 60;
        [SerializeField] int speedBootsPrice = 45;
        [SerializeField] int extendedReachPrice = 50;
        [SerializeField] int deepSanitizerPrice = 35;

        [Header("Upgrade Effects")]
        [SerializeField] float cleanExteriorHygieneBonus = 15f;
        [SerializeField] float deepSanitizerHygieneBonus = 25f;
        [SerializeField] float speedBootsMultiplier = 1.25f;
        [SerializeField] float extendedReachRange = 3.5f;

        [Header("Optional References (auto-found if empty)")]
        [SerializeField] PlayerFPSController playerController;
        [SerializeField] PlayerInteractor playerInteractor;

        public bool IsTruckExteriorClean { get; private set; }
        public bool HasSpeedBoots { get; private set; }
        public bool HasExtendedReach { get; private set; }

        public int CleanExteriorPrice => cleanExteriorPrice;
        public int SpeedBootsPrice => speedBootsPrice;
        public int ExtendedReachPrice => extendedReachPrice;
        public int DeepSanitizerPrice => deepSanitizerPrice;

        public event Action OnUpgradesChanged;

        void Start()
        {
            ResolvePlayerReferences();
            GameEvents.RaiseTruckCleanlinessChanged(IsTruckExteriorClean);
        }

        public bool TryBuyCleanExterior()
        {
            if (IsTruckExteriorClean) return false;
            if (!TrySpend(cleanExteriorPrice)) return false;

            IsTruckExteriorClean = true;
            GameEvents.RaiseTruckCleanlinessChanged(true);
            GameEvents.RaiseHygieneDelta(cleanExteriorHygieneBonus, "Truck Exterior Cleaned");
            GameEvents.RaisePlaySfx("cash");
            KitchenFeedback.Say("Truck exterior washed & shining! Customers stay happier.");
            OnUpgradesChanged?.Invoke();
            return true;
        }

        public bool TryBuySpeedBoots()
        {
            if (HasSpeedBoots) return false;
            if (!TrySpend(speedBootsPrice)) return false;

            HasSpeedBoots = true;
            ResolvePlayerReferences();
            if (playerController != null)
                playerController.SpeedMultiplier = speedBootsMultiplier;

            GameEvents.RaisePlaySfx("cash");
            KitchenFeedback.Say("Non-slip chef boots equipped! (+25% move speed)");
            OnUpgradesChanged?.Invoke();
            return true;
        }

        public bool TryBuyExtendedReach()
        {
            if (HasExtendedReach) return false;
            if (!TrySpend(extendedReachPrice)) return false;

            HasExtendedReach = true;
            ResolvePlayerReferences();
            if (playerInteractor != null)
                playerInteractor.InteractRange = extendedReachRange;

            GameEvents.RaisePlaySfx("cash");
            KitchenFeedback.Say("Extended reach tongs unlocked! (3.5m interaction range)");
            OnUpgradesChanged?.Invoke();
            return true;
        }

        public bool TryBuyDeepSanitizer()
        {
            if (!TrySpend(deepSanitizerPrice)) return false;

            HandHygiene.Wash();
            GameEvents.RaiseHygieneDelta(deepSanitizerHygieneBonus, "Deep Sanitizer");
            GameEvents.RaisePlaySfx("cash");
            KitchenFeedback.Say($"Kitchen deep-sanitized! (+{deepSanitizerHygieneBonus:0} Hygiene)");
            OnUpgradesChanged?.Invoke();
            return true;
        }

        bool TrySpend(int cost)
        {
            var eco = PlayerEconomyBridge.Instance;
            if (eco == null)
            {
                eco = FindAnyObjectByType<PlayerEconomyBridge>();
                if (eco == null)
                    eco = gameObject.AddComponent<PlayerEconomyBridge>();
            }

            if (!eco.TrySpendMoney(cost))
            {
                GameEvents.RaisePlaySfx("error");
                KitchenFeedback.Say($"Not enough money! Need ${cost}.");
                return false;
            }
            return true;
        }

        void ResolvePlayerReferences()
        {
            if (playerController == null) playerController = FindAnyObjectByType<PlayerFPSController>();
            if (playerInteractor == null) playerInteractor = FindAnyObjectByType<PlayerInteractor>();
        }
    }
}
