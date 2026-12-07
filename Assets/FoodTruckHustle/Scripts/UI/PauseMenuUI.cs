using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// Clean Pause menu with Resume, Restart Day, Main Menu (+ confirmation dialog),
    /// and a compact corner Volume icon + slider (with mute toggle).
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        [SerializeField] Button resumeButton;
        [SerializeField] Button settingsButton;
        [SerializeField] Button saveLoadButton;
        [SerializeField] Button howToPlayButton;
        [SerializeField] Button restartDayButton;
        [SerializeField] Button mainMenuButton;
        [SerializeField] Button muteButton;
        [SerializeField] Text muteIconText;
        [SerializeField] Slider volumeSlider;
        [SerializeField] GameObject confirmQuitPanel;
        [SerializeField] Button confirmYesButton;
        [SerializeField] Button confirmNoButton;

        float volumeBeforeMute = 0.8f;

        public void Configure(
            Button resume, Button restartDay, Button mainMenu,
            Button mute, Text muteIcon, Slider volume,
            GameObject confirmPanel = null, Button confirmYes = null, Button confirmNo = null)
        {
            resumeButton = resume;
            restartDayButton = restartDay;
            mainMenuButton = mainMenu;
            muteButton = mute;
            muteIconText = muteIcon;
            volumeSlider = volume;
            confirmQuitPanel = confirmPanel;
            confirmYesButton = confirmYes;
            confirmNoButton = confirmNo;
        }

        void Awake()
        {
            EnsurePauseButtons();
            if (resumeButton != null) resumeButton.onClick.AddListener(OnResumeClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(OnSettingsClicked);
            if (saveLoadButton != null) saveLoadButton.onClick.AddListener(OnSaveLoadClicked);
            if (howToPlayButton != null) howToPlayButton.onClick.AddListener(OnHowToPlayClicked);
            if (restartDayButton != null) restartDayButton.onClick.AddListener(OnRestartDayClicked);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(OnMainMenuClicked);
            if (muteButton != null) muteButton.onClick.AddListener(OnMuteToggle);
            if (volumeSlider != null) volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
            if (confirmYesButton != null) confirmYesButton.onClick.AddListener(OnConfirmMainMenuYes);
            if (confirmNoButton != null) confirmNoButton.onClick.AddListener(OnConfirmMainMenuNo);
        }

        void EnsurePauseButtons()
        {
            if (restartDayButton == null) return;

            if (settingsButton == null)
            {
                var clone = Instantiate(restartDayButton.gameObject, restartDayButton.transform.parent);
                clone.name = "SettingsButton";
                settingsButton = clone.GetComponent<Button>();
                settingsButton.onClick = new Button.ButtonClickedEvent();
                var lbl = clone.GetComponentInChildren<Text>(true);
                if (lbl != null) { lbl.text = "PENGATURAN"; lbl.color = Color.white; }
                var img = clone.GetComponent<Image>();
                if (img != null) img.color = new Color(0.24f, 0.44f, 0.68f, 1f);
            }

            if (saveLoadButton == null)
            {
                var clone = Instantiate(restartDayButton.gameObject, restartDayButton.transform.parent);
                clone.name = "SaveLoadButton";
                saveLoadButton = clone.GetComponent<Button>();
                saveLoadButton.onClick = new Button.ButtonClickedEvent();
                var lbl = clone.GetComponentInChildren<Text>(true);
                if (lbl != null) { lbl.text = "SIMPAN / MUAT"; lbl.color = Color.white; }
                var img = clone.GetComponent<Image>();
                if (img != null) img.color = new Color(0.18f, 0.55f, 0.28f, 1f);
            }

            if (howToPlayButton == null)
            {
                var clone = Instantiate(restartDayButton.gameObject, restartDayButton.transform.parent);
                clone.name = "HowToPlayButton";
                howToPlayButton = clone.GetComponent<Button>();
                howToPlayButton.onClick = new Button.ButtonClickedEvent();

                var label = clone.GetComponentInChildren<Text>(true);
                if (label != null)
                {
                    label.text = "CARA MAIN / KONTROL";
                    label.color = new Color(0.23f, 0.14f, 0.08f, 1f);
                }

                var img = clone.GetComponent<Image>();
                if (img != null) img.color = new Color(0.95f, 0.87f, 0.72f, 1f);
            }

            var board = transform.Find("PauseBoard") as RectTransform;
            var ordered = new[]
            {
                resumeButton != null ? resumeButton.GetComponent<RectTransform>() : null,
                saveLoadButton != null ? saveLoadButton.GetComponent<RectTransform>() : null,
                settingsButton != null ? settingsButton.GetComponent<RectTransform>() : null,
                howToPlayButton != null ? howToPlayButton.GetComponent<RectTransform>() : null,
                restartDayButton.GetComponent<RectTransform>(),
                mainMenuButton != null ? mainMenuButton.GetComponent<RectTransform>() : null
            };

            const float topHeaderBottom = 100f;
            const float titleToFirstGap = 18f;
            const float btnH = 54f;
            const float buttonGap = 11f;
            const float bottomPadding = 30f;

            int count = 0;
            foreach (var rt in ordered) if (rt != null) count++;
            float totalHeight = topHeaderBottom + titleToFirstGap + (count * btnH) + (Mathf.Max(0, count - 1) * buttonGap) + bottomPadding;

            if (board != null)
                board.sizeDelta = new Vector2(board.sizeDelta.x, totalHeight);

            float y = (totalHeight * 0.5f) - topHeaderBottom - titleToFirstGap - (btnH * 0.5f);
            foreach (var rt in ordered)
            {
                if (rt == null) continue;
                rt.sizeDelta = new Vector2(rt.sizeDelta.x, btnH);
                rt.anchoredPosition = new Vector2(0f, y);
                y -= (btnH + buttonGap);
            }
        }

        public void OnSettingsClicked()
        {
            GameEvents.RaisePlaySfx("click");
            SettingsModalUI.Show(transform.root);
        }

        public void OnSaveLoadClicked()
        {
            GameEvents.RaisePlaySfx("click");
            SaveLoadModalUI.Show(transform.root, allowSave: true);
        }

        void OnEnable()
        {
            if (confirmQuitPanel != null) confirmQuitPanel.SetActive(false);
            HowToPlayModalUI.HideIfOpen();
            SettingsModalUI.HideIfOpen();
            SaveLoadModalUI.HideIfOpen();
            float vol = AudioManager.Instance != null ? AudioManager.Instance.MasterVolume : GameSettings.MasterVolume;
            if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(vol);
            RefreshMuteIcon(vol);

            var board = transform.Find("PauseBoard") as RectTransform;
            if (board != null) StartCoroutine(UIJuiceAnimator.PopScale(board, 0.78f, 0.26f));
            if (resumeButton != null) StartCoroutine(UIJuiceAnimator.PopScale(resumeButton.GetComponent<RectTransform>(), 0.8f, 0.24f, 0.08f));
            if (howToPlayButton != null) StartCoroutine(UIJuiceAnimator.PopScale(howToPlayButton.GetComponent<RectTransform>(), 0.8f, 0.24f, 0.13f));
            if (restartDayButton != null) StartCoroutine(UIJuiceAnimator.PopScale(restartDayButton.GetComponent<RectTransform>(), 0.8f, 0.24f, 0.18f));
            if (mainMenuButton != null) StartCoroutine(UIJuiceAnimator.PopScale(mainMenuButton.GetComponent<RectTransform>(), 0.8f, 0.24f, 0.23f));

            if (resumeButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
        }

        public void OnHowToPlayClicked()
        {
            GameEvents.RaisePlaySfx("click");
            HowToPlayModalUI.Show(transform.root);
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
            // Do not overwrite the clean day-start checkpoint mid-day (prevents losing paid rent/counter stock or cash farming).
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
    }
}
