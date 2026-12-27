using System;
using UnityEngine;

/// <summary>
/// Đường bay của vật ném.
/// Object gốc chỉ trượt trên mặt phẳng (như cái bóng của nó) nên va chạm và thứ tự che nhau luôn đúng với nhà, chó, Player.
/// Độ cao là một con số riêng, ItemThrowableModel dùng số đó để nâng hình lên: nhờ vậy vật bay vồng như ném thật.
/// </summary>
public class ItemThrowableInputMovement : ObjInputMovement
{
    [Header("Flight")]
    [SerializeField] protected float _Speed_Move;
    [SerializeField] protected Vector2 _Target_Pos;

    [Tooltip("Bay xa nhất chừng này unit. Đích ở xa hơn thì rơi xuống đất giữa đường")]
    [SerializeField] protected float _MaxDistance = 14f;
    public float MaxDistance => this._MaxDistance;

    [Tooltip("Ném rất gần vẫn bay ít nhất chừng này giây, để mắt kịp thấy")]
    [SerializeField] protected float _MinFlightTime = .3f;

    [Header("Arc")]
    [Tooltip("Độ vồng tính theo quãng đường, kèm mức thấp nhất và cao nhất (unit)")]
    [SerializeField] protected float _ArcPerDistance = .16f;
    [SerializeField] protected Vector2 _ArcLimit = new Vector2(.6f, 1.8f);

    [Tooltip("Lượn sang bên so với đường thẳng, tính theo quãng đường. 0 = không lượn")]
    [SerializeField] protected float _SideCurve = .2f;

    [Header("Height (so với object gốc, gốc nằm ngang thân nhân vật)")]
    [SerializeField] protected float _HitHeight = .1f;
    [SerializeField] protected float _GroundHeight = -.6f;
    public float GroundHeight => this._GroundHeight;

    /// <summary>
    /// Bay hết đường (tới đích hoặc rơi xuống đất) mà chưa bị gì chặn lại.
    /// </summary>
    public event Action OnFlightEnded;

    public bool IsFlying { get; private set; }

    public Vector2 StartPosition { get; private set; }
    public Vector2 FlightDirection { get; private set; } = Vector2.right;

    private Transform _Follow;          // con chó đang nhắm, vật ném bẻ dần theo nó
    private Vector2 _SideOffset;
    private float _StartHeight;
    private float _EndHeight;
    private float _Arc;
    private float _Duration;
    private float _Elapsed;

    public virtual void SetSpeedThrowOverall(float speed) => this._Speed_Move = speed;
    public virtual void SetTargetFollow(Vector2 Pos_des) => this._Target_Pos = Pos_des;

    protected override void OnDisable()
    {
        base.OnDisable();

        this.Stop();
    }

    /// <summary>
    /// Bắt đầu bay từ vị trí hiện tại. follow khác null thì đích đi theo con chó đó.
    /// </summary>
    public virtual void Launch(Vector2 target, Transform follow, float startHeight)
    {
        this.StartPosition = this._ObjCtrl.transform.position;

        Vector2 path = target - this.StartPosition;
        float distance = path.magnitude;

        if (distance > .01f) this.FlightDirection = path / distance;

        if (distance > this._MaxDistance)
        {
            distance = this._MaxDistance;
            target = this.StartPosition + this.FlightDirection * distance;
            follow = null;
        }

        this._Target_Pos = target;
        this._Follow = follow;

        this._StartHeight = startHeight;
        this._EndHeight = follow != null ? this._HitHeight : this._GroundHeight;

        this._Arc = Mathf.Clamp(distance * this._ArcPerDistance, this._ArcLimit.x, this._ArcLimit.y);
        this._SideOffset = this.GetSideOffset(distance);

        this._Duration = Mathf.Max(this._MinFlightTime, distance / Mathf.Max(.1f, this._Speed_Move));
        this._Elapsed = 0f;

        this.IsFlying = true;
    }

