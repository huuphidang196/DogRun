using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tra chữ theo khoá (Key) và ngôn ngữ đang dùng.
/// Dữ liệu nằm ở các LanguageConfigSO trong Resources/SO/System/Language.
/// Ngôn ngữ lúc đầu lấy từ SystemConfigSO.DefaultLanguage.
///
/// Đổi ngôn ngữ: LanguageManager.SetLanguage(GameLanguage.English);
/// </summary>
public static class LanguageManager
{
    private const string LANGUAGE_PATH = "SO/System/Language";
    private const string SYSTEM_CONFIG_PATH = "SO/System/SystemConfig";

    public static event Action OnLanguageChanged;

    private static Dictionary<GameLanguage, Dictionary<string, string>> _Tables;
    private static GameLanguage _Current;

    public static GameLanguage Current
    {
        get
        {
            Load();
            return _Current;
        }
    }

    public static void SetLanguage(GameLanguage language)
    {
        Load();

        if (_Current == language) return;

        _Current = language;
        OnLanguageChanged?.Invoke();
    }

    /// <summary>
    /// Thiếu ở ngôn ngữ hiện tại thì dùng tạm tiếng Việt, thiếu cả hai thì trả về chính Key để dễ phát hiện.
    /// </summary>
    public static string Get(string key)
    {
        Load();

        if (TryGet(_Current, key, out string value)) return value;
        if (TryGet(GameLanguage.Vietnamese, key, out value)) return value;

        return key;
    }

    private static bool TryGet(GameLanguage language, string key, out string value)
    {
        value = null;

        return !string.IsNullOrEmpty(key) &&
               _Tables.TryGetValue(language, out Dictionary<string, string> table) &&
               table.TryGetValue(key, out value) &&
               !string.IsNullOrEmpty(value);
    }

    private static void Load()
    {
        if (_Tables != null) return;

        _Tables = new Dictionary<GameLanguage, Dictionary<string, string>>();

        foreach (LanguageConfigSO config in Resources.LoadAll<LanguageConfigSO>(LANGUAGE_PATH))
        {
            if (!_Tables.TryGetValue(config.Language, out Dictionary<string, string> table))
                _Tables[config.Language] = table = new Dictionary<string, string>();

            if (config.LanguageDatas == null) continue;

            foreach (LanguageData data in config.LanguageDatas)
                table[data.Key] = data.Value;
        }

        SystemConfigSO system = Resources.Load<SystemConfigSO>(SYSTEM_CONFIG_PATH);

        _Current = system != null ? system.DefaultLanguage : GameLanguage.Vietnamese;
    }

    // Vào Play mode luôn đọc lại dữ liệu mới nhất
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _Tables = null;
        OnLanguageChanged = null;
    }
}
