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
            }

            if (saveLoadButton == null)
            {
                var clone = Instantiate(restartDayButton.gameObject, restartDayButton.transform.parent);
                clone.name = "SaveLoadButton";
                saveLoadButton = clone.GetComponent<Button>();
                saveLoadButton.onClick = new Button.ButtonClickedEvent();
            }

            if (howToPlayButton == null)
            {
                var clone = Instantiate(restartDayButton.gameObject, restartDayButton.transform.parent);
                clone.name = "HowToPlayButton";
                howToPlayButton = clone.GetComponent<Button>();
                howToPlayButton.onClick = new Button.ButtonClickedEvent();
            }

            // Compact PauseBoard layout:
            //   Row 1: Wide primary "LANJUT MASAK" button
            //   Row 2: 5 crisp icon buttons (Simpan, Setelan, Panduan, Ulang, Keluar)
            const float topHeaderBottom = 96f;
            const float resumeH = 54f;
            const float rowGap = 16f;
            const float tileW = 64f;
            const float tileH = 68f;
            const float tileGap = 8f;
            const float bottomPad = 28f;

            var iconButtons = new[]
            {
                (btn: saveLoadButton,   label: "SIMPAN",  bg: new Color(0.18f, 0.55f, 0.28f, 1f), fg: Color.white, icon: IconKind.Save),
                (btn: settingsButton,   label: "SETELAN", bg: new Color(0.24f, 0.44f, 0.68f, 1f), fg: Color.white, icon: IconKind.Settings),
                (btn: howToPlayButton,  label: "PANDUAN", bg: new Color(0.95f, 0.87f, 0.72f, 1f), fg: new Color(0.23f, 0.14f, 0.08f, 1f), icon: IconKind.Help),
                (btn: restartDayButton, label: "ULANG",   bg: new Color(0.90f, 0.60f, 0.12f, 1f), fg: new Color(0.20f, 0.11f, 0.05f, 1f), icon: IconKind.Restart),
                (btn: mainMenuButton,   label: "KELUAR",  bg: new Color(0.32f, 0.20f, 0.14f, 1f), fg: Color.white, icon: IconKind.Exit),
            };

            float rowWidth = iconButtons.Length * tileW + (iconButtons.Length - 1) * tileGap;
            float totalHeight = topHeaderBottom + 14f + resumeH + rowGap + tileH + bottomPad;

            var board = transform.Find("PauseBoard") as RectTransform;
            if (board != null)
                board.sizeDelta = new Vector2(Mathf.Max(board.sizeDelta.x, rowWidth + 56f), totalHeight);

            float resumeY = (totalHeight * 0.5f) - topHeaderBottom - 14f - (resumeH * 0.5f);
            if (resumeButton != null)
            {
                var rRt = resumeButton.GetComponent<RectTransform>();
                rRt.sizeDelta = new Vector2(rowWidth, resumeH);
                rRt.anchoredPosition = new Vector2(0f, resumeY);
            }

            float tileY = resumeY - (resumeH * 0.5f) - rowGap - (tileH * 0.5f);
            float startX = -rowWidth * 0.5f + tileW * 0.5f;

            for (int i = 0; i < iconButtons.Length; i++)
            {
                var spec = iconButtons[i];
                if (spec.btn == null) continue;

                var rt = spec.btn.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(tileW, tileH);
                rt.anchoredPosition = new Vector2(startX + i * (tileW + tileGap), tileY);

                var bgImg = spec.btn.GetComponent<Image>();
                if (bgImg != null) bgImg.color = spec.bg;

                // Repurpose existing Text as tiny caption at the bottom of the icon tile
                var lbl = spec.btn.GetComponentInChildren<Text>(true);
                if (lbl != null)
                {
                    lbl.text = spec.label;
                    lbl.color = spec.fg;
                    lbl.fontSize = 11;
                    lbl.alignment = TextAnchor.LowerCenter;
                    var lrt = lbl.rectTransform;
                    lrt.anchorMin = new Vector2(0f, 0f);
                    lrt.anchorMax = new Vector2(1f, 0.34f);
                    lrt.offsetMin = new Vector2(2f, 4f);
                    lrt.offsetMax = new Vector2(-2f, 0f);
                }

                // Add crisp pixel-art icon in the upper 66% of the tile
                var existingIcon = spec.btn.transform.Find("TileIcon");
                if (existingIcon == null)
                {
                    var iconGo = new GameObject("TileIcon", typeof(RectTransform), typeof(Image));
                    iconGo.transform.SetParent(spec.btn.transform, false);
                    var irt = iconGo.GetComponent<RectTransform>();
                    irt.anchorMin = new Vector2(0.5f, 0.62f);
                    irt.anchorMax = new Vector2(0.5f, 0.62f);
                    irt.pivot = new Vector2(0.5f, 0.5f);
                    irt.sizeDelta = new Vector2(30f, 30f);
                    irt.anchoredPosition = Vector2.zero;

                    var img = iconGo.GetComponent<Image>();
                    img.sprite = BuildPixelIcon(spec.icon);
                    img.color = spec.fg;
                    img.preserveAspect = true;
                    img.raycastTarget = false;
                }
            }
        }

        enum IconKind { Save, Settings, Help, Restart, Exit }

        static Sprite BuildPixelIcon(IconKind kind)
        {
            string[] rows = kind switch
            {
                IconKind.Save => new[]
                {
                    "..##########....",
                    ".############...",
                    ".##..####..###..",
                    ".##..####..####.",
                    ".##..####..####.",
                    ".##........####.",
                    ".##############.",
                    ".##############.",
                    ".##..........##.",
                    ".##.########.##.",
                    ".##..........##.",
                    ".##.########.##.",
                    ".##..........##.",
                    ".##############.",
                    "..############..",
                    "................"
                },
                IconKind.Settings => new[]
                {
                    "......####......",
                    "......####......",
                    "..##..####..##..",
                    ".##############.",
                    ".####......####.",
                    "..##..####..##..",
                    "####.######.####",
                    "####.##..##.####",
                    "####.##..##.####",
                    "####.######.####",
                    "..##..####..##..",
                    ".####......####.",
                    ".##############.",
                    "..##..####..##..",
                    "......####......",
                    "......####......"
                },
                IconKind.Help => new[]
                {
                    "....########....",
                    "..############..",
                    ".####......####.",
                    ".###........###.",
                    "............###.",
                    "...........####.",
                    ".........#####..",
                    ".......#####....",
                    ".......####.....",
                    ".......###......",
                    ".......###......",
                    "................",
                    ".......###......",
                    ".......###......",
                    ".......###......",
                    "................"
                },
                IconKind.Restart => new[]
                {
                    ".....######.....",
                    "...##########...",
                    "..####....####..",
                    ".###........###.",
                    ".###........####",
                    "###........#####",
                    "###.......######",
                    "###.............",
                    "###.............",
                    ".###........###.",
                    ".###........###.",
                    "..####....####..",
                    "...##########...",
                    ".....######.....",
                    "................",
                    "................"
                },
                _ => new[] // Exit door + arrow
                {
                    ".########.......",
                    ".#########......",
                    ".##.....##......",
                    ".##.....##..##..",
                    ".##.....##...##.",
                    ".##..........###",
                    ".##....#########",
                    ".##....#########",
                    ".##..........###",
                    ".##.....##...##.",
                    ".##.....##..##..",
                    ".##.....##......",
                    ".##.....##......",
                    ".#########......",
                    ".########.......",
                    "................"
                }
            };

            const int size = 16;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < size; y++)
            {
                string row = rows[size - 1 - y];
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, row[x] == '#' ? Color.white : Color.clear);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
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
            // Pop every button in top-to-bottom order (same order EnsurePauseButtons lays them out)
            var popOrder = new Button[] { resumeButton, saveLoadButton, settingsButton, howToPlayButton, restartDayButton, mainMenuButton };
            float popDelay = 0.08f;
            foreach (var b in popOrder)
            {
                if (b == null) continue;
                StartCoroutine(UIJuiceAnimator.PopScale(b.GetComponent<RectTransform>(), 0.8f, 0.24f, popDelay));
                popDelay += 0.05f;
            }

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
