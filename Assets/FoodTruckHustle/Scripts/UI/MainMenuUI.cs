using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// Clean Main Menu with Play, Quit, and a compact corner Volume icon + slider (with mute toggle).
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [SerializeField] Button playButton;
        [SerializeField] Button quitButton;
        [SerializeField] Button muteButton;
        [SerializeField] Text muteIconText;
        [SerializeField] Slider volumeSlider;

        float volumeBeforeMute = 0.8f;

        public void Configure(Button play, Button quit, Button mute, Text muteIcon, Slider volume)
        {
            playButton = play;
            quitButton = quit;
            muteButton = mute;
            muteIconText = muteIcon;
            volumeSlider = volume;
        }

        void Awake()
        {
            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuitClicked);
            if (muteButton != null) muteButton.onClick.AddListener(OnMuteToggle);
            if (volumeSlider != null) volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        }

        void OnEnable()
        {
            float vol = AudioManager.Instance != null ? AudioManager.Instance.MasterVolume : GameSettings.MasterVolume;
            if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(vol);
            RefreshMuteIcon(vol);

            var board = transform.Find("MenuBoard") as RectTransform;
            if (board != null) StartCoroutine(UIJuiceAnimator.SlideIn(board, new Vector2(0f, 140f), 0.36f));
            if (playButton != null) StartCoroutine(UIJuiceAnimator.PopScale(playButton.GetComponent<RectTransform>(), 0.75f, 0.28f, 0.14f));
            if (quitButton != null) StartCoroutine(UIJuiceAnimator.PopScale(quitButton.GetComponent<RectTransform>(), 0.75f, 0.28f, 0.22f));

            if (playButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(playButton.gameObject);
        }

        public void OnPlayClicked()
        {
            GameEvents.RaisePlaySfx("click");
            if (Application.CanStreamedLevelBeLoaded("MapSelect"))
                GameManager.OpenMapSelect(isNewGame: true);
            else
                GameManager.Instance?.StartNewGame();
        }

        public void OnMuteToggle()
        {
            float cur = volumeSlider != null ? volumeSlider.value : GameSettings.MasterVolume;
            if (cur > 0.01f)
            {
                volumeBeforeMute = cur;
                SetVolume(0f);
            }
            else
            {
                SetVolume(volumeBeforeMute > 0.05f ? volumeBeforeMute : 0.8f);
            }
        }

        public void OnVolumeChanged(float value)
        {
            GameSettings.MasterVolume = value;
            RefreshMuteIcon(value);
        }

        void SetVolume(float value)
        {
            GameSettings.MasterVolume = value;
            if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(value);
            RefreshMuteIcon(value);
        }

        void RefreshMuteIcon(float vol)
        {
            if (muteIconText != null)
                muteIconText.text = vol <= 0.01f ? "MUTE" : "VOL";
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
