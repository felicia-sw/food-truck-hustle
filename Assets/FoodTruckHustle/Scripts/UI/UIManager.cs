using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Coordinates visibility of MainMenu, In-Game HUD, PauseMenu, DailyRecap, and DayFailedStory panels
    /// in response to GameEvents.OnGameStateChanged.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [SerializeField] GameObject mainMenuPanel;
        [SerializeField] GameObject hudPanel;
        [SerializeField] GameObject pausePanel;
        [SerializeField] GameObject dailyRecapPanel;
        [SerializeField] GameObject locationSelectPanel;
        [SerializeField] GameObject dayFailedPanel;
        [SerializeField] DailyRecapUI dailyRecapUI;
        [SerializeField] DayFailedStoryUI dayFailedUI;

        public void Configure(
            GameObject mainMenu,
            GameObject hud,
            GameObject pause,
            GameObject recap,
            DailyRecapUI recapUI,
            GameObject locationSelect = null,
            GameObject dayFailed = null,
            DayFailedStoryUI failUI = null)
        {
            mainMenuPanel = mainMenu;
            hudPanel = hud;
            pausePanel = pause;
            dailyRecapPanel = recap;
            dailyRecapUI = recapUI;
            locationSelectPanel = locationSelect;
            dayFailedPanel = dayFailed;
            dayFailedUI = failUI;
        }

        void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
        }

        void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
        }

        void Start()
        {
            if (GameManager.Instance != null)
                HandleGameStateChanged(GameManager.Instance.CurrentState);
        }

        void HandleGameStateChanged(GameState state)
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(state == GameState.MainMenu);
            if (hudPanel != null) hudPanel.SetActive(state == GameState.Prep || state == GameState.Open || state == GameState.Paused);
            if (pausePanel != null) pausePanel.SetActive(state == GameState.Paused);
            if (locationSelectPanel != null && state != GameState.DayEnd)
                locationSelectPanel.SetActive(false);
            if (dailyRecapPanel != null)
            {
                bool showRecap = state == GameState.DayEnd;
                dailyRecapPanel.SetActive(showRecap);
                if (showRecap && dailyRecapUI != null && GameManager.Instance != null)
                    dailyRecapUI.Show(GameManager.Instance.LastRecap);
            }
            if (dayFailedPanel != null)
            {
                bool showFailed = state == GameState.DayFailed;
                dayFailedPanel.SetActive(showFailed);
                if (showFailed && dayFailedUI != null && GameManager.Instance != null)
                    dayFailedUI.Show(GameManager.Instance.LastRecap);
            }
        }
    }
}
