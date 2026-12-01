using UnityEngine;

/// <summary>
/// Global settings for input sensitivities, persisted with PlayerPrefs.
/// </summary>
public static class GameSettings
{
    private const string FPS_SENS_KEY = "Settings_FpsSensitivity";
    private const string TPS_SENS_KEY = "Settings_TpsSensitivity";

    private const float DEFAULT_FPS_SENS = 2.0f;
    private const float DEFAULT_TPS_SENS = 8.0f; // noticeably higher default for smooth orbit

    public static float FpsSensitivity
    {
        get => PlayerPrefs.GetFloat(FPS_SENS_KEY, DEFAULT_FPS_SENS);
        set
        {
            PlayerPrefs.SetFloat(FPS_SENS_KEY, value);
            PlayerPrefs.Save();
            OnSensitivityChanged?.Invoke();
        }
    }

    public static float TpsSensitivity
    {
        get => PlayerPrefs.GetFloat(TPS_SENS_KEY, DEFAULT_TPS_SENS);
        set
        {
            PlayerPrefs.SetFloat(TPS_SENS_KEY, value);
            PlayerPrefs.Save();
            OnSensitivityChanged?.Invoke();
        }
    }

    public static event System.Action OnSensitivityChanged;
}