    public virtual void Stop()
    {
        this.IsFlying = false;
        this._Follow = null;
        this._Output_Velocity = Vector2.zero;
    }

    // ObjMovement gọi mỗi FixedUpdate
    public override Vector2 OutputMovement()
    {
        if (this._ObjCtrl == null || !this.IsFlying) return Vector2.zero;

        // Bay hết đường ở nhịp trước, giờ mới báo để object đứng đúng ngay điểm cuối
        if (this._Elapsed >= this._Duration)
        {
            this.Stop();
            this.OnFlightEnded?.Invoke();
            return Vector2.zero;
        }

        this._Elapsed = Mathf.Min(this._Elapsed + Time.fixedDeltaTime, this._Duration);

        this.UpdateTarget();

        Vector2 current = this._ObjCtrl.transform.position;

        if (this._ObjCtrl.ObjMovement != null && this._ObjCtrl.ObjMovement.Rigidbody2D != null)
            current = this._ObjCtrl.ObjMovement.Rigidbody2D.position;

        Vector2 step = this.GetGroundPosition(this._Elapsed / this._Duration) - current;

        if (step.sqrMagnitude > .0001f) this.FlightDirection = step.normalized;

        this._Output_Velocity = step / Time.fixedDeltaTime;
        return this._Output_Velocity;
    }

    protected virtual void UpdateTarget()
    {
        if (this._Follow == null) return;

        // Con chó biến mất hoặc chạy quá xa: giữ điểm cuối cùng, dép rơi ở đó
        if (!this._Follow.gameObject.activeInHierarchy ||
            ((Vector2)this._Follow.position - this.StartPosition).sqrMagnitude > this._MaxDistance * this._MaxDistance * 1.5f)
        {
            this._Follow = null;
            return;
        }

        this._Target_Pos = this._Follow.position;
    }

    // Đường cong bậc hai: đích kéo dần về phía mình nên đổi đích giữa chừng vẫn mượt, không bẻ góc
    protected virtual Vector2 GetGroundPosition(float progress)
    {
        Vector2 middle = (this.StartPosition + this._Target_Pos) * .5f + this._SideOffset;
        float back = 1f - progress;

        return back * back * this.StartPosition +
               2f * back * progress * middle +
               progress * progress * this._Target_Pos;
    }

    // Ném ngang đã thấy rõ độ vồng nên lượn ít; ném lên hoặc xuống thì lượn nhiều hơn cho khỏi thẳng đuột.
    // Mỗi lần ném lệch một kiểu.
    protected virtual Vector2 GetSideOffset(float distance)
    {
        if (this._SideCurve <= 0f) return Vector2.zero;

        Vector2 side = new Vector2(-this.FlightDirection.y, this.FlightDirection.x);

        float amount = distance * this._SideCurve *
                       Mathf.Lerp(.45f, 1f, Mathf.Abs(this.FlightDirection.y)) *
                       UnityEngine.Random.Range(.7f, 1.15f);

        return side * (UnityEngine.Random.value < .5f ? -amount : amount);
    }

    /// <summary>
    /// Đã bay được bao nhiêu phần quãng đường (0..1).
    /// Tính theo thời gian khung hình (không theo nhịp vật lý) nên hình không bị giật.
    /// </summary>
    public virtual float GetProgress()
    {
        if (this._Duration <= 0f) return 1f;

        float elapsed = this._Elapsed;

        if (this.IsFlying) elapsed += Time.time - Time.fixedTime - Time.fixedDeltaTime;

        return Mathf.Clamp01(elapsed / this._Duration);
    }

    /// <summary>
    /// Độ cao của hình ngay lúc này, so với object gốc.
    /// </summary>
    public virtual float GetHeight()
    {
        float progress = this.GetProgress();

        return Mathf.Lerp(this._StartHeight, this._EndHeight, progress) +
               4f * this._Arc * progress * (1f - progress);
    }
}
