using UnityEngine;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>Pause menu toggled by ESC: Resume, Restart Day, Volume, and Main Menu.</summary>
    public class PauseMenuUI : MonoBehaviour
    {
        [SerializeField] Button resumeButton;
        [SerializeField] Button restartDayButton;
        [SerializeField] Button mainMenuButton;
        [SerializeField] Slider volumeSlider;

        public void Configure(Button resume, Button restartDay, Button mainMenu, Slider volume)
        {
            resumeButton = resume;
            restartDayButton = restartDay;
            mainMenuButton = mainMenu;
            volumeSlider = volume;
        }

        void Awake()
        {
            if (resumeButton != null) resumeButton.onClick.AddListener(OnResumeClicked);
            if (restartDayButton != null) restartDayButton.onClick.AddListener(OnRestartDayClicked);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(OnMainMenuClicked);
            if (volumeSlider != null) volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        }

        void OnEnable()
        {
            if (volumeSlider != null && AudioManager.Instance != null)
                volumeSlider.SetValueWithoutNotify(AudioManager.Instance.MasterVolume);
        }

        public void OnResumeClicked()
        {
            GameEvents.RaisePlaySfx("click");
            GameManager.Instance?.ResumeGame();
        }

        public void OnRestartDayClicked()
        {
            GameEvents.RaisePlaySfx("click");
            GameManager.Instance?.RestartDay();
        }

        public void OnMainMenuClicked()
        {
            GameEvents.RaisePlaySfx("click");
            GameManager.Instance?.ReturnToMainMenu();
        }

        public void OnVolumeChanged(float value)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.MasterVolume = value;
        }
    }
}
