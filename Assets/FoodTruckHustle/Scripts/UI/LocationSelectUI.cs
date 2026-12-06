using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// Overcooked-style regional map where the player drives a mini Food Truck icon across
    /// Indonesian cities (Jakarta, Bandung, Yogyakarta, Surabaya) using WASD/Arrows or clicking pins.
    /// Approaching a city highlights its popular menu so the player can plan ingredient purchases.
    /// </summary>
    public class LocationSelectUI : MonoBehaviour
    {
        [SerializeField] RectTransform mapArea;
        [SerializeField] RectTransform foodTruckMarker;
        [SerializeField] Text headerText;
        [SerializeField] Text cityInfoText;
        [SerializeField] Button confirmCityButton;
        [SerializeField] Button[] cityPinButtons;
        [SerializeField] float truckDriveSpeed = 340f;

        DistrictOption[] districts;
        int selectedIndex;
        bool autoDriving;
        Vector2 autoDriveTarget;

        public void Configure(
            RectTransform map, RectTransform truck, Text header, Text info,
            Button confirmBtn, Button[] pins)
        {
            mapArea = map;
            foodTruckMarker = truck;
            headerText = header;
            cityInfoText = info;
            confirmCityButton = confirmBtn;
            cityPinButtons = pins;
        }

        void Awake()
        {
            districts = DistrictOption.DefaultDistricts;
            if (confirmCityButton != null)
                confirmCityButton.onClick.AddListener(OnConfirmSelectedCity);

            if (cityPinButtons != null)
            {
                for (int i = 0; i < cityPinButtons.Length && i < districts.Length; i++)
                {
                    int idx = i;
                    if (cityPinButtons[i] != null)
                        cityPinButtons[i].onClick.AddListener(() => DriveToCity(idx));
                }
            }
        }

        public void OpenForNextDay()
        {
            districts = DistrictOption.DefaultDistricts;
            gameObject.SetActive(true);
            autoDriving = false;

            int nextDay = GameManager.Instance != null ? GameManager.Instance.CurrentDay + 1 : 2;
            if (headerText != null)
                headerText.text = $"PILIH WILAYAH JUALAN — HARI KE-{nextDay}  (WASD / Klik Kota)";

            selectedIndex = 0;
            if (foodTruckMarker != null && mapArea != null)
                foodTruckMarker.anchoredPosition = NormalizedToMapLocal(districts[0].mapNormalizedPos);

            RefreshCityInfo();
        }

        void Update()
        {
            if (!gameObject.activeInHierarchy || foodTruckMarker == null || mapArea == null) return;

            Vector2 moveInput = ReadMoveInput();
            if (moveInput.sqrMagnitude > 0.01f)
            {
                autoDriving = false;
                MoveTruck(moveInput.normalized * (truckDriveSpeed * Time.unscaledDeltaTime));
            }
            else if (autoDriving)
            {
                Vector2 diff = autoDriveTarget - foodTruckMarker.anchoredPosition;
                float step = truckDriveSpeed * 1.35f * Time.unscaledDeltaTime;
                if (diff.magnitude <= step)
                {
                    foodTruckMarker.anchoredPosition = autoDriveTarget;
                    autoDriving = false;
                }
                else
                {
                    MoveTruck(diff.normalized * step);
                }
            }

            UpdateNearestCity();

            var kb = Keyboard.current;
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                OnConfirmSelectedCity();
        }

        Vector2 ReadMoveInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return Vector2.zero;
            float x = 0f, y = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
            return new Vector2(x, y);
        }

        void MoveTruck(Vector2 delta)
        {
            Rect r = mapArea.rect;
            Vector2 pos = foodTruckMarker.anchoredPosition + delta;
            pos.x = Mathf.Clamp(pos.x, r.xMin + 32f, r.xMax - 32f);
            pos.y = Mathf.Clamp(pos.y, r.yMin + 32f, r.yMax - 32f);
            foodTruckMarker.anchoredPosition = pos;

            if (delta.sqrMagnitude > 0.001f)
            {
                float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
                foodTruckMarker.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        void DriveToCity(int index)
        {
            if (districts == null || index < 0 || index >= districts.Length || mapArea == null) return;
            GameEvents.RaisePlaySfx("click");
            autoDriveTarget = NormalizedToMapLocal(districts[index].mapNormalizedPos);
            autoDriving = true;
            selectedIndex = index;
            RefreshCityInfo();
        }

        void UpdateNearestCity()
        {
            if (districts == null || districts.Length == 0) return;
            int nearest = selectedIndex;
            float bestDist = float.MaxValue;
            for (int i = 0; i < districts.Length; i++)
            {
                float d = Vector2.Distance(foodTruckMarker.anchoredPosition, NormalizedToMapLocal(districts[i].mapNormalizedPos));
                if (d < bestDist)
                {
                    bestDist = d;
                    nearest = i;
                }
            }

            if (nearest != selectedIndex)
            {
                selectedIndex = nearest;
                RefreshCityInfo();
            }
        }

        void RefreshCityInfo()
        {
            if (districts == null || selectedIndex < 0 || selectedIndex >= districts.Length) return;
            var d = districts[selectedIndex];
            int balance = EconomyManager.Instance != null ? EconomyManager.Instance.Balance : GameManager.InitialCapital;
            bool canAfford = balance >= d.rentCost;
            string rentStr = d.rentCost > 0 ? $"Sewa Lapak: {CurrencyFormatter.FormatFull(d.rentCost)}" : "Sewa Lapak: GRATIS";

            if (cityInfoText != null)
            {
                string histLine;
                if (GameManager.TryGetCityHistory(d.districtId, out var h))
                {
                    histLine = $"Riwayat ({h.visits}x): Omzet {CurrencyFormatter.FormatFull(h.lastRevenue)} | Laba {CurrencyFormatter.FormatSignedFull(h.lastProfit)} | Rekor {CurrencyFormatter.FormatSignedFull(h.bestProfit)}";
                }
                else
                {
                    histLine = "Belum ada catatan jualan di kota ini. Coba mangkal untuk lihat hasilnya.";
                }
                cityInfoText.text = $"{d.displayName.ToUpperInvariant()}  •  {rentStr}\n{histLine}";
            }

            if (confirmCityButton != null)
                confirmCityButton.interactable = canAfford;
        }

        void OnConfirmSelectedCity()
        {
            if (districts == null || selectedIndex < 0 || selectedIndex >= districts.Length) return;
            var d = districts[selectedIndex];
            int balance = EconomyManager.Instance != null ? EconomyManager.Instance.Balance : GameManager.InitialCapital;
            if (balance < d.rentCost)
            {
                GameEvents.RaisePlaySfx("error");
                return;
            }

            GameEvents.RaisePlaySfx("open");
            gameObject.SetActive(false);
            GameManager.Instance?.SelectDistrictAndStartNextDay(d);
        }

        Vector2 NormalizedToMapLocal(Vector2 norm)
        {
            Rect r = mapArea.rect;
            return new Vector2(
                Mathf.Lerp(r.xMin + 56f, r.xMax - 56f, norm.x),
                Mathf.Lerp(r.yMin + 46f, r.yMax - 46f, norm.y));
        }
    }
}
