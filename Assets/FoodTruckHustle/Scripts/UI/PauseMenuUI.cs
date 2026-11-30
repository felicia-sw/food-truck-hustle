using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// Pause menu with keyboard/gamepad focus, live accessibility toggles (Volume, Colorblind Mode),
    /// and a confirmation prompt before returning to Main Menu.
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        [SerializeField] Button resumeButton;
        [SerializeField] Button restartDayButton;
        [SerializeField] Button mainMenuButton;
        [SerializeField] Slider volumeSlider;
        [SerializeField] Toggle colorblindToggle;
        [SerializeField] GameObject confirmQuitPanel;
        [SerializeField] Button confirmYesButton;
        [SerializeField] Button confirmNoButton;

        public void Configure(
            Button resume, Button restartDay, Button mainMenu, Slider volume,
            Toggle colorblind = null, GameObject confirmPanel = null, Button confirmYes = null, Button confirmNo = null)
        {
            resumeButton = resume;
            restartDayButton = restartDay;
            mainMenuButton = mainMenu;
            volumeSlider = volume;
            colorblindToggle = colorblind;
            confirmQuitPanel = confirmPanel;
            confirmYesButton = confirmYes;
            confirmNoButton = confirmNo;
        }

        void Awake()
        {
            if (resumeButton != null) resumeButton.onClick.AddListener(OnResumeClicked);
            if (restartDayButton != null) restartDayButton.onClick.AddListener(OnRestartDayClicked);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(OnMainMenuClicked);
            if (volumeSlider != null) volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
            if (colorblindToggle != null) colorblindToggle.onValueChanged.AddListener(OnColorblindChanged);
            if (confirmYesButton != null) confirmYesButton.onClick.AddListener(OnConfirmMainMenuYes);
            if (confirmNoButton != null) confirmNoButton.onClick.AddListener(OnConfirmMainMenuNo);
        }

        void OnEnable()
        {
            if (confirmQuitPanel != null) confirmQuitPanel.SetActive(false);
            if (volumeSlider != null && AudioManager.Instance != null)
                volumeSlider.SetValueWithoutNotify(AudioManager.Instance.MasterVolume);
            if (colorblindToggle != null && HUDController.Instance != null)
                colorblindToggle.SetIsOnWithoutNotify(HUDController.Instance.ColorblindMode);

            if (resumeButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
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
            if (confirmQuitPanel != null)
            {
                confirmQuitPanel.SetActive(true);
                if (confirmNoButton != null && EventSystem.current != null)
                    EventSystem.current.SetSelectedGameObject(confirmNoButton.gameObject);
            }
            else
            {
                GameManager.Instance?.ReturnToMainMenu();
            }
        }

        public void OnConfirmMainMenuYes()
        {
            GameEvents.RaisePlaySfx("click");
            GameManager.Instance?.ReturnToMainMenu();
        }

        public void OnConfirmMainMenuNo()
        {
            GameEvents.RaisePlaySfx("click");
            if (confirmQuitPanel != null) confirmQuitPanel.SetActive(false);
            if (resumeButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
        }

        public void OnVolumeChanged(float value)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.MasterVolume = value;
        }

        public void OnColorblindChanged(bool enabled)
        {
            if (HUDController.Instance != null)
                HUDController.Instance.ColorblindMode = enabled;
        }
    }
}
