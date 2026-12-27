using UnityEngine;

/// <summary>
/// Cho một hình trên giao diện chuyển động nhẹ: nhấp nhô, đung đưa, phồng xẹp, hoặc trôi ngang rồi quay lại (mây, cò).
/// </summary>
public class UIFloat : StandMonoBehaviour
{
    [SerializeField] protected RectTransform _Rect;
    [Header("Nhấp nhô")]
    [SerializeField] protected Vector2 _Move = Vector2.zero;
    [SerializeField] protected Vector2 _MoveSpeed = Vector2.one;
    [Header("Đung đưa (độ)")]
    [SerializeField] protected float _Rotate = 0f;
    [SerializeField] protected float _RotateSpeed = 1f;
    [Header("Phồng xẹp")]
    [SerializeField] protected float _Scale = 0f;
    [SerializeField] protected float _ScaleSpeed = 1f;
    [Header("Trôi ngang (đơn vị mỗi giây), đi hết Range thì vòng lại")]
    [SerializeField] protected float _DriftSpeed = 0f;
    [SerializeField] protected float _DriftRange = 0f;
    [SerializeField] protected float _Phase = 0f;

    private Vector2 _HomePosition;
    private Vector3 _HomeScale;
    private float _HomeAngle;
    private float _Time;
    private float _Drift;

    protected override void LoadComponents()
    {
        base.LoadComponents();
        if (this._Rect == null) this._Rect = this.transform as RectTransform;
    }

    protected override void Awake()
    {
        base.Awake();

        this._HomePosition = this._Rect.anchoredPosition;
        this._HomeScale = this._Rect.localScale;
        this._HomeAngle = this._Rect.localEulerAngles.z;
        this._Time = this._Phase;
    }

    protected virtual void Update()
    {
        float step = Mathf.Min(Time.unscaledDeltaTime, .05f);
        this._Time += step;

        Vector2 position = this._HomePosition + new Vector2(
            this._Move.x * Mathf.Sin(this._Time * this._MoveSpeed.x),
            this._Move.y * Mathf.Sin(this._Time * this._MoveSpeed.y + .8f)
        );

        if (this._DriftSpeed != 0f && this._DriftRange > 0f)
        {
            this._Drift += this._DriftSpeed * step;
            if (Mathf.Abs(this._Drift) > this._DriftRange) this._Drift = -Mathf.Sign(this._DriftSpeed) * this._DriftRange;
            position.x += this._Drift;
        }

        this._Rect.anchoredPosition = position;

        if (this._Rotate != 0f)
            this._Rect.localRotation = Quaternion.Euler(
                0f, 0f, this._HomeAngle + this._Rotate * Mathf.Sin(this._Time * this._RotateSpeed));

        if (this._Scale != 0f)
            this._Rect.localScale = this._HomeScale * (1f + this._Scale * Mathf.Sin(this._Time * this._ScaleSpeed));
    }
}
