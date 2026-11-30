using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// Post-recap district selector where the player chooses where to sell tomorrow.
    /// Each district highlights its most popular menu item, ingredient prep tip, crowd vibe, and rent.
    /// </summary>
    public class LocationSelectUI : MonoBehaviour
    {
        [SerializeField] Text headerText;
        [SerializeField] Button[] districtButtons;
        [SerializeField] Text[] districtLabels;

        DistrictOption[] districts;

        public void Configure(Text header, Button[] buttons, Text[] labels)
        {
            headerText = header;
            districtButtons = buttons;
            districtLabels = labels;
        }

        void Awake()
        {
            districts = DistrictOption.DefaultDistricts;
            if (districtButtons == null) return;

            for (int i = 0; i < districtButtons.Length && i < districts.Length; i++)
            {
                int index = i;
                if (districtButtons[i] != null)
                    districtButtons[i].onClick.AddListener(() => OnSelectDistrict(index));
            }
        }

        public void OpenForNextDay()
        {
            districts = DistrictOption.DefaultDistricts;
            gameObject.SetActive(true);

            int nextDay = GameManager.Instance != null ? GameManager.Instance.CurrentDay + 1 : 2;
            if (headerText != null)
                headerText.text = $"PILIH DAERAH JUALAN — HARI KE-{nextDay}";

            int balance = EconomyManager.Instance != null ? EconomyManager.Instance.Balance : 200;

            if (districtLabels != null)
            {
                for (int i = 0; i < districtLabels.Length && i < districts.Length; i++)
                {
                    var d = districts[i];
                    string rentStr = d.rentCost > 0 ? $"Sewa: ${d.rentCost}" : "Sewa: GRATIS";
                    if (districtLabels[i] != null)
                    {
                        districtLabels[i].text =
                            $"{d.displayName}\n" +
                            $"Populer: {d.popularMenuLabel}\n" +
                            $"{d.ingredientTip}\n" +
                            $"{d.trafficLabel}  •  {rentStr}";
                    }
                    if (districtButtons != null && i < districtButtons.Length && districtButtons[i] != null)
                        districtButtons[i].interactable = balance >= d.rentCost;
                }
            }

            if (districtButtons != null && districtButtons.Length > 0 && districtButtons[0] != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(districtButtons[0].gameObject);
        }

        void OnSelectDistrict(int index)
        {
            if (districts == null || index < 0 || index >= districts.Length) return;
            GameEvents.RaisePlaySfx("open");
            gameObject.SetActive(false);
            GameManager.Instance?.SelectDistrictAndStartNextDay(districts[index]);
        }
    }
}
