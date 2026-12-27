using UnityEngine;

/// <summary>
/// Player đang ôm món đồ của nhiệm vụ: hiện món đồ trước ngực và chạy chậm lại.
/// </summary>
public class PlayerCarry : PlayerCtrlAbstract
{
    [SerializeField] protected SpriteRenderer _Renderer;

    [Tooltip("Ôm đồ thì tốc độ còn lại bao nhiêu phần")]
    [SerializeField, Range(.3f, 1f)] protected float _SpeedFactor = .82f;

    [Tooltip("Vị trí món đồ khi quay mặt sang phải")]
    [SerializeField] protected Vector2 _HoldOffset = new Vector2(.5f, -.04f);

    [Tooltip("Trên tay thì nhỏ hơn lúc nằm dưới đất một chút")]
    [SerializeField, Range(.4f, 1.2f)] protected float _HoldScale = .85f;

    // Món đồ cùng order với người và cây cối (đi sau cây thì cả người lẫn đồ đều bị che), chỉ nhích ra trước người một chút
    private const float SORT_GAP = .02f;

    public bool IsCarrying { get; private set; }
    /// <summary>Đang ôm món to (mâm cỗ, xô nước): không chui vào đống rơm được.</summary>
    public bool IsCarryingBig { get; private set; }

    protected override void Start()
    {
        base.Start();
        if (!this.IsCarrying) this.Drop();
    }

    /// <param name="height">Chiều cao món đồ lúc nằm trong sân (ItemHeight trong MissionSO)</param>
    /// <param name="speedFactor">Tốc độ còn lại khi ôm món này. 0 = dùng số mặc định _SpeedFactor</param>
    public virtual void Carry(Sprite sprite, float height, float speedFactor = 0f)
    {
        this.IsCarrying = true;
        this.IsCarryingBig = speedFactor > 0f && speedFactor < this._SpeedFactor;

        this._Renderer.sprite = sprite;
        this._Renderer.transform.localScale = Vector3.one * MissionItem.GetScale(sprite, height * this._HoldScale);
        this._Renderer.enabled = true;

        this.SetSpeedFactor(speedFactor > 0f ? speedFactor : this._SpeedFactor);
    }

    public virtual void Drop()
    {
        this.IsCarrying = false;
        this.IsCarryingBig = false;
        if (this._Renderer != null) this._Renderer.enabled = false;

        this.SetSpeedFactor(1f);
    }

    protected virtual void SetSpeedFactor(float factor)
    {
        if (this.PlayerCtrl != null && this.PlayerCtrl.ObjInputMovement is PlayerInputMovement movement)
            movement.SpeedFactor = factor;
    }

    protected virtual void LateUpdate()
    {
        if (!this.IsCarrying) return;

        Transform model = this.PlayerCtrl.PlayerModel.transform;
        Transform item = this._Renderer.transform;

        float side = model.localScale.x < 0f ? -1f : 1f;
        float speed = this.PlayerCtrl.ObjMovement.Rigidbody2D.velocity.magnitude;
        float bounce = speed > .1f ? Mathf.Abs(Mathf.Sin(Time.time * 11f)) * .07f : 0f;

        item.localPosition = new Vector3(this._HoldOffset.x * side, this._HoldOffset.y + bounce, 0f);

        // Thứ tự che khuất tính theo y + z
        Vector3 position = item.position;
        position.z = model.position.y + model.position.z - SORT_GAP - position.y;
        item.position = position;
    }
}
