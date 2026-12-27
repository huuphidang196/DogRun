using System;
using UnityEngine;

/// <summary>
/// Giờ trong làng. Lần đầu chơi bắt đầu lúc 8:00 sáng, những lần sau chạy tiếp từ giờ lúc thoát ra
/// (GameSaver cất giờ vào file lưu rồi trả lại đây). Mở bảng, tạm dừng thì giờ cũng dừng.
/// Giờ bắt đầu và độ dài một ngày chỉnh trong SystemConfigSO.
/// Scene không có GameClock thì ô giờ đứng yên như bản cũ.
/// </summary>
[DefaultExecutionOrder(-65)]
public class GameClock : Singleton<GameClock>
{
    public const int MINUTES_PER_DAY = 1440;

    private const int DEFAULT_START = 8 * 60;
    private const float DEFAULT_DAY_LENGTH = 24f;

    /// <summary>Sang phút mới: (giờ, phút).</summary>
    public static event Action<int, int> OnMinuteChanged;

    /// <summary>Số phút trong làng tính từ 0:00 của ngày đầu tiên.</summary>
    public float TotalMinutes { get; private set; }

    public int Day => (int)this.TotalMinutes / MINUTES_PER_DAY + 1;
    public int Hour => (int)this.TotalMinutes % MINUTES_PER_DAY / 60;
    public int Minute => (int)this.TotalMinutes % 60;

    private const string CONFIG_PATH = "SO/System/SystemConfig";

    private SystemConfigSO _Config;
    private int _ShownMinute = -1;

    protected override void Awake()
    {
        base.Awake();
        this.TotalMinutes = this.GetStartMinutes();
    }

    // GameClock chạy trước GameController nên đọc thẳng file cấu hình
    protected virtual SystemConfigSO GetConfig()
    {
        if (this._Config == null) this._Config = Resources.Load<SystemConfigSO>(CONFIG_PATH);
        return this._Config;
    }

    protected virtual float GetStartMinutes()
    {
        SystemConfigSO config = this.GetConfig();
        return config != null ? config.StartHour * 60 + config.StartMinute : DEFAULT_START;
    }

    /// <summary>Trả lại giờ đã lưu ở lần chơi trước.</summary>
    public virtual void SetTotalMinutes(float minutes)
    {
        this.TotalMinutes = Mathf.Max(0f, minutes);
        this.Notify();
    }

    private float _RunTo = -1f;
    private float _RunSpeed;

    /// <summary>Trời chuyển nhanh tới một giờ trong ngày (nhiệm vụ ban đêm). Quá giờ đó rồi thì sang ngày hôm sau.</summary>
    public virtual void RunTo(float hour, float realTime = 2.6f)
    {
        float now = this.TotalMinutes % MINUTES_PER_DAY;
        float wait = Mathf.Repeat(hour * 60f - now, MINUTES_PER_DAY);

        // Vừa qua giờ đó chưa lâu thì thôi, khỏi phải chờ thêm một ngày
        if (wait > MINUTES_PER_DAY - 240f) return;

        this._RunTo = this.TotalMinutes + wait;
        this._RunSpeed = wait / Mathf.Max(.1f, realTime);
    }

    protected virtual void Update()
    {
        if (this._RunTo > 0f)
        {
            this.TotalMinutes = Mathf.Min(this._RunTo, this.TotalMinutes + this._RunSpeed * Time.deltaTime);
            if (this.TotalMinutes >= this._RunTo) this._RunTo = -1f;
        }

        SystemConfigSO config = this.GetConfig();
        float dayLength = config != null && config.DayLength > 0f ? config.DayLength : DEFAULT_DAY_LENGTH;

        this.TotalMinutes += Time.deltaTime * MINUTES_PER_DAY / (dayLength * 60f);
        this.Notify();
    }

    protected virtual void Notify()
    {
        int minute = (int)this.TotalMinutes;
        if (minute == this._ShownMinute) return;

        this._ShownMinute = minute;
        OnMinuteChanged?.Invoke(this.Hour, this.Minute);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => OnMinuteChanged = null;
}
