using UnityEngine;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>End-of-day summary panel showing revenue, expenses, tips, customer counts, and hygiene grade.</summary>
    public class DailyRecapUI : MonoBehaviour
    {
        [SerializeField] Text titleText;
        [SerializeField] Text summaryText;
        [SerializeField] Button nextDayButton;
        [SerializeField] Button mainMenuButton;

        public void Configure(Text title, Text summary, Button nextDay, Button mainMenu)
        {
            titleText = title;
            summaryText = summary;
            nextDayButton = nextDay;
            mainMenuButton = mainMenu;
        }

        void Awake()
        {
            if (nextDayButton != null) nextDayButton.onClick.AddListener(OnNextDayClicked);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(OnMainMenuClicked);
        }

        public void Show(DailyRecapData recap)
        {
            if (titleText != null)
                titleText.text = $"REKAP HARI KE-{recap.dayNumber}";

            if (summaryText != null)
            {
                string sign = recap.netProfit >= 0 ? "+" : "";
                summaryText.text =
                    $"Pendapatan Kotor : ${recap.totalRevenue} (termasuk Tip ${recap.totalTips})\n" +
                    $"Pengeluaran      : -${recap.totalExpenses}\n" +
                    $"Laba Bersih      : {sign}${recap.netProfit}\n" +
                    $"Saldo Saat Ini   : ${recap.currentBalance}\n\n" +
                    $"Pelanggan Puas   : {recap.customersServed}\n" +
                    $"Pelanggan Kecewa : {recap.customersLost}\n" +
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
