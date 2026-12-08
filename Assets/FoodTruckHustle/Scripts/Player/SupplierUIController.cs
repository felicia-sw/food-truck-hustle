using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// Phone / Tablet Supplier &amp; Upgrade UI (PF_SupplierUI).
    /// Toggle via Player/Phone action (Tab or P). Spends money via PlayerEconomyBridge (Person 3's EconomyManager
    /// when present) and spawns delivered PF_SupplyBox_S / M / L prefabs at the delivery point.
    /// </summary>
    public class SupplierUIController : MonoBehaviour
    {
        [Header("Input & Player")]
        [SerializeField] InputActionAsset inputActions;
        [SerializeField] PlayerFPSController playerController;
        [SerializeField] UpgradeSystemController upgradeSystem;

        [Header("Delivery Prefabs & Spawn")]
        [SerializeField] GameObject supplyBoxSmallPrefab;
        [SerializeField] GameObject supplyBoxMediumPrefab;
        [SerializeField] GameObject supplyBoxLargePrefab;
        [SerializeField] Vector3 defaultDeliveryPosition = new Vector3(0.15f, 0.05f, 0.35f);
        [SerializeField] Transform deliveryPoint;

        [Header("Supplier Prices")]
        [SerializeField] int smallBoxPrice = 66000;
        [SerializeField] int mediumBoxPrice = 120000;
        [SerializeField] int largeBoxPrice = 168000;

        [Header("UI Wiring")]
        [SerializeField] GameObject phonePanel;
        [SerializeField] Text moneyText;
        [SerializeField] Text statusText;
        [SerializeField] GameObject supplierTabContent;
        [SerializeField] GameObject upgradesTabContent;
        [SerializeField] Button supplierTabButton;
        [SerializeField] Button upgradesTabButton;
        [SerializeField] Button closeButton;

        [Header("Supplier Order Buttons")]
        [SerializeField] Button buySmallBoxButton;
        [SerializeField] Button buyMediumBoxButton;
        [SerializeField] Button buyLargeBoxButton;

        [Header("Upgrade Buttons")]
        [SerializeField] Button cleanExteriorButton;
        [SerializeField] Text cleanExteriorLabel;
        [SerializeField] Button speedBootsButton;
        [SerializeField] Text speedBootsLabel;
        [SerializeField] Button extendedReachButton;
        [SerializeField] Text extendedReachLabel;
        [SerializeField] Button deepSanitizerButton;
        [SerializeField] Text deepSanitizerLabel;

        InputAction phoneAction;
        InputAction pauseAction;
        GameState currentState = GameState.Prep;
        bool isOpen;
        int deliveredCount;

        public static SupplierUIController Instance { get; private set; }

        public bool IsOpen => isOpen;

        void Awake()
        {
            Instance = this;
            if (inputActions != null)
            {
                var playerMap = inputActions.FindActionMap("Player", true);
                phoneAction = playerMap.FindAction("Phone", false);
                pauseAction = playerMap.FindAction("Pause", false);
            }

            WireButtons();
        }

        void OnEnable()
        {
            phoneAction?.Enable();
            pauseAction?.Enable();
            GameEvents.OnMoneyChanged += UpdateMoneyUI;
            GameEvents.OnGameStateChanged += OnGameStateChanged;
            GameEvents.OnHygieneChanged += HandleHygieneChanged;
            if (upgradeSystem != null)
            {
                upgradeSystem.OnUpgradesChanged -= RefreshUpgradeButtons;
                upgradeSystem.OnUpgradesChanged += RefreshUpgradeButtons;
            }
        }

        void OnDisable()
        {
            phoneAction?.Disable();
            pauseAction?.Disable();
            GameEvents.OnMoneyChanged -= UpdateMoneyUI;
            GameEvents.OnGameStateChanged -= OnGameStateChanged;
            GameEvents.OnHygieneChanged -= HandleHygieneChanged;
            if (upgradeSystem != null)
                upgradeSystem.OnUpgradesChanged -= RefreshUpgradeButtons;
        }

        void HandleHygieneChanged(float _)
        {
            if (isOpen) RefreshUpgradeButtons();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            if (playerController == null) playerController = FindAnyObjectByType<PlayerFPSController>();
            if (upgradeSystem == null) upgradeSystem = FindAnyObjectByType<UpgradeSystemController>();
            if (upgradeSystem != null)
            {
                upgradeSystem.OnUpgradesChanged -= RefreshUpgradeButtons;
                upgradeSystem.OnUpgradesChanged += RefreshUpgradeButtons;
            }

            int initialMoney = PlayerEconomyBridge.Instance != null ? PlayerEconomyBridge.Instance.Balance : 600000;
            UpdateMoneyUI(initialMoney);
            RefreshSupplierBoxLabels();
            ShowSupplierTab();
            RefreshUpgradeButtons();
            SetOpen(false);
        }

        void RefreshSupplierBoxLabels()
        {
            SetButtonLabel(buySmallBoxButton, $"Kardus Kecil (2 Ayam)  -  {CurrencyFormatter.FormatFull(smallBoxPrice)}");
            SetButtonLabel(buyMediumBoxButton, $"Kardus Sedang (4 Ayam)  -  {CurrencyFormatter.FormatFull(mediumBoxPrice)}");
            SetButtonLabel(buyLargeBoxButton, $"Kardus Besar (6 Ayam)  -  {CurrencyFormatter.FormatFull(largeBoxPrice)}");
        }

        static void SetButtonLabel(Button btn, string text)
        {
            if (btn == null) return;
            var lbl = btn.GetComponentInChildren<Text>(true);
            if (lbl != null) lbl.text = text;
        }

        void Update()
        {
            if (currentState != GameState.Prep && currentState != GameState.Open) return;

            if (phoneAction != null && phoneAction.WasPressedThisFrame())
            {
                SetOpen(!isOpen);
            }
            else if (isOpen && GameManager.Instance == null && pauseAction != null && pauseAction.WasPressedThisFrame())
            {
                SetOpen(false);
            }
        }

        public void SetOpen(bool open)
        {
            isOpen = open;
            if (phonePanel != null) phonePanel.SetActive(isOpen);
            if (playerController == null) playerController = FindAnyObjectByType<PlayerFPSController>();
            if (playerController != null) playerController.SetUIModalOpen(isOpen);

            if (isOpen)
            {
                if (PlayerEconomyBridge.Instance != null)
                    UpdateMoneyUI(PlayerEconomyBridge.Instance.Balance);
                RefreshUpgradeButtons();
                GameEvents.RaisePlaySfx("click");
            }
        }

        public void ShowSupplierTab()
        {
            if (supplierTabContent != null) supplierTabContent.SetActive(true);
            if (upgradesTabContent != null) upgradesTabContent.SetActive(false);
            GameEvents.RaisePlaySfx("click");
        }

        public void ShowUpgradesTab()
        {
            if (supplierTabContent != null) supplierTabContent.SetActive(false);
            if (upgradesTabContent != null) upgradesTabContent.SetActive(true);
            RefreshUpgradeButtons();
            GameEvents.RaisePlaySfx("click");
        }

        public void OrderSmallBox() => TryOrderBox(supplyBoxSmallPrefab, smallBoxPrice, "Kardus Kecil (2x Ayam Utuh)");
        public void OrderMediumBox() => TryOrderBox(supplyBoxMediumPrefab, mediumBoxPrice, "Kardus Sedang (4x Ayam Utuh)");
        public void OrderLargeBox() => TryOrderBox(supplyBoxLargePrefab, largeBoxPrice, "Kardus Besar (6x Ayam Utuh)");

        void TryOrderBox(GameObject prefab, int cost, string label)
        {
            if (prefab == null)
            {
                SetStatus("Prefab kardus belum diatur!");
                return;
            }

            Vector3 basePos = deliveryPoint != null ? deliveryPoint.position : defaultDeliveryPosition;
            if (!TryFindFreeDeliveryPosition(prefab, basePos, out Vector3 spawnPos))
            {
                GameEvents.RaisePlaySfx("error");
                SetStatus("Area pengiriman penuh! Bongkar atau buang kardus dulu.");
                KitchenFeedback.Say("Area pengiriman penuh! Bongkar atau buang kardus dulu.");
                return;
            }

            var eco = PlayerEconomyBridge.Instance ?? FindAnyObjectByType<PlayerEconomyBridge>();
            if (eco == null) eco = gameObject.AddComponent<PlayerEconomyBridge>();

            if (!eco.TrySpendMoney(cost))
            {
                GameEvents.RaisePlaySfx("error");
                SetStatus($"Uang tidak cukup untuk {label} ({CurrencyFormatter.FormatFull(cost)})");
                return;
            }

            deliveredCount++;
            var box = Instantiate(prefab, spawnPos, Quaternion.identity);
            box.name = $"{prefab.name}_{deliveredCount}";

            GameEvents.RaisePlaySfx("cash");
            SetStatus($"{label} terkirim (-{CurrencyFormatter.FormatFull(cost)})");
            KitchenFeedback.Say($"Stok terkirim: {label}");
        }

        /// <summary>
        /// Finds a non-overlapping floor spot near <paramref name="basePos"/> sized to the prefab's BoxCollider
        /// so multiple S/M/L deliveries never clip into each other, walls, counters, or the player.
        /// Falls back to a clean 2nd-tier stack on top of a sealed box before rejecting when full.
        /// </summary>
        bool TryFindFreeDeliveryPosition(GameObject prefab, Vector3 basePos, out Vector3 result)
        {
            GetBoxColliderMetrics(prefab, out Vector3 size, out Vector3 center);
            float pad = 0.05f;
            float stepX = size.x + pad;
            float stepZ = size.z + pad;
            Vector3 halfExtents = new Vector3(size.x * 0.5f + 0.02f, Mathf.Max(0.08f, size.y * 0.45f), size.z * 0.5f + 0.02f);

            // 1. Search candidate floor slots in expanding distance order from basePos (reuses cleared slots).
            // Half-box steps so a large box can slot into gaps a whole-box grid misses (the gap between the sink
            // and the prep table), and slots behind a wall are rejected (see IsWallBetween).
            float halfStepX = stepX * 0.5f, halfStepZ = stepZ * 0.5f;
            var candidates = new System.Collections.Generic.List<Vector3>(289);
            for (int gz = -8; gz <= 8; gz++)
            {
                for (int gx = -8; gx <= 8; gx++)
                {
                    Vector3 pos = basePos + new Vector3(gx * halfStepX, 0.01f, gz * halfStepZ);
                    if ((pos - basePos).sqrMagnitude <= 2.2f * 2.2f)
                        candidates.Add(pos);
                }
            }
            candidates.Sort((a, b) => (a - basePos).sqrMagnitude.CompareTo((b - basePos).sqrMagnitude));

            for (int i = 0; i < candidates.Count; i++)
            {
                if (IsDeliverySpotClear(candidates[i], center, halfExtents, basePos.y)
                    && !IsWallBetween(basePos, candidates[i]))
                {
                    result = candidates[i];
                    return true;
                }
            }

            // 2. Fallback: stack cleanly on top of an existing sealed box (max height <= basePos.y + 0.95m).
            var existingBoxes = FindObjectsByType<SupplyBoxInteractable>();
            for (int i = 0; i < existingBoxes.Length; i++)
            {
                var existing = existingBoxes[i];
                if (existing == null || existing.IsUnpacked) continue;
                var existingCol = existing.GetComponentInChildren<BoxCollider>();
                if (existingCol == null || !existingCol.enabled) continue;

                // Only stack on a box at least as wide so it doesn't overhang awkwardly.
                Bounds eb = existingCol.bounds;
                if (eb.size.x + 0.04f < size.x || eb.size.z + 0.04f < size.z) continue;
                if (eb.max.y + size.y > basePos.y + 0.95f) continue;

                float bottomOffset = center.y - size.y * 0.5f;
                Vector3 stackedPos = new Vector3(eb.center.x, eb.max.y - bottomOffset + 0.005f, eb.center.z);
                if (IsDeliverySpotClear(stackedPos, center, halfExtents, eb.max.y + 0.01f, existing.transform))
                {
                    result = stackedPos;
                    return true;
                }
            }

            result = basePos;
            return false;
        }

        static void GetBoxColliderMetrics(GameObject prefab, out Vector3 size, out Vector3 center)
        {
            var col = prefab.GetComponentInChildren<BoxCollider>(true);
            if (col != null)
            {
                Vector3 scale = col.transform.lossyScale;
                size = new Vector3(
                    Mathf.Abs(col.size.x * scale.x),
                    Mathf.Abs(col.size.y * scale.y),
                    Mathf.Abs(col.size.z * scale.z));
                center = Vector3.Scale(col.center, scale);
                return;
            }
            size = new Vector3(0.36f, 0.28f, 0.36f);
            center = new Vector3(0f, 0.14f, 0f);
        }

        /// <summary>
        /// True when a wall/counter stands between the delivery point and a candidate slot, so a box would land
        /// outside the truck (e.g. the large box behind Wall_Left_PrepFridge). Other supply boxes don't count.
        /// </summary>
        static bool IsWallBetween(Vector3 basePos, Vector3 candidate)
        {
            Vector3 from = basePos + Vector3.up * 0.25f;
            Vector3 to = candidate + Vector3.up * 0.25f;
            Vector3 dir = to - from;
            float dist = dir.magnitude;
            if (dist < 0.01f) return false;
            var hits = Physics.RaycastAll(from, dir / dist, dist, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                if (h.collider == null) continue;
                if (h.collider.GetComponentInParent<SupplyBoxInteractable>() != null) continue;
                return true;
            }
            return false;
        }

        static bool IsDeliverySpotClear(Vector3 spawnPos, Vector3 colliderCenter, Vector3 halfExtents, float floorY, Transform ignoreRoot = null)
        {
            // Lift check box slightly above the supporting surface so the floor/lower box isn't counted as an obstruction.
            Vector3 checkCenter = spawnPos + colliderCenter + Vector3.up * 0.03f;
            var hits = Physics.OverlapBox(checkCenter, halfExtents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                if (h == null) continue;
                if (ignoreRoot != null && h.transform.IsChildOf(ignoreRoot)) continue;

                // Ignore the floor surface underneath the box.
                if (h.bounds.max.y <= floorY + 0.04f) continue;

                return false;
            }
            return true;
        }

        void WireButtons()
        {
            if (supplierTabButton != null) supplierTabButton.onClick.AddListener(ShowSupplierTab);
            if (upgradesTabButton != null) upgradesTabButton.onClick.AddListener(ShowUpgradesTab);
            if (closeButton != null) closeButton.onClick.AddListener(() => SetOpen(false));

            if (buySmallBoxButton != null) buySmallBoxButton.onClick.AddListener(OrderSmallBox);
            if (buyMediumBoxButton != null) buyMediumBoxButton.onClick.AddListener(OrderMediumBox);
            if (buyLargeBoxButton != null) buyLargeBoxButton.onClick.AddListener(OrderLargeBox);

            if (cleanExteriorButton != null)
                cleanExteriorButton.onClick.AddListener(() =>
                {
                    if (upgradeSystem == null) return;
                    if (upgradeSystem.TryBuyCleanExterior())
                        SetStatus("Eksterior Truk Dibersihkan! (+15 Kebersihan & Tip)");
                    else
                        SetStatus(upgradeSystem.LastFailureMessage);
                });

            if (speedBootsButton != null)
                speedBootsButton.onClick.AddListener(() =>
                {
                    if (upgradeSystem == null) return;
                    if (upgradeSystem.TryBuySpeedBoots())
                        SetStatus("Sepatu Koki Terpasang (+25% kecepatan)");
                    else
                        SetStatus(upgradeSystem.LastFailureMessage);
                });

            if (extendedReachButton != null)
                extendedReachButton.onClick.AddListener(() =>
                {
                    if (upgradeSystem == null) return;
                    if (upgradeSystem.TryBuyExtendedReach())
                        SetStatus("Penjepit Panjang Terbuka (3.5m)");
                    else
                        SetStatus(upgradeSystem.LastFailureMessage);
                });

            if (deepSanitizerButton != null)
                deepSanitizerButton.onClick.AddListener(() =>
                {
                    if (upgradeSystem == null) return;
                    if (upgradeSystem.TryBuyDeepSanitizer())
                        SetStatus("Sanitizer Menyeluruh Digunakan (+25 Kebersihan)");
                    else
                        SetStatus(upgradeSystem.LastFailureMessage);
                });
        }

        void RefreshUpgradeButtons()
        {
            if (upgradeSystem == null) return;

            if (cleanExteriorButton != null) cleanExteriorButton.interactable = !upgradeSystem.IsTruckExteriorClean;
            if (cleanExteriorLabel != null)
                cleanExteriorLabel.text = upgradeSystem.IsTruckExteriorClean
                    ? "Bersihkan Eksterior Truk  [DIMILIKI]"
                    : $"Bersihkan Eksterior Truk (+15 Kebersihan & Tip)  -  {CurrencyFormatter.FormatFull(upgradeSystem.CleanExteriorPrice)}";

            if (speedBootsButton != null) speedBootsButton.interactable = !upgradeSystem.HasSpeedBoots;
            if (speedBootsLabel != null)
                speedBootsLabel.text = upgradeSystem.HasSpeedBoots
                    ? "Sepatu Koki Anti-Selip (+25% Kecepatan)  [DIMILIKI]"
                    : $"Sepatu Koki Anti-Selip (+25% Kecepatan)  -  {CurrencyFormatter.FormatFull(upgradeSystem.SpeedBootsPrice)}";

            if (extendedReachButton != null) extendedReachButton.interactable = !upgradeSystem.HasExtendedReach;
            if (extendedReachLabel != null)
                extendedReachLabel.text = upgradeSystem.HasExtendedReach
                    ? "Penjepit Jangkauan Panjang (3.5m)  [DIMILIKI]"
                    : $"Penjepit Jangkauan Panjang (3.5m)  -  {CurrencyFormatter.FormatFull(upgradeSystem.ExtendedReachPrice)}";

            bool alreadyFullHygiene = HygieneManager.Instance != null && HygieneManager.Instance.HygieneScore >= 99.5f;
            if (deepSanitizerButton != null) deepSanitizerButton.interactable = !alreadyFullHygiene;
            if (deepSanitizerLabel != null)
                deepSanitizerLabel.text = alreadyFullHygiene
                    ? "Sanitizer Pembersih Menyeluruh  [KEBERSIHAN 100%]"
                    : $"Sanitizer Pembersih Menyeluruh (+25 Kebersihan)  -  {CurrencyFormatter.FormatFull(upgradeSystem.DeepSanitizerPrice)}";
        }

        void OnGameStateChanged(GameState state)
        {
            currentState = state;
            if (state != GameState.Prep && state != GameState.Open && isOpen)
                SetOpen(false);
        }

        void UpdateMoneyUI(int total)
        {
            if (moneyText != null)
                moneyText.text = $"Saldo: {CurrencyFormatter.FormatFull(total)}";
        }

        void SetStatus(string msg)
        {
            if (statusText != null)
                statusText.text = msg;
        }
    }
}
