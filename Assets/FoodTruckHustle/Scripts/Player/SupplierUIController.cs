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
        [SerializeField] int smallBoxPrice = 22;
        [SerializeField] int mediumBoxPrice = 40;
        [SerializeField] int largeBoxPrice = 56;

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

        public bool IsOpen => isOpen;

        void Awake()
        {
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
        }

        void OnDisable()
        {
            phoneAction?.Disable();
            pauseAction?.Disable();
            GameEvents.OnMoneyChanged -= UpdateMoneyUI;
            GameEvents.OnGameStateChanged -= OnGameStateChanged;
            if (upgradeSystem != null)
                upgradeSystem.OnUpgradesChanged -= RefreshUpgradeButtons;
        }

        void Start()
        {
            if (playerController == null) playerController = FindAnyObjectByType<PlayerFPSController>();
            if (upgradeSystem == null) upgradeSystem = FindAnyObjectByType<UpgradeSystemController>();
            if (upgradeSystem != null)
                upgradeSystem.OnUpgradesChanged += RefreshUpgradeButtons;

            int initialMoney = PlayerEconomyBridge.Instance != null ? PlayerEconomyBridge.Instance.Balance : 200;
            UpdateMoneyUI(initialMoney);
            ShowSupplierTab();
            RefreshUpgradeButtons();
            SetOpen(false);
        }

        void Update()
        {
            if (currentState != GameState.Prep && currentState != GameState.Open) return;

            if (phoneAction != null && phoneAction.WasPressedThisFrame())
            {
                SetOpen(!isOpen);
            }
            else if (isOpen && pauseAction != null && pauseAction.WasPressedThisFrame())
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

        public void OrderSmallBox() => TryOrderBox(supplyBoxSmallPrefab, smallBoxPrice, "Small Box (2x Ayam Utuh)");
        public void OrderMediumBox() => TryOrderBox(supplyBoxMediumPrefab, mediumBoxPrice, "Medium Box (4x Ayam Utuh)");
        public void OrderLargeBox() => TryOrderBox(supplyBoxLargePrefab, largeBoxPrice, "Large Box (6x Ayam Utuh)");

        void TryOrderBox(GameObject prefab, int cost, string label)
        {
            if (prefab == null)
            {
                SetStatus("Box prefab not assigned!");
                return;
            }

            var eco = PlayerEconomyBridge.Instance ?? FindAnyObjectByType<PlayerEconomyBridge>();
            if (eco == null) eco = gameObject.AddComponent<PlayerEconomyBridge>();

            if (!eco.TrySpendMoney(cost))
            {
                GameEvents.RaisePlaySfx("error");
                SetStatus($"Not enough funds for {label} (${cost})");
                return;
            }

            Vector3 basePos = deliveryPoint != null ? deliveryPoint.position : defaultDeliveryPosition;
            // Offset slightly per delivery so stacked boxes remain easy to aim at.
            Vector3 offset = new Vector3((deliveredCount % 3 - 1) * 0.28f, 0.02f, (deliveredCount / 3 % 2) * 0.28f);
            deliveredCount++;

            var box = Instantiate(prefab, basePos + offset, Quaternion.identity);
            box.name = $"{prefab.name}_{deliveredCount}";

            GameEvents.RaisePlaySfx("cash");
            SetStatus($"Delivered {label} (-${cost})");
            KitchenFeedback.Say($"Supply delivered: {label}");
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
                    if (upgradeSystem != null && upgradeSystem.TryBuyCleanExterior())
                        SetStatus("Truck Exterior Cleaned!");
                });

            if (speedBootsButton != null)
                speedBootsButton.onClick.AddListener(() =>
                {
                    if (upgradeSystem != null && upgradeSystem.TryBuySpeedBoots())
                        SetStatus("Chef Boots Equipped (+25% speed)");
                });

            if (extendedReachButton != null)
                extendedReachButton.onClick.AddListener(() =>
                {
                    if (upgradeSystem != null && upgradeSystem.TryBuyExtendedReach())
                        SetStatus("Extended Reach Tongs Unlocked");
                });

            if (deepSanitizerButton != null)
                deepSanitizerButton.onClick.AddListener(() =>
                {
                    if (upgradeSystem != null && upgradeSystem.TryBuyDeepSanitizer())
                        SetStatus("Deep Sanitizer Applied (+25 Hygiene)");
                });
        }

        void RefreshUpgradeButtons()
        {
            if (upgradeSystem == null) return;

            if (cleanExteriorButton != null) cleanExteriorButton.interactable = !upgradeSystem.IsTruckExteriorClean;
            if (cleanExteriorLabel != null)
                cleanExteriorLabel.text = upgradeSystem.IsTruckExteriorClean
                    ? "Clean Truck Exterior  [OWNED]"
                    : $"Clean Truck Exterior (+15 Hygiene & Tips)  —  ${upgradeSystem.CleanExteriorPrice}";

            if (speedBootsButton != null) speedBootsButton.interactable = !upgradeSystem.HasSpeedBoots;
            if (speedBootsLabel != null)
                speedBootsLabel.text = upgradeSystem.HasSpeedBoots
                    ? "Non-Slip Chef Boots (+25% Speed)  [OWNED]"
                    : $"Non-Slip Chef Boots (+25% Speed)  —  ${upgradeSystem.SpeedBootsPrice}";

            if (extendedReachButton != null) extendedReachButton.interactable = !upgradeSystem.HasExtendedReach;
            if (extendedReachLabel != null)
                extendedReachLabel.text = upgradeSystem.HasExtendedReach
                    ? "Extended Reach Tongs (3.5m)  [OWNED]"
                    : $"Extended Reach Tongs (3.5m)  —  ${upgradeSystem.ExtendedReachPrice}";

            if (deepSanitizerLabel != null)
                deepSanitizerLabel.text = $"Deep-Clean Sanitizer (+25 Hygiene)  —  ${upgradeSystem.DeepSanitizerPrice}";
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
                moneyText.text = $"Balance: ${total}";
        }

        void SetStatus(string msg)
        {
            if (statusText != null)
                statusText.text = msg;
        }
    }
}
