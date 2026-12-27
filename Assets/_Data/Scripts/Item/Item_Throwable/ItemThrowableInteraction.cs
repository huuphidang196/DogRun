using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Va chạm của vật ném.
/// - Dép: có tác dụng khi đang bay. Trúng chó thì chó choáng, trúng vật cản hoặc bay hết đường thì biến mất.
/// - Chuối: là cái bẫy, chỉ có tác dụng khi đã nằm trên đất. Rơi trúng vật cản hay xuống nước thì biến mất.
/// </summary>
public class ItemThrowableInteraction : ObjInteraction
{
    public ItemThrowableCtrl ItemThrowableCtrl => this._ObjCtrl as ItemThrowableCtrl;

    protected bool _HasInteracted = false; // 👉 cờ chặn xử lý nhiều lần

    [Header("Throwable Item")]
    [SerializeField] private ThrowableItemType _ItemType;

    public ThrowableItemType ItemType => this._ItemType;

    [Tooltip("Dép đang bay cao hơn mức này (so với thân chó) thì lướt qua đầu, không tính là trúng")]
    [SerializeField] protected float _HitDogHeight = .9f;

    [Tooltip("Mép nước. Đường ném cắt mép nước một lần nghĩa là rơi xuống nước")]
    [SerializeField] protected LayerMask _WaterMask;

    protected bool _IsOnGround = false;
    private const float BONE_TIME = 5f;

    public bool IsTrap => this._ItemType == ThrowableItemType.Banana || this._ItemType == ThrowableItemType.Bone;

    /// <summary>Mục tiêu không phải chó mà dép đang nhắm (quả cầu trên mái, chim sẻ, gà chọi).</summary>
    public ThrowTarget Aim { get; set; }

    /// <summary>
    /// Lúc này chạm vào chó thì có tác dụng không.
    /// </summary>
    public bool IsArmed => !this._HasInteracted && this.IsTrap == this._IsOnGround;

    // Chó đã nhảy né món này: bỏ qua nó cho tới khi nó đi khỏi, nếu không vừa đáp xuống là giẫm phải ngay
    private readonly HashSet<Collider2D> _DodgedDogs = new HashSet<Collider2D>();

    private static readonly RaycastHit2D[] _Hits = new RaycastHit2D[16];

    protected override void OnEnable()
    {
        base.OnEnable();
        // Reset lại mỗi lần được spawn lại từ pool — quan trọng vì object tái sử dụng
        this._HasInteracted = false;
        this._IsOnGround = false;
        this._DodgedDogs.Clear();
        this.Aim = null;

        if (this.ItemThrowableCtrl != null && this.ItemThrowableCtrl.ItemThrowableInputMovement != null)
            this.ItemThrowableCtrl.ItemThrowableInputMovement.OnFlightEnded += this.HandleFlightEnded;
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        if (this.ItemThrowableCtrl != null && this.ItemThrowableCtrl.ItemThrowableInputMovement != null)
            this.ItemThrowableCtrl.ItemThrowableInputMovement.OnFlightEnded -= this.HandleFlightEnded;
    }

    protected override void LoadComponents()
    {
        base.LoadComponents();

        this.LoadItemType();
    }

    protected virtual void LoadItemType()
    {
        if (this._ItemType != ThrowableItemType.None) return;
        if (this.ItemThrowableCtrl == null) return;

        // Tên lúc chạy có thêm hậu tố: "Slipper(Clone)", "Slipper_1"...
        string itemName = this.ItemThrowableCtrl.gameObject.name.Split('(', '_', ' ')[0];

        if (Enum.TryParse(
            itemName,
            true,
            out ThrowableItemType itemType))
        {
            this._ItemType = itemType;
        }
        else
        {
            Debug.LogWarning(
                $"Cannot parse ThrowableItemType from GameObject name: {itemName}",
                this
            );
        }
    }

    private void OnTriggerEnter2D(Collider2D other) => this.TryInteract(other);

    // Dép hạ dần xuống người chó, chuối rơi ngay dưới chân chó: đã chạm từ trước nên phải xét tiếp ở đây
    private void OnTriggerStay2D(Collider2D other) => this.TryInteract(other);

    private void OnTriggerExit2D(Collider2D other) => this._DodgedDogs.Remove(other);

    protected virtual void TryInteract(Collider2D other)
    {
        if (this._HasInteracted) return; // 👉 đã xử lý rồi thì bỏ qua mọi va chạm tiếp theo

        // Vùng trigger (khu ruộng, khu chợ, tầm nhảy của chó) không phải vật cản
        if (other.isTrigger) return;
        if (!IsTarget(other.gameObject)) return;
        if (this._DodgedDogs.Contains(other)) return;

        this.Interact(other.gameObject);
    }

    public override void Interact(GameObject target)
    {
        if (this.CheckIsDog(target))
        {
            if (this.CanTouchDog()) this.ProcessInteractWithDog(target);
            return;
        }

        if (this.CheckIsObstacle(target))
        {
            if (!this._IsOnGround) this.ProcessInteractWithObstacle(target);
        }
    }

