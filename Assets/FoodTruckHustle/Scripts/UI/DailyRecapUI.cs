using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// End-of-day thermal receipt summary with tilted Grade stamp and keyboard/gamepad auto-focus.
    /// </summary>
    public class DailyRecapUI : MonoBehaviour
    {
        [SerializeField] Text titleText;
        [SerializeField] Text summaryText;
        [SerializeField] Text gradeStampText;
        [SerializeField] Button nextDayButton;
        [SerializeField] Button mainMenuButton;

        public void Configure(Text title, Text summary, Button nextDay, Button mainMenu, Text gradeStamp = null)
        {
            titleText = title;
            summaryText = summary;
            nextDayButton = nextDay;
            mainMenuButton = mainMenu;
            gradeStampText = gradeStamp;
        }

        void Awake()
        {
            if (nextDayButton != null) nextDayButton.onClick.AddListener(OnNextDayClicked);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(OnMainMenuClicked);
        }

        void OnEnable()
        {
            if (nextDayButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(nextDayButton.gameObject);
        }

        public void Show(DailyRecapData recap)
        {
            if (titleText != null)
                titleText.text = $"REKAP HARI KE-{recap.dayNumber}";

            if (gradeStampText != null)
                gradeStampText.text = $"GRADE\n{recap.hygieneGrade}";

            if (summaryText != null)
            {
                string sign = recap.netProfit >= 0 ? "+" : "";
                summaryText.text =
                    $"Pendapatan Kotor : ${recap.totalRevenue} (Tip ${recap.totalTips})\n" +
                    $"Belanja Bahan    : -${recap.totalExpenses}\n" +
                    $"Laba Bersih      : {sign}${recap.netProfit}\n" +
                    $"Saldo Saat Ini   : ${recap.currentBalance}\n\n" +
                    $"Pelanggan Puas   : {recap.customersServed}\n" +
                    $"Pelanggan Marah  : {recap.customersLost}\n" +
                    $"Skor Hygiene     : {Mathf.RoundToInt(recap.finalHygiene)}% (Grade {recap.hygieneGrade})";
            }
        }

        public void OnNextDayClicked()
        {
            GameEvents.RaisePlaySfx("click");
            GameManager.Instance?.StartNextDay();
        }

        public void OnMainMenuClicked()
        {
            GameEvents.RaisePlaySfx("click");
            GameManager.Instance?.ReturnToMainMenu();
        }
    }
}
