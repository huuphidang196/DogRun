using UnityEngine;

/// <summary>
/// Vì sao vật ném biến mất: mỗi lý do có một kiểu biến mất riêng (xem ItemThrowableModel).
/// </summary>
public enum ThrowEndReason
{
    TimeOut,        // hết giờ
    HitDog,         // dép trúng chó, hoặc chó giẫm phải chuối
    HitObstacle,    // trúng nhà, tường, rào, gốc cây...
    Missed,         // dép bay hết đường mà không trúng gì
    Splash,         // rơi xuống nước
    OutOfView       // bay ra ngoài màn hình
}

public class ItemThrowableDespawn : ObjDespawnByTime
{
    public ItemThrowableCtrl ItemThrowableCtrl => this._ObjCtrl as ItemThrowableCtrl;

    /// <summary>Vật ném vừa hết nhiệm vụ: (vật, vì sao). Tiếng động nghe sự kiện này.</summary>
    public static event System.Action<ItemThrowableCtrl, ThrowEndReason> OnEnded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => OnEnded = null;

    private bool _IsDespawning;
    public bool IsDespawning => this._IsDespawning;

    private ThrowEndReason _Reason;
    private Vector2 _Direction;

    protected override void OnEnable()
    {
        this._IsDespawning = false;

        base.OnEnable();
    }

    public override void Despawn() => this.Despawn(ThrowEndReason.TimeOut, Vector2.zero);

    /// <summary>
    /// direction: hướng của cú va chạm, để hình văng đi cho đúng phía.
    /// </summary>
    public virtual void Despawn(ThrowEndReason reason, Vector2 direction)
    {
        if (this._IsDespawning) return;

        this._IsDespawning = true;
        this._Reason = reason;
        this._Direction = direction;
        OnEnded?.Invoke(this.ItemThrowableCtrl, reason);

        // Đã ra khỏi màn hình thì không cần diễn gì nữa
        if (reason == ThrowEndReason.OutOfView && this._Spawner != null)
        {
            this._Spawner.DespawnObject(this._ObjCtrl.transform);
            return;
        }

        base.Despawn();
    }

    // Chạy ngay khi bắt đầu biến mất, object còn tồn tại thêm _Time_DespawnDelay giây để diễn
    protected override void OnDespawnTriggered()
    {
        if (this.ItemThrowableCtrl == null || this.ItemThrowableCtrl.ItemThrowableModel == null) return;

        this.ItemThrowableCtrl.ItemThrowableModel.PlayLeave(
            this._Reason, this._Direction, this._Time_DespawnDelay);
    }
}
