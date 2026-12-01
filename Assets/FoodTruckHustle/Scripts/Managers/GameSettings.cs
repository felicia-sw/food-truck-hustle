using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Persistent player settings (Audio, Controls, Display, Accessibility) saved to PlayerPrefs.
    /// Shared across Main Menu, Pause Menu, HUDController, AudioManager, and Person 1's PlayerFPSController.
    /// </summary>
    public static class GameSettings
    {
        const string KeyVolume = "FTH_MasterVolume";
        const string KeyMouseSens = "FTH_MouseSensitivity";
        const string KeyHudScale = "FTH_HudScale";
        const string KeyColorblind = "FTH_Colorblind";
        const string KeyQuality = "FTH_Quality";

        public static float MasterVolume
        {
            get => PlayerPrefs.GetFloat(KeyVolume, 0.8f);
            set
            {
                float v = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(KeyVolume, v);
                if (AudioManager.Instance != null) AudioManager.Instance.MasterVolume = v;
                else AudioListener.volume = v;
            }
        }

        public static float MouseSensitivity
        {
            get => PlayerPrefs.GetFloat(KeyMouseSens, 1.0f);
            set => PlayerPrefs.SetFloat(KeyMouseSens, Mathf.Clamp(value, 0.2f, 3.0f));
        }

        public static float HudScale
        {
            get => PlayerPrefs.GetFloat(KeyHudScale, 1.0f);
            set
            {
                float v = Mathf.Clamp(value, 0.8f, 1.2f);
                PlayerPrefs.SetFloat(KeyHudScale, v);
                if (HUDController.Instance != null) HUDController.Instance.HudScale = v;
            }
        }

        public static bool ColorblindMode
        {
            get => PlayerPrefs.GetInt(KeyColorblind, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(KeyColorblind, value ? 1 : 0);
                if (HUDController.Instance != null) HUDController.Instance.ColorblindMode = value;
            }
        }

        public static bool Fullscreen
        {
            get => Screen.fullScreen;
            set => Screen.fullScreen = value;
        }

        public static int QualityLevel
        {
            get => PlayerPrefs.GetInt(KeyQuality, QualitySettings.GetQualityLevel());
            set
            {
                int clamped = Mathf.Clamp(value, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
                PlayerPrefs.SetInt(KeyQuality, clamped);
                QualitySettings.SetQualityLevel(clamped, true);
            }
        }

        public static void ApplyAll()
        {
            MasterVolume = MasterVolume;
            HudScale = HudScale;
            ColorblindMode = ColorblindMode;
        }

        public static void ResetToDefaults()
        {
            MasterVolume = 0.8f;
            MouseSensitivity = 1.0f;
            HudScale = 1.0f;
            ColorblindMode = false;
            Fullscreen = true;
            PlayerPrefs.Save();
        }
    }
}
