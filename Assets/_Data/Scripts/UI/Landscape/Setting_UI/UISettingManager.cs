using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Bảng Cài đặt: mở thì game tạm dừng, đóng thì chạy tiếp. Mọi lựa chọn được lưu qua GameSettings.
/// </summary>
public class UISettingManager : StandMonoBehaviour
{
    [Header("Panel")]
    [SerializeField] protected GameObject _Panel;
    [SerializeField] protected Button _ButtonOpen;
    [SerializeField] protected Button _ButtonClose;
    [SerializeField] protected Button _ButtonContinue;
    [SerializeField] protected Button _ButtonRestart;
    [Tooltip("Để trống thì nút Trang chủ chưa dùng được")]
    [SerializeField] protected Button _ButtonHome;
    [SerializeField] protected TMP_Text _TextRestart;

    [Header("Am thanh")]
    [SerializeField] protected UIToggleSwitch _ToggleMusic;
    [SerializeField] protected Slider _SliderMusic;
    [SerializeField] protected UIToggleSwitch _ToggleSFX;
    [SerializeField] protected Slider _SliderSFX;
    [SerializeField] protected UIToggleSwitch _ToggleVibration;

    [Header("Dieu khien")]
    [SerializeField] protected UISegmentGroup _SegmentJoystickSide;     // 0 = trái, 1 = phải
    [SerializeField] protected UISegmentGroup _SegmentJoystickSize;     // 0 = nhỏ, 1 = vừa, 2 = lớn
    [SerializeField] protected UIToggleSwitch _ToggleWalkSlow;

    [Header("Chung")]
    [SerializeField] protected UISegmentGroup _SegmentLanguage;         // 0 = Tiếng Việt, 1 = English
    [SerializeField] protected UIToggleSwitch _ToggleAutoSave;
    [SerializeField] protected UIToggleSwitch _ToggleTutorial;

    [Header("Choi lai")]
    [SerializeField] protected float _ConfirmTime = 3f;                 // bấm lần hai trong khoảng này mới chơi lại, tránh bấm nhầm

    private float _ConfirmTimer;

    public bool IsOpen => this._Panel != null && this._Panel.activeSelf;

    protected override void Start()
    {
        base.Start();

        this.BindButtons();
        this.BindControls();

        if (this._Panel != null) this._Panel.SetActive(false);
    }

    protected virtual void OnDestroy()
    {
        if (this.IsOpen) Time.timeScale = 1f;
    }

    protected virtual void BindButtons()
    {
        this._ButtonOpen?.onClick.AddListener(this.Open);
        this._ButtonClose?.onClick.AddListener(this.Close);
        this._ButtonContinue?.onClick.AddListener(this.Close);
        this._ButtonRestart?.onClick.AddListener(this.ClickRestart);
        if (this._ButtonHome != null) this._ButtonHome.onClick.AddListener(this.ClickHome);
    }

    protected virtual void ClickHome()
    {
        this.Close();
        if (GameFlowManager.Instance != null) GameFlowManager.Instance.GoHome();
    }

    protected virtual void BindControls()
    {
        this._ToggleMusic.OnValueChanged += value => GameSettings.MusicEnabled = value;
        this._ToggleSFX.OnValueChanged += value => GameSettings.SFXEnabled = value;
        this._ToggleVibration.OnValueChanged += value => { GameSettings.VibrationEnabled = value; GameSettings.Vibrate(); };
        this._ToggleWalkSlow.OnValueChanged += value => GameSettings.WalkSlowOnLightPush = value;
        this._ToggleAutoSave.OnValueChanged += value => GameSettings.AutoSave = value;
        this._ToggleTutorial.OnValueChanged += value => GameSettings.ShowTutorial = value;

        this._SliderMusic.onValueChanged.AddListener(value => GameSettings.MusicVolume = value);
        this._SliderSFX.onValueChanged.AddListener(value => GameSettings.SFXVolume = value);

        this._SegmentJoystickSide.OnValueChanged += index => GameSettings.JoystickOnRight = index == 1;
        this._SegmentJoystickSize.OnValueChanged += index => GameSettings.JoystickSize = index;
        this._SegmentLanguage.OnValueChanged += index => GameSettings.Language = (GameLanguage)index;
    }

    public virtual void Open()
    {
        if (this._Panel == null || this.IsOpen) return;

        this.RefreshControls();
        this.CancelRestart();

        this._Panel.SetActive(true);
        Time.timeScale = 0f;
    }

    public virtual void Close()
    {
        if (!this.IsOpen) return;

        this._Panel.SetActive(false);
        Time.timeScale = 1f;

        PlayerPrefs.Save();
    }

    protected virtual void RefreshControls()
    {
        this._ToggleMusic.SetValue(GameSettings.MusicEnabled);
        this._ToggleSFX.SetValue(GameSettings.SFXEnabled);
        this._ToggleVibration.SetValue(GameSettings.VibrationEnabled);
        this._ToggleWalkSlow.SetValue(GameSettings.WalkSlowOnLightPush);
        this._ToggleAutoSave.SetValue(GameSettings.AutoSave);
        this._ToggleTutorial.SetValue(GameSettings.ShowTutorial);

        this._SliderMusic.SetValueWithoutNotify(GameSettings.MusicVolume);
        this._SliderSFX.SetValueWithoutNotify(GameSettings.SFXVolume);

        this._SegmentJoystickSide.SetValue(GameSettings.JoystickOnRight ? 1 : 0);
        this._SegmentJoystickSize.SetValue(GameSettings.JoystickSize);
        this._SegmentLanguage.SetValue((int)GameSettings.Language);
    }

    // ================= CHƠI LẠI =================

    protected virtual void Update()
    {
        if (this._ConfirmTimer <= 0f) return;

        this._ConfirmTimer -= Time.unscaledDeltaTime;

        if (this._ConfirmTimer <= 0f) this.CancelRestart();
    }

    protected virtual void ClickRestart()
    {
        if (this._ConfirmTimer <= 0f)
        {
            this._ConfirmTimer = this._ConfirmTime;
            if (this._TextRestart != null) this._TextRestart.text = LanguageManager.Get("set.restart.sure");
            return;
        }

        this.Restart();
    }

    protected virtual void CancelRestart()
    {
        this._ConfirmTimer = 0f;
        if (this._TextRestart != null) this._TextRestart.text = LanguageManager.Get("set.restart");
    }

    protected virtual void Restart()
    {
        Time.timeScale = 1f;
        PlayerPrefs.Save();

        // Màn có lưu game: chơi lại nhiệm vụ đang làm, tiền và đồ đạc giữ nguyên
        if (GameSaver.Instance != null) GameSaver.Instance.SaveNow();

        Scene scene = SceneManager.GetActiveScene();

#if UNITY_EDITOR
        // Chạy thử trong Editor: tải lại được cả khi scene chưa có trong Build Settings
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
            scene.path,
            new LoadSceneParameters(LoadSceneMode.Single)
        );
#else
        SceneManager.LoadScene(scene.buildIndex);
#endif
    }
}
