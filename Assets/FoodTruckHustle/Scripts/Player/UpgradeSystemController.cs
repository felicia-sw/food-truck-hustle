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
        [SerializeField] int cleanExteriorPrice = 165000;
        [SerializeField] int speedBootsPrice = 135000;
        [SerializeField] int extendedReachPrice = 150000;
        [SerializeField] int deepSanitizerPrice = 100000;

        [Header("Upgrade Effects")]
        [SerializeField] float cleanExteriorHygieneBonus = 15f;
        [SerializeField] float deepSanitizerHygieneBonus = 25f;
        [SerializeField] float speedBootsMultiplier = 1.25f;
        [SerializeField] float extendedReachRange = 2.75f;

        [Header("Optional References (auto-found if empty)")]
        [SerializeField] PlayerFPSController playerController;
        [SerializeField] PlayerInteractor playerInteractor;

        public bool IsTruckExteriorClean { get; private set; }
        public bool HasSpeedBoots { get; private set; }
        public bool HasExtendedReach { get; private set; }
        public string LastFailureMessage { get; private set; } = string.Empty;

        float baseInteractRange = 1.75f;
        bool baseRangeCaptured;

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

        public void RestoreUpgrades(bool cleanExterior, bool speedBoots, bool extendedReach)
        {
            ResolvePlayerReferences();

            IsTruckExteriorClean = cleanExterior;
            HasSpeedBoots = speedBoots;
            HasExtendedReach = extendedReach;

            if (playerController != null)
                playerController.SpeedMultiplier = HasSpeedBoots ? speedBootsMultiplier : 1f;

            if (playerInteractor != null)
                playerInteractor.InteractRange = HasExtendedReach ? extendedReachRange : baseInteractRange;

            GameEvents.RaiseTruckCleanlinessChanged(IsTruckExteriorClean);
            OnUpgradesChanged?.Invoke();
        }

        public bool TryBuyCleanExterior()
        {
            if (IsTruckExteriorClean) return false;
            if (!TrySpend(cleanExteriorPrice, countAsDailyExpense: false)) return false;

            IsTruckExteriorClean = true;
            GameEvents.RaiseTruckCleanlinessChanged(true);
            GameEvents.RaiseHygieneDelta(cleanExteriorHygieneBonus, "Eksterior Truk Dibersihkan");
            GameEvents.RaisePlaySfx("cash");
            KitchenFeedback.Say("Eksterior truk dicuci & kinclong! Pelanggan makin senang.");
            OnUpgradesChanged?.Invoke();
            return true;
        }

        public bool TryBuySpeedBoots()
        {
            if (HasSpeedBoots) return false;
            if (!TrySpend(speedBootsPrice, countAsDailyExpense: false)) return false;

            HasSpeedBoots = true;
            ResolvePlayerReferences();
            if (playerController != null)
                playerController.SpeedMultiplier = speedBootsMultiplier;

            GameEvents.RaisePlaySfx("cash");
            KitchenFeedback.Say("Sepatu koki anti-selip dipakai! (+25% kecepatan jalan)");
            OnUpgradesChanged?.Invoke();
            return true;
        }

        public bool TryBuyExtendedReach()
        {
            if (HasExtendedReach) return false;
            if (!TrySpend(extendedReachPrice, countAsDailyExpense: false)) return false;

            HasExtendedReach = true;
            ResolvePlayerReferences();
            if (playerInteractor != null)
                playerInteractor.InteractRange = extendedReachRange;

            GameEvents.RaisePlaySfx("cash");
            KitchenFeedback.Say("Penjepit panjang terbuka! (jarak interaksi 3,5m)");
            OnUpgradesChanged?.Invoke();
            return true;
        }

        public bool TryBuyDeepSanitizer()
        {
            LastFailureMessage = string.Empty;
            if (HygieneManager.Instance != null && HygieneManager.Instance.HygieneScore >= 99.5f)
            {
                LastFailureMessage = "Kebersihan dapur sudah 100%!";
                GameEvents.RaisePlaySfx("error");
                KitchenFeedback.Say(LastFailureMessage);
                return false;
            }
            if (!TrySpend(deepSanitizerPrice, countAsDailyExpense: true)) return false;

            HandHygiene.Wash();
            GameEvents.RaiseHygieneDelta(deepSanitizerHygieneBonus, "Sanitizer Menyeluruh");
            GameEvents.RaisePlaySfx("cash");
            KitchenFeedback.Say($"Dapur disterilkan menyeluruh! (+{deepSanitizerHygieneBonus:0} Kebersihan)");
            OnUpgradesChanged?.Invoke();
            return true;
        }

        bool TrySpend(int cost, bool countAsDailyExpense = true)
        {
            LastFailureMessage = string.Empty;
            var eco = PlayerEconomyBridge.Instance;
            if (eco == null)
            {
                eco = FindAnyObjectByType<PlayerEconomyBridge>();
                if (eco == null)
                    eco = gameObject.AddComponent<PlayerEconomyBridge>();
            }

            if (!eco.TrySpendMoney(cost, countAsDailyExpense))
            {
                LastFailureMessage = $"Uang tidak cukup! Butuh {CurrencyFormatter.FormatFull(cost)}.";
                GameEvents.RaisePlaySfx("error");
                KitchenFeedback.Say(LastFailureMessage);
                return false;
            }
            return true;
        }

        void ResolvePlayerReferences()
        {
            if (playerController == null) playerController = FindAnyObjectByType<PlayerFPSController>();
            if (playerInteractor == null) playerInteractor = FindAnyObjectByType<PlayerInteractor>();
            if (!baseRangeCaptured && playerInteractor != null)
            {
                baseInteractRange = playerInteractor.InteractRange;
                baseRangeCaptured = true;
            }
        }
    }
}
