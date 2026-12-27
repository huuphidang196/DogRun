
using UnityEngine;

[CreateAssetMenu(
    fileName = "SystemConfig",
    menuName = "SO/SystemConfigSO"
)]
public class SystemConfigSO : ScriptableObject
{
    [Header("Language Settings")]
    [SerializeField] private GameLanguage _DefaultLanguage = GameLanguage.Vietnamese;

    [Header("Audio Settings")]
    [SerializeField, Range(0f, 1f)] private float _MusicVolume = 1f;
    [SerializeField, Range(0f, 1f)] private float _SFXVolume = 1f;
    [SerializeField] private bool _MusicEnabled = true;
    [SerializeField] private bool _SFXEnabled = true;

    [Header("Gameplay Settings")]
    [SerializeField] private bool _AutoSave = true;
    [SerializeField] private bool _ShowTutorial = true;

    [Header("System Settings")]
    [SerializeField] private float _SaveInterval = 60f;

    [Header("Time Settings")]
    [Tooltip("Giờ trong làng ở lần chơi đầu tiên. Những lần sau chạy tiếp từ giờ lúc thoát ra")]
    [SerializeField, Range(0, 23)] private int _StartHour = 8;
    [SerializeField, Range(0, 59)] private int _StartMinute = 0;
    [Tooltip("Một ngày trong làng dài bao nhiêu phút ngoài đời. 24 = cứ một giây là một phút trong làng")]
    [SerializeField] private float _DayLength = 24f;

    #region Properties

    public GameLanguage DefaultLanguage => _DefaultLanguage;

    public float MusicVolume => _MusicVolume;
    public float SFXVolume => _SFXVolume;

    public bool MusicEnabled => _MusicEnabled;
    public bool SFXEnabled => _SFXEnabled;

    public bool AutoSave => _AutoSave;
    public bool ShowTutorial => _ShowTutorial;
    public float SaveInterval => _SaveInterval;

    public int StartHour => _StartHour;
    public int StartMinute => _StartMinute;
    public float DayLength => _DayLength;

    #endregion
}
public enum GameLanguage
{
    Vietnamese,
    English
}