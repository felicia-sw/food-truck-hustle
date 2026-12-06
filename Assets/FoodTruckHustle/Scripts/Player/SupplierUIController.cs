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

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            if (playerController == null) playerController = FindAnyObjectByType<PlayerFPSController>();
            if (upgradeSystem == null) upgradeSystem = FindAnyObjectByType<UpgradeSystemController>();
            if (upgradeSystem != null)
                upgradeSystem.OnUpgradesChanged += RefreshUpgradeButtons;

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

            var eco = PlayerEconomyBridge.Instance ?? FindAnyObjectByType<PlayerEconomyBridge>();
            if (eco == null) eco = gameObject.AddComponent<PlayerEconomyBridge>();

            if (!eco.TrySpendMoney(cost))
            {
                GameEvents.RaisePlaySfx("error");
                SetStatus($"Uang tidak cukup untuk {label} ({CurrencyFormatter.FormatFull(cost)})");
                return;
            }

            Vector3 basePos = deliveryPoint != null ? deliveryPoint.position : defaultDeliveryPosition;
            // Offset slightly per delivery so stacked boxes remain easy to aim at.
            Vector3 offset = new Vector3((deliveredCount % 3 - 1) * 0.28f, 0.02f, (deliveredCount / 3 % 2) * 0.28f);
            deliveredCount++;

            var box = Instantiate(prefab, basePos + offset, Quaternion.identity);
            box.name = $"{prefab.name}_{deliveredCount}";

            GameEvents.RaisePlaySfx("cash");
            SetStatus($"{label} terkirim (-{CurrencyFormatter.FormatFull(cost)})");
            KitchenFeedback.Say($"Stok terkirim: {label}");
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
                        SetStatus("Eksterior Truk Dibersihkan!");
                });

            if (speedBootsButton != null)
                speedBootsButton.onClick.AddListener(() =>
                {
                    if (upgradeSystem != null && upgradeSystem.TryBuySpeedBoots())
                        SetStatus("Sepatu Koki Terpasang (+25% kecepatan)");
                });

            if (extendedReachButton != null)
                extendedReachButton.onClick.AddListener(() =>
                {
                    if (upgradeSystem != null && upgradeSystem.TryBuyExtendedReach())
                        SetStatus("Penjepit Panjang Terbuka");
                });

            if (deepSanitizerButton != null)
                deepSanitizerButton.onClick.AddListener(() =>
                {
                    if (upgradeSystem != null && upgradeSystem.TryBuyDeepSanitizer())
                        SetStatus("Sanitizer Menyeluruh Digunakan (+25 Kebersihan)");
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