    // =========================================================
    // VẬT CẢN, NƯỚC
    // =========================================================

    protected virtual bool CheckIsObstacle(GameObject target)
    {
        if (target == null) return false;

        // Bãi cỏ cũng ở layer Obstacle (để A* né) nhưng vật ném bay qua được
        if (target.CompareTag("Grass")) return false;

        return target.layer == LayerMask.NameToLayer("Obstacle") ||
               target.layer == LayerMask.NameToLayer("Environment");
    }

    protected virtual void ProcessInteractWithObstacle(GameObject target)
    {
        // Nhắm món ở trên cao thì dép bay qua mái nhà, cành cây
        if (this.Aim != null && this.Aim.IsHigh) return;

        this.EndThrow(ThrowEndReason.HitObstacle, this.GetFlightDirection());
    }

    protected virtual void HandleFlightEnded()
    {
        if (this._HasInteracted) return;
        if (this.TryHitAim()) return;

        this._IsOnGround = true;

        if (this.CheckFallIntoWater())
        {
            this.EndThrow(ThrowEndReason.Splash, Vector2.zero);
            return;
        }

        if (!this.IsTrap)
        {
            if (this._ItemType == ThrowableItemType.RattleDrum) RattleDrumLure.Play(this._ObjCtrl.transform.position);
            this.EndThrow(ThrowEndReason.Missed, this.GetFlightDirection());
            return;
        }

        if (this.ItemThrowableCtrl.ItemThrowableModel != null)
            this.ItemThrowableCtrl.ItemThrowableModel.PlayLand();
    }

    // Bay hết đường mà mục tiêu vẫn ở gần thì trúng
    protected virtual bool TryHitAim()
    {
        ThrowTarget aim = this.Aim;
        this.Aim = null;
        if (aim == null || this.IsTrap || this._ItemType == ThrowableItemType.RattleDrum) return false;
        if (Vector2.Distance(this._ObjCtrl.transform.position, aim.Point) > aim.HitRadius + .35f) return false;

        aim.Hit(this.GetFlightDirection());
        this.EndThrow(ThrowEndReason.HitDog, this.GetFlightDirection());
        return true;
    }

    protected virtual bool CheckFallIntoWater()
    {
        if (this._WaterMask == 0) return false;

        Vector2 start = this.ItemThrowableCtrl.ItemThrowableInputMovement.StartPosition;
        int count = Physics2D.LinecastNonAlloc(start, this._ObjCtrl.transform.position, _Hits, this._WaterMask);

        // Người ném đứng trên bờ: cắt mép nước 1 lần là đang ở dưới nước, 2 lần là đã qua bờ bên kia
        return count % 2 == 1;
    }

    // =========================================================
    // CHÓ
    // =========================================================

    protected virtual bool CanTouchDog()
    {
        if (!this.IsArmed) return false;
        if (this.IsTrap) return true;

        return this.ItemThrowableCtrl.ItemThrowableInputMovement.GetHeight() <= this._HitDogHeight;
    }

    protected virtual void ProcessInteractWithDog(GameObject target)
    {
        DogObjCtrl DogCtrl = target.GetComponent<DogObjCtrl>();
        if (DogCtrl == null) return;

        bool wasStun = DogCtrl.DogReceiver.IsStun;

        // Con chó đã choáng sẵn thì không giẫm phải chuối nữa
        if (wasStun && this.IsTrap) return;

        // Khúc xương: dừng lại gặm lâu hơn lúc trượt vỏ chuối
        if (this._ItemType == ThrowableItemType.Bone) DogCtrl.DogReceiver.StartChew(BONE_TIME);

        DogCtrl.DogReceiver.Receive(this);

        // Chó nhảy né được: dép bay tiếp, chuối vẫn nằm đó
        if (!DogCtrl.DogReceiver.IsStun)
        {
            this._DodgedDogs.Add(target.GetComponent<Collider2D>());
            return;
        }

        Vector2 direction = this.IsTrap && DogCtrl.AIPath != null
            ? (Vector2)DogCtrl.AIPath.velocity
            : this.GetFlightDirection();

        this.EndThrow(ThrowEndReason.HitDog, direction);
    }

    protected virtual bool CheckIsDog(GameObject target)
    {
        if (target == null) return false;
        DogObjCtrl dog = target.GetComponent<DogObjCtrl>();
        if (dog == null) return false;
        return dog.DogReceiver != null;
    }

    // =========================================================
    // KẾT THÚC
    // =========================================================

    protected virtual Vector2 GetFlightDirection() =>
        this.ItemThrowableCtrl.ItemThrowableInputMovement.FlightDirection;

    protected virtual void EndThrow(ThrowEndReason reason, Vector2 direction)
    {
        this._HasInteracted = true; // 👉 khóa NGAY khi xác nhận sẽ xử lý, tránh race giữa nhiều trigger cùng frame

        this.ItemThrowableCtrl.ItemThrowableInputMovement.Stop();
        this.ItemThrowableCtrl.ItemThrowableDespawn.Despawn(reason, direction);
    }
}
