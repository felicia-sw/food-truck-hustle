using System;
using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Persistent player settings (Audio, BGM Selection, Controls, Camera, Performance/FPS, Display, Accessibility)
    /// saved to PlayerPrefs. Shared across Title Screen, Pause Menu, SettingsModalUI, HUDController,
    /// AudioManager, FpsCounterOverlayUI, and PlayerFPSController.
    /// </summary>
    public static class GameSettings
    {
        const string KeyVolume = "FTH_MasterVolume";
        const string KeyMusicVol = "FTH_MusicVolume";
        const string KeySfxVol = "FTH_SfxVolume";
        const string KeyBgmTrack = "FTH_BgmTrackIndex";
        const string KeyMouseSens = "FTH_MouseSensitivity";
        const string KeyInvertY = "FTH_InvertY";
        const string KeyFov = "FTH_FieldOfView";
        const string KeyHudScale = "FTH_HudScale";
        const string KeyColorblind = "FTH_Colorblind";
        const string KeyQuality = "FTH_Quality";
        const string KeyTargetFps = "FTH_TargetFps";
        const string KeyVSync = "FTH_VSync";
        const string KeyShowFps = "FTH_ShowFps";

        public static readonly int[] FpsOptions = { 30, 60, 120, 144, 0 }; // 0 = Unlimited

        public static event Action OnSettingsChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            OnSettingsChanged = null;
        }

        public static float MasterVolume
        {
            get => PlayerPrefs.GetFloat(KeyVolume, 0.8f);
            set
            {
                float v = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(KeyVolume, v);
                if (AudioManager.Instance != null) AudioManager.Instance.MasterVolume = v;
                else AudioListener.volume = v;
                OnSettingsChanged?.Invoke();
            }
        }

        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(KeyMusicVol, 0.7f);
            set
            {
                float v = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(KeyMusicVol, v);
                if (AudioManager.Instance != null) AudioManager.Instance.MusicVolume = v;
                OnSettingsChanged?.Invoke();
            }
        }

        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat(KeySfxVol, 0.85f);
            set
            {
                float v = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(KeySfxVol, v);
                if (AudioManager.Instance != null) AudioManager.Instance.SfxVolume = v;
                OnSettingsChanged?.Invoke();
            }
        }

        public static int BgmTrackIndex
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(KeyBgmTrack, 0), 0, Mathf.Max(0, AudioManager.BgmTrackCount - 1));
            set
            {
                int clamped = Mathf.Clamp(value, 0, Mathf.Max(0, AudioManager.BgmTrackCount - 1));
                PlayerPrefs.SetInt(KeyBgmTrack, clamped);
                if (AudioManager.Instance != null) AudioManager.Instance.SetBgmTrack(clamped);
                OnSettingsChanged?.Invoke();
            }
        }

        public static float MouseSensitivity
        {
            get => PlayerPrefs.GetFloat(KeyMouseSens, 1.0f);
            set
            {
                PlayerPrefs.SetFloat(KeyMouseSens, Mathf.Clamp(value, 0.2f, 3.0f));
                OnSettingsChanged?.Invoke();
            }
        }

        public static bool InvertY
        {
            get => PlayerPrefs.GetInt(KeyInvertY, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(KeyInvertY, value ? 1 : 0);
                OnSettingsChanged?.Invoke();
            }
        }

        public static float FieldOfView
        {
            get => PlayerPrefs.GetFloat(KeyFov, 60f);
            set
            {
                PlayerPrefs.SetFloat(KeyFov, Mathf.Clamp(value, 55f, 90f));
                OnSettingsChanged?.Invoke();
            }
        }

        public static int TargetFps
        {
            get => PlayerPrefs.GetInt(KeyTargetFps, 60);
            set
            {
                PlayerPrefs.SetInt(KeyTargetFps, value);
                ApplyFrameRate(value, VSync);
                OnSettingsChanged?.Invoke();
            }
        }

        public static bool VSync
        {
            get => PlayerPrefs.GetInt(KeyVSync, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(KeyVSync, value ? 1 : 0);
                ApplyFrameRate(TargetFps, value);
                OnSettingsChanged?.Invoke();
            }
        }

        public static bool ShowFpsCounter
        {
            get => PlayerPrefs.GetInt(KeyShowFps, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(KeyShowFps, value ? 1 : 0);
                FpsCounterOverlayUI.RefreshVisibility();
                OnSettingsChanged?.Invoke();
            }
        }

        public static float HudScale
        {
            get => PlayerPrefs.GetFloat(KeyHudScale, 1.0f);
            set
            {
                float v = Mathf.Clamp(value, 0.8f, 1.2f);
                PlayerPrefs.SetFloat(KeyHudScale, v);
                if (HUDController.Instance != null) HUDController.Instance.HudScale = v;
                OnSettingsChanged?.Invoke();
            }
        }

        public static bool ColorblindMode
        {
            get => PlayerPrefs.GetInt(KeyColorblind, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(KeyColorblind, value ? 1 : 0);
                if (HUDController.Instance != null) HUDController.Instance.ColorblindMode = value;
                OnSettingsChanged?.Invoke();
            }
        }

        public static bool Fullscreen
        {
            get => Screen.fullScreen;
            set
            {
                Screen.fullScreen = value;
                OnSettingsChanged?.Invoke();
            }
        }

        public static int QualityLevel
        {
            get => PlayerPrefs.GetInt(KeyQuality, QualitySettings.GetQualityLevel());
            set
            {
                int clamped = Mathf.Clamp(value, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
                PlayerPrefs.SetInt(KeyQuality, clamped);
                QualitySettings.SetQualityLevel(clamped, true);
                ApplyFrameRate(TargetFps, VSync);
                OnSettingsChanged?.Invoke();
            }
        }

        static void ApplyFrameRate(int targetFps, bool vsync)
        {
            QualitySettings.vSyncCount = vsync ? 1 : 0;
            Application.targetFrameRate = vsync ? -1 : (targetFps > 0 ? targetFps : -1);
        }

        public static string FormatFpsLabel(int targetFps)
        {
            return targetFps <= 0 ? "Tanpa Batas" : $"{targetFps} FPS";
        }

        public static void ApplyAll()
        {
            MasterVolume = MasterVolume;
            MusicVolume = MusicVolume;
            SfxVolume = SfxVolume;
            BgmTrackIndex = BgmTrackIndex;
            HudScale = HudScale;
            ColorblindMode = ColorblindMode;
            ApplyFrameRate(TargetFps, VSync);
            FpsCounterOverlayUI.RefreshVisibility();
            OnSettingsChanged?.Invoke();
        }

        public static void ResetToDefaults()
        {
            MasterVolume = 0.8f;
            MusicVolume = 0.7f;
            SfxVolume = 0.85f;
            BgmTrackIndex = 0;
            MouseSensitivity = 1.0f;
            InvertY = false;
            FieldOfView = 60f;
            TargetFps = 60;
            VSync = false;
            ShowFpsCounter = false;
            HudScale = 1.0f;
            ColorblindMode = false;
            Fullscreen = true;
            PlayerPrefs.Save();
        }
    }
}
