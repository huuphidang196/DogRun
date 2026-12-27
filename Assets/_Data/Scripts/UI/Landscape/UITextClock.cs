using UnityEngine;

/// <summary>
/// Ô giờ trên thanh trên, chạy theo GameClock. Scene không có GameClock thì đứng yên ở giờ đặt sẵn bên dưới.
/// </summary>
public class UITextClock : BaseText
{
    [SerializeField, Range(0, 23)] protected int _Hour = 9;
    [SerializeField, Range(0, 59)] protected int _Minute = 30;

    protected override void OnEnable()
    {
        base.OnEnable();
        GameClock.OnMinuteChanged += this.SetTime;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        GameClock.OnMinuteChanged -= this.SetTime;
    }

    protected override void Start()
    {
        base.Start();

        GameClock clock = GameClock.Instance;

        if (clock != null) this.SetTime(clock.Hour, clock.Minute);
        else this.SetTime(this._Hour, this._Minute);
    }

    public virtual void SetTime(int hour, int minute)
    {
        this._Hour = Mathf.Clamp(hour, 0, 23);
        this._Minute = Mathf.Clamp(minute, 0, 59);

        this.SetText(this._Hour.ToString("00") + ":" + this._Minute.ToString("00"));
    }
}
