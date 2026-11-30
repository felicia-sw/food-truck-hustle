using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// Main Menu with keyboard/gamepad auto-focus, Settings sub-panel (Master Volume, HUD Scale, Colorblind Mode).
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [SerializeField] Button playButton;
        [SerializeField] Button settingsButton;
        [SerializeField] Button quitButton;
        [SerializeField] GameObject settingsSubPanel;
        [SerializeField] Slider volumeSlider;
        [SerializeField] Slider hudScaleSlider;
        [SerializeField] Toggle colorblindToggle;

        public void Configure(
            Button play, Button settings, Button quit, GameObject settingsPanel,
            Slider volume, Slider hudScale = null, Toggle colorblind = null)
        {
            playButton = play;
            settingsButton = settings;
            quitButton = quit;
            settingsSubPanel = settingsPanel;
            volumeSlider = volume;
            hudScaleSlider = hudScale;
            colorblindToggle = colorblind;
        }

        void Awake()
        {
            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(OnSettingsClicked);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuitClicked);
            if (volumeSlider != null) volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
            if (hudScaleSlider != null) hudScaleSlider.onValueChanged.AddListener(OnHudScaleChanged);
            if (colorblindToggle != null) colorblindToggle.onValueChanged.AddListener(OnColorblindChanged);
        }

        void OnEnable()
        {
            if (settingsSubPanel != null) settingsSubPanel.SetActive(false);
            if (volumeSlider != null && AudioManager.Instance != null)
                volumeSlider.SetValueWithoutNotify(AudioManager.Instance.MasterVolume);
            if (hudScaleSlider != null && HUDController.Instance != null)
                hudScaleSlider.SetValueWithoutNotify(HUDController.Instance.HudScale);
            if (colorblindToggle != null && HUDController.Instance != null)
                colorblindToggle.SetIsOnWithoutNotify(HUDController.Instance.ColorblindMode);

            if (playButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(playButton.gameObject);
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

        public void OnHudScaleChanged(float value)
        {
            if (HUDController.Instance != null)
                HUDController.Instance.HudScale = value;
        }

        public void OnColorblindChanged(bool enabled)
        {
            if (HUDController.Instance != null)
                HUDController.Instance.ColorblindMode = enabled;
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
