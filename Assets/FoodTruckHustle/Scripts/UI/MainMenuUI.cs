using UnityEngine;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>Main Menu panel with Play, Settings (master volume), and Quit actions.</summary>
    public class MainMenuUI : MonoBehaviour
    {
        [SerializeField] Button playButton;
        [SerializeField] Button settingsButton;
        [SerializeField] Button quitButton;
        [SerializeField] GameObject settingsSubPanel;
        [SerializeField] Slider volumeSlider;

        public void Configure(Button play, Button settings, Button quit, GameObject settingsPanel, Slider volume)
        {
            playButton = play;
            settingsButton = settings;
            quitButton = quit;
            settingsSubPanel = settingsPanel;
            volumeSlider = volume;
        }

        void Awake()
        {
            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(OnSettingsClicked);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuitClicked);
            if (volumeSlider != null) volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        }

        void OnEnable()
        {
            if (settingsSubPanel != null) settingsSubPanel.SetActive(false);
            if (volumeSlider != null && AudioManager.Instance != null)
                volumeSlider.SetValueWithoutNotify(AudioManager.Instance.MasterVolume);
        }

        public void OnPlayClicked()
        {
            GameEvents.RaisePlaySfx("click");
            GameManager.Instance?.StartNewGame();
        }

        public void OnSettingsClicked()
        {
            GameEvents.RaisePlaySfx("click");
            if (settingsSubPanel != null)
                settingsSubPanel.SetActive(!settingsSubPanel.activeSelf);
        }

        public void OnVolumeChanged(float value)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.MasterVolume = value;
        }

        public void OnQuitClicked()
        {
            GameEvents.RaisePlaySfx("click");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
