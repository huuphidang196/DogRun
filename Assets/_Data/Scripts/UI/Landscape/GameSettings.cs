using System;
using UnityEngine;

/// <summary>
/// Các lựa chọn trong bảng Cài đặt. Lưu bằng PlayerPrefs, lần đầu chơi lấy mặc định từ SystemConfigSO.
/// Nơi nào cần thì đọc thẳng (VD: GameSettings.MusicLevel) và nghe OnChanged để cập nhật.
/// </summary>
public static class GameSettings
{
    private const string PREFIX = "Setting_";
    private const string SYSTEM_CONFIG_PATH = "SO/System/SystemConfig";

    public static event Action OnChanged;

    private static SystemConfigSO _Config;

    private static SystemConfigSO Config
    {
        get
        {
            if (_Config == null) _Config = Resources.Load<SystemConfigSO>(SYSTEM_CONFIG_PATH);

            return _Config;
        }
    }

    #region Am_Thanh
    public static bool MusicEnabled
    {
        get => GetBool("Music", Config == null || Config.MusicEnabled);
        set => SetBool("Music", value);
    }

    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat(PREFIX + "MusicVolume", Config == null ? 1f : Config.MusicVolume);
        set => SetFloat("MusicVolume", value);
    }

    public static bool SFXEnabled
    {
        get => GetBool("SFX", Config == null || Config.SFXEnabled);
        set => SetBool("SFX", value);
    }

    public static float SFXVolume
    {
        get => PlayerPrefs.GetFloat(PREFIX + "SFXVolume", Config == null ? 1f : Config.SFXVolume);
        set => SetFloat("SFXVolume", value);
    }

    public static bool VibrationEnabled
    {
        get => GetBool("Vibration", true);
        set => SetBool("Vibration", value);
    }

    /// <summary>Âm lượng thật để gán cho AudioSource nhạc nền: tắt nhạc thì bằng 0.</summary>
    public static float MusicLevel => MusicEnabled ? MusicVolume : 0f;

    /// <summary>Âm lượng thật để gán cho AudioSource hiệu ứng: tắt hiệu ứng thì bằng 0.</summary>
    public static float SFXLevel => SFXEnabled ? SFXVolume : 0f;
    #endregion

    #region Dieu_Khien
    public static bool JoystickOnRight
    {
        get => GetBool("JoystickRight", true);
        set => SetBool("JoystickRight", value);
    }

    /// <summary>Người chơi chưa tự chọn thì "Đi chậm khi đẩy nhẹ" bật hay tắt. Màn có cốt truyện cần bật để đi rón rén.</summary>
    public static bool WalkSlowDefault { get; set; }

    /// <summary>0 = nhỏ, 1 = vừa, 2 = lớn.</summary>
    public static int JoystickSize
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(PREFIX + "JoystickSize", 1), 0, 2);
        set => SetInt("JoystickSize", Mathf.Clamp(value, 0, 2));
    }

    /// <summary>Bật: đẩy cần nhẹ thì nhân vật đi chậm. Tắt: chạm là chạy hết tốc độ.</summary>
    public static bool WalkSlowOnLightPush
    {
        get => GetBool("WalkSlow", WalkSlowDefault);
        set => SetBool("WalkSlow", value);
    }
    #endregion

    #region Chung
    public static bool AutoSave
    {
        get => GetBool("AutoSave", Config == null || Config.AutoSave);
        set => SetBool("AutoSave", value);
    }

    public static bool ShowTutorial
    {
        get => GetBool("ShowTutorial", Config == null || Config.ShowTutorial);
        set => SetBool("ShowTutorial", value);
    }

    public static GameLanguage Language
    {
        get => LanguageManager.Current;
        set
        {
            LanguageManager.SetLanguage(value);
            SetInt("Language", (int)value);
        }
    }
    #endregion

    /// <summary>Rung máy một nhịp, chỉ khi người chơi bật Rung.</summary>
    public static void Vibrate()
    {
#if UNITY_ANDROID || UNITY_IOS
        if (VibrationEnabled) Handheld.Vibrate();
#endif
    }

    /// <summary>Rung nhẹ một nhịp ngắn: ném trúng, cá cắn câu. Vibrate() thì rung dài nửa giây, chỉ hợp lúc bị cắn.</summary>
    public static void Tap(long milliseconds = 30)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!VibrationEnabled) return;

        try
        {
            if (_Vibrator == null)
            {
                using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    _Vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            }

            if (_Vibrator != null) _Vibrator.Call("vibrate", milliseconds);
        }
        catch (Exception error)
        {
            Debug.LogWarning("GameSettings: máy không rung được. " + error.Message);
        }
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private static AndroidJavaObject _Vibrator;
#endif

    private static bool GetBool(string key, bool defaultValue)
    {
        return PlayerPrefs.GetInt(PREFIX + key, defaultValue ? 1 : 0) == 1;
    }

    private static void SetBool(string key, bool value) => SetInt(key, value ? 1 : 0);

    private static void SetInt(string key, int value)
    {
        PlayerPrefs.SetInt(PREFIX + key, value);
        OnChanged?.Invoke();
    }

    private static void SetFloat(string key, float value)
    {
        PlayerPrefs.SetFloat(PREFIX + key, Mathf.Clamp01(value));
        OnChanged?.Invoke();
    }

    // Vào Play mode: bỏ sự kiện của lượt trước
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        OnChanged = null;
        _Config = null;
        WalkSlowDefault = false;
    }

    // Vào game: dùng lại ngôn ngữ người chơi đã chọn lần trước
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplySavedLanguage()
    {
        if (!PlayerPrefs.HasKey(PREFIX + "Language")) return;

        LanguageManager.SetLanguage((GameLanguage)PlayerPrefs.GetInt(PREFIX + "Language"));
    }
}
