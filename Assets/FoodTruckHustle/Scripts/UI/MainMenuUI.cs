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
        [SerializeField] Button continueButton;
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
            EnsureExtraButtons();
            if (continueButton != null) continueButton.onClick.AddListener(OnContinueClicked);
            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
            if (howToPlayButton != null) howToPlayButton.onClick.AddListener(OnHowToPlayClicked);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuitClicked);
            if (muteButton != null) muteButton.onClick.AddListener(OnMuteToggle);
            if (volumeSlider != null) volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        }

        void EnsureExtraButtons()
        {
            if (continueButton == null && playButton != null)
            {
                var contClone = Instantiate(playButton.gameObject, playButton.transform.parent);
                contClone.name = "ContinueButton";
                continueButton = contClone.GetComponent<Button>();
                continueButton.onClick = new Button.ButtonClickedEvent();
                var contImg = contClone.GetComponent<Image>();
                if (contImg != null) contImg.color = new Color(0.18f, 0.55f, 0.28f, 1f);
            }

            if (howToPlayButton == null && quitButton != null)
            {
                var helpClone = Instantiate(quitButton.gameObject, quitButton.transform.parent);
                helpClone.name = "HowToPlayButton";
                howToPlayButton = helpClone.GetComponent<Button>();
                howToPlayButton.onClick = new Button.ButtonClickedEvent();

                var label = helpClone.GetComponentInChildren<Text>(true);
                if (label != null)
                {
                    label.text = "CARA MAIN / KONTROL";
                    label.color = new Color(0.23f, 0.14f, 0.08f, 1f);
                }

                var img = helpClone.GetComponent<Image>();
                if (img != null) img.color = new Color(0.96f, 0.62f, 0.04f, 1f);
            }
        }

        void RefreshContinueButtonLayout()
        {
            bool hasSave = SaveSystem.Load(out var save);
            if (continueButton != null)
            {
                continueButton.gameObject.SetActive(hasSave);
                if (hasSave)
                {
                    var lbl = continueButton.GetComponentInChildren<Text>(true);
                    if (lbl != null)
                        lbl.text = $"LANJUTKAN (HARI {save.currentDay}/{GameManager.MaxChallengeDays} • {CurrencyFormatter.FormatCompact(save.balance)})";
                }
            }

            var playLbl = playButton != null ? playButton.GetComponentInChildren<Text>(true) : null;
            if (playLbl != null)
                playLbl.text = hasSave ? "MULAI BARU" : "MULAI JUALAN";

            var board = transform.Find("MenuBoard") as RectTransform;
            var contRt = continueButton != null ? continueButton.GetComponent<RectTransform>() : null;
            var playRt = playButton != null ? playButton.GetComponent<RectTransform>() : null;
            var helpRt = howToPlayButton != null ? howToPlayButton.GetComponent<RectTransform>() : null;
            var quitRt = quitButton != null ? quitButton.GetComponent<RectTransform>() : null;

            const float topHeaderBottom = 174f; // Awning (42px) + Title (-64, h=110)
            float titleToFirstGap = hasSave ? 16f : 20f;
            const float buttonGap = 14f;
            const float bottomPadding = 44f;

            float btnH = (playRt != null && playRt.sizeDelta.y > 0f) ? playRt.sizeDelta.y : 68f;
            float step = btnH + buttonGap;
            int count = (hasSave && contRt != null ? 1 : 0)
                + (playRt != null ? 1 : 0)
                + (helpRt != null ? 1 : 0)
                + (quitRt != null ? 1 : 0);
            float totalHeight = topHeaderBottom + titleToFirstGap + (count * btnH) + (Mathf.Max(0, count - 1) * buttonGap) + bottomPadding;

            if (board != null)
                board.sizeDelta = new Vector2(board.sizeDelta.x, totalHeight);

            float y = (totalHeight * 0.5f) - topHeaderBottom - titleToFirstGap - (btnH * 0.5f);
            if (hasSave && contRt != null) { contRt.anchoredPosition = new Vector2(0f, y); y -= step; }
            if (playRt != null) { playRt.anchoredPosition = new Vector2(0f, y); y -= step; }
            if (helpRt != null) { helpRt.anchoredPosition = new Vector2(0f, y); y -= step; }
            if (quitRt != null) { quitRt.anchoredPosition = new Vector2(0f, y); }
        }

        void OnEnable()
        {
            RefreshContinueButtonLayout();

            float vol = AudioManager.Instance != null ? AudioManager.Instance.MasterVolume : GameSettings.MasterVolume;
            if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(vol);
            RefreshMuteIcon(vol);

            var board = transform.Find("MenuBoard") as RectTransform;
            if (board != null) StartCoroutine(UIJuiceAnimator.SlideIn(board, new Vector2(0f, 140f), 0.36f));
            if (continueButton != null && continueButton.gameObject.activeSelf)
                StartCoroutine(UIJuiceAnimator.PopScale(continueButton.GetComponent<RectTransform>(), 0.75f, 0.28f, 0.10f));
            if (playButton != null) StartCoroutine(UIJuiceAnimator.PopScale(playButton.GetComponent<RectTransform>(), 0.75f, 0.28f, 0.14f));
            if (howToPlayButton != null) StartCoroutine(UIJuiceAnimator.PopScale(howToPlayButton.GetComponent<RectTransform>(), 0.75f, 0.28f, 0.18f));
            if (quitButton != null) StartCoroutine(UIJuiceAnimator.PopScale(quitButton.GetComponent<RectTransform>(), 0.75f, 0.28f, 0.22f));

            var defaultFocus = (continueButton != null && continueButton.gameObject.activeSelf) ? continueButton : playButton;
            if (defaultFocus != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(defaultFocus.gameObject);
        }

        public void OnContinueClicked()
        {
            GameEvents.RaisePlaySfx("click");
            if (SaveSystem.Load(out var save) && save.needsCityPick && Application.CanStreamedLevelBeLoaded("MapSelect"))
            {
                GameManager.OpenMapSelectFromSave(save);
                return;
            }
            if (GameManager.Instance != null && !GameManager.Instance.LoadSavedGame())
                OnPlayClicked();
        }

        public void OnHowToPlayClicked()
        {
            GameEvents.RaisePlaySfx("click");
            HowToPlayModalUI.Show(transform.root);
        }

        public void OnPlayClicked()
        {
            if (StoryIntroOverlayUI.IsPlaying) return;
            GameEvents.RaisePlaySfx("click");

            void BeginNewRun()
            {
                if (Application.CanStreamedLevelBeLoaded("MapSelect"))
                    GameManager.OpenMapSelect(isNewGame: true);
                else
                    GameManager.Instance?.StartNewGame();
            }

            // Play the 4-beat Althaf prologue on New Game (can be skipped anytime via Skip button or ESC)
            StoryIntroOverlayUI.Play(BeginNewRun);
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
