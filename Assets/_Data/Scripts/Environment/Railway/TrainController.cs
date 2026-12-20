using UnityEngine;

public enum TrainState
{
    Waiting,        // Đang ở ngoài khung hình, chờ chuyến kế tiếp
    Approaching,    // Từ đầu đường ray chạy tới ga
    AtStation,      // Dừng ở ga
    Leaving         // Rời ga, chạy khuất khung hình
}

/// <summary>
/// Tàu hoả chạy theo chu kỳ, từ trên xuống dưới (trục -Y).
/// Vị trí của object chính là mũi tàu. Hai đầu đường chạy nằm ngoài tầm nhìn của camera,
/// nên người chơi chỉ thấy tàu chạy vào rồi chạy khuất.
/// Rung lắc, khói, đèn do Animator lo (bool "Running").
/// </summary>
public class TrainController : StandMonoBehaviour
{
    private const string PARAM_RUNNING = "Running";

    // Vẫn nhích tối thiểu khi sắp dừng hẳn, tránh tiến tới ga mãi mà không chạm
    private const float MIN_CREEP_SPEED = 0.35f;

    [Header("Đường chạy: toạ độ Y (thế giới) của mũi tàu")]
    [SerializeField] private float _StartY = 52f;
    [SerializeField] private float _StationY = -1.5f;
    [SerializeField] private float _EndY = -118f;

    [Header("Tốc độ (unit/giây)")]
    [SerializeField] private float _CruiseSpeed = 13f;
    [SerializeField] private float _Acceleration = 3.2f;

    [Header("Chu kỳ (giây)")]
    [SerializeField] private float _FirstDelay = 5f;
    [SerializeField] private Vector2 _WaitTime = new Vector2(15f, 30f);
    [SerializeField, Range(0f, 1f)] private float _StopChance = 0.7f;
    [SerializeField] private float _StopTime = 6f;

    [Tooltip("Gác chắn hạ và đèn đỏ trước khi tàu xuất hiện bao lâu")]
    [SerializeField] private float _WarningTime = 3f;

    [Header("References")]
    [SerializeField] private Animator _Animator;

    [Header("Debug")]
    [SerializeField] private TrainState _State = TrainState.Waiting;
    [SerializeField] private float _Speed;
    [SerializeField] private float _Timer;
    [SerializeField] private float _Length;

    private bool _WillStop;

    public TrainState State => this._State;
    public float Speed => this._Speed;

    protected override void LoadComponents()
    {
        base.LoadComponents();

        if (this._Animator == null)
            this._Animator = GetComponent<Animator>();
    }

    protected override void Start()
    {
        base.Start();

        this._Length = this.MeasureLength();
        this.EnterWaiting(this._FirstDelay);
    }

    protected virtual void Update()
    {
        switch (this._State)
        {
            case TrainState.Waiting:
                this._Timer -= Time.deltaTime;
                if (this._Timer <= 0f) this.EnterApproaching();
                break;

            case TrainState.Approaching:
                this.Approach();
                break;

            case TrainState.AtStation:
                this._Timer -= Time.deltaTime;
                if (this._Timer <= 0f) this.EnterLeaving();
                break;

            case TrainState.Leaving:
                this.Accelerate();
                this.Move();
                if (this.transform.position.y <= this._EndY)
                    this.EnterWaiting(Random.Range(this._WaitTime.x, this._WaitTime.y));
                break;
        }
    }

    /// <summary>
    /// Đoạn ray tại toạ độ y có đang (hoặc sắp) bị tàu chiếm không.
    /// Gác chắn và đèn tín hiệu dùng hàm này.
    /// </summary>
    public virtual bool IsTrackBusy(float y)
    {
        if (this._State == TrainState.Waiting)
            return this._Timer <= this._WarningTime;

        float tailY = this.transform.position.y + this._Length;

        return tailY > y;
    }

    // =========================================================
    // STATE
    // =========================================================

    protected virtual void EnterWaiting(float time)
    {
        this._State = TrainState.Waiting;
        this._Timer = time;
        this._Speed = 0f;

        this.SetPositionY(this._StartY);
        this.SetCarsVisible(false);
        this.UpdateAnimator();
    }

    protected virtual void EnterApproaching()
    {
        this._State = TrainState.Approaching;
        this._Speed = this._CruiseSpeed;
        this._WillStop = Random.value <= this._StopChance;

        this.SetCarsVisible(true);
        this.UpdateAnimator();
    }

    protected virtual void EnterAtStation()
    {
        this._State = TrainState.AtStation;
        this._Speed = 0f;
        this._Timer = this._StopTime;

        this.SetPositionY(this._StationY);
        this.UpdateAnimator();
    }

    protected virtual void EnterLeaving()
    {
        this._State = TrainState.Leaving;
        this.UpdateAnimator();
    }

    // =========================================================
    // MOVE
    // =========================================================

    protected virtual void Approach()
    {
        float distance = this.transform.position.y - this._StationY;

        if (!this._WillStop)
        {
            this.Move();
            if (distance <= 0f) this.EnterLeaving();
            return;
        }

        // Tốc độ lớn nhất mà vẫn kịp phanh êm đúng vạch: v² = 2as
        float brakeSpeed = Mathf.Sqrt(2f * this._Acceleration * Mathf.Max(distance, 0f));

        this._Speed = Mathf.Max(
            Mathf.Min(this._CruiseSpeed, brakeSpeed),
            MIN_CREEP_SPEED
        );

        if (distance <= this._Speed * Time.deltaTime)
        {
            this.EnterAtStation();
            return;
        }

        this.Move();
        this.UpdateAnimator();
    }

    protected virtual void Accelerate()
    {
        this._Speed = Mathf.MoveTowards(
            this._Speed,
            this._CruiseSpeed,
            this._Acceleration * Time.deltaTime
        );

        this.UpdateAnimator();
    }

    protected virtual void Move()
    {
        this.SetPositionY(
            this.transform.position.y - this._Speed * Time.deltaTime
        );
    }

    protected virtual void SetPositionY(float y)
    {
        Vector3 position = this.transform.position;
        position.y = y;
        this.transform.position = position;
    }

    // =========================================================
    // VISUAL
    // =========================================================

    protected virtual void UpdateAnimator()
    {
        if (this._Animator == null) return;

        // Tàu chạy càng nhanh thì toa lắc càng nhanh
        this._Animator.SetBool(PARAM_RUNNING, this._State != TrainState.AtStation);
        this._Animator.speed = this._State == TrainState.AtStation
            ? 1f
            : Mathf.Lerp(0.35f, 1f, this._Speed / Mathf.Max(0.01f, this._CruiseSpeed));
    }

    protected virtual void SetCarsVisible(bool visible)
    {
        foreach (Transform car in this.transform)
            car.gameObject.SetActive(visible);
    }

    protected virtual float MeasureLength()
    {
        float top = this.transform.position.y;

        foreach (SpriteRenderer sprite in GetComponentsInChildren<SpriteRenderer>(true))
            top = Mathf.Max(top, sprite.bounds.max.y);

        return top - this.transform.position.y;
    }
}
