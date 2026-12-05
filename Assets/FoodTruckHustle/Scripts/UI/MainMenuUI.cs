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
        [SerializeField] Button howToPlayButton;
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
            EnsureHowToPlayButton();
            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
            if (howToPlayButton != null) howToPlayButton.onClick.AddListener(OnHowToPlayClicked);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuitClicked);
            if (muteButton != null) muteButton.onClick.AddListener(OnMuteToggle);
            if (volumeSlider != null) volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        }

        void EnsureHowToPlayButton()
        {
            if (howToPlayButton != null || quitButton == null) return;

            var clone = Instantiate(quitButton.gameObject, quitButton.transform.parent);
            clone.name = "HowToPlayButton";
            howToPlayButton = clone.GetComponent<Button>();
            howToPlayButton.onClick = new Button.ButtonClickedEvent();

            var label = clone.GetComponentInChildren<Text>(true);
            if (label != null) label.text = "CARA MAIN / KONTROL";

            var img = clone.GetComponent<Image>();
            if (img != null) img.color = new Color(0.96f, 0.62f, 0.04f, 1f);
            if (label != null) label.color = new Color(0.23f, 0.14f, 0.08f, 1f);

            var playRt = playButton != null ? playButton.GetComponent<RectTransform>() : null;
            var quitRt = quitButton.GetComponent<RectTransform>();
            var helpRt = clone.GetComponent<RectTransform>();

            if (playRt != null && quitRt != null && helpRt != null)
            {
                float gap = Mathf.Max(64f, quitRt.sizeDelta.y + 14f);
                helpRt.anchoredPosition = quitRt.anchoredPosition;
                quitRt.anchoredPosition = new Vector2(quitRt.anchoredPosition.x, quitRt.anchoredPosition.y - gap);
            }
        }

        void OnEnable()
        {
            float vol = AudioManager.Instance != null ? AudioManager.Instance.MasterVolume : GameSettings.MasterVolume;
            if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(vol);
            RefreshMuteIcon(vol);

            var board = transform.Find("MenuBoard") as RectTransform;
            if (board != null) StartCoroutine(UIJuiceAnimator.SlideIn(board, new Vector2(0f, 140f), 0.36f));
            if (playButton != null) StartCoroutine(UIJuiceAnimator.PopScale(playButton.GetComponent<RectTransform>(), 0.75f, 0.28f, 0.14f));
            if (howToPlayButton != null) StartCoroutine(UIJuiceAnimator.PopScale(howToPlayButton.GetComponent<RectTransform>(), 0.75f, 0.28f, 0.18f));
            if (quitButton != null) StartCoroutine(UIJuiceAnimator.PopScale(quitButton.GetComponent<RectTransform>(), 0.75f, 0.28f, 0.22f));

            if (playButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(playButton.gameObject);
        }

        public void OnHowToPlayClicked()
        {
            GameEvents.RaisePlaySfx("click");
            HowToPlayModalUI.Show(transform.root);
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
