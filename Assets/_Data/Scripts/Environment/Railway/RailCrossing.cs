using UnityEngine;

/// <summary>
/// Gác chắn và đèn tín hiệu đường tàu: có tàu thì hạ cần, bật đèn đỏ, chớp đèn báo.
/// Cột nào không có cần chắn (hoặc không có đèn) thì để trống phần đó.
/// </summary>
public class RailCrossing : StandMonoBehaviour
{
    [SerializeField] private TrainController _Train;

    [Header("Cần chắn")]
    [SerializeField] private Transform _Arm;
    [SerializeField] private float _LoweredAngle = -51f;
    [SerializeField] private float _MoveTime = 1.6f;

    [Header("Đèn chớp cảnh báo")]
    [SerializeField] private SpriteRenderer _WarningLamp;
    [SerializeField] private float _BlinkSpeed = 2.2f;

    [Header("Đèn tín hiệu")]
    [SerializeField] private SpriteRenderer _Signal;
    [SerializeField] private Sprite _GoSprite;
    [SerializeField] private Sprite _StopSprite;

    private float _Angle;

    protected override void LoadComponents()
    {
        base.LoadComponents();

        if (this._Train == null)
            this._Train = FindObjectOfType<TrainController>();
    }

    protected virtual void Update()
    {
        if (this._Train == null) return;

        bool isBusy = this._Train.IsTrackBusy(this.transform.position.y);

        this.UpdateArm(isBusy);
        this.UpdateWarningLamp(isBusy);
        this.UpdateSignal(isBusy);
    }

    protected virtual void UpdateArm(bool isBusy)
    {
        if (this._Arm == null) return;

        this._Angle = Mathf.MoveTowards(
            this._Angle,
            isBusy ? this._LoweredAngle : 0f,
            Mathf.Abs(this._LoweredAngle) / Mathf.Max(0.01f, this._MoveTime) * Time.deltaTime
        );

        this._Arm.localRotation = Quaternion.Euler(0f, 0f, this._Angle);
    }

    protected virtual void UpdateWarningLamp(bool isBusy)
    {
        if (this._WarningLamp == null) return;

        Color color = this._WarningLamp.color;

        color.a = isBusy && Mathf.Repeat(Time.time * this._BlinkSpeed, 1f) < 0.5f
            ? 0.95f
            : 0f;

        this._WarningLamp.color = color;
    }

    protected virtual void UpdateSignal(bool isBusy)
    {
        if (this._Signal == null) return;

        Sprite sprite = isBusy ? this._StopSprite : this._GoSprite;

        if (sprite != null && this._Signal.sprite != sprite)
            this._Signal.sprite = sprite;
    }
}
