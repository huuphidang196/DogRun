using UnityEngine;

public class DogJumpingAbility : DogAbilityBase
{
    [Header("Jump Trigger")]
    [SerializeField] private CircleCollider2D _AbilityTrigger;
    [SerializeField] protected float _Radius = 1.2f;
    protected override void LoadComponents()
    {
        base.LoadComponents();

        this.LoadCollider2D();
    }

    protected virtual void LoadCollider2D()
    {
        if (this._AbilityTrigger != null) return;

        this._AbilityTrigger = GetComponent<CircleCollider2D>();

        this._AbilityTrigger.isTrigger = true;
        this._AbilityTrigger.radius = this._Radius;
    }

    protected virtual void OnTriggerEnter2D(Collider2D other)
    {
        if (this._IsActive) return;

        ItemThrowableInteraction item = other.GetComponent<ItemThrowableInteraction>();

        if (item == null) return;

        if (!this.CanJumpOver(item)) return;

        this.TryActivate();
    }

    protected virtual bool CanJumpOver(ItemThrowableInteraction item)
    {
        if (item == null) return false;

        // Chuối còn đang bay thì chưa có gì để nhảy qua
        if (item.IsTrap && !item.IsArmed) return false;

        DogConfigSO config = this.DogObjCtrl.DogConfig;

        if (config == null) return false;

        switch (item.ItemType)
        {
            case ThrowableItemType.Banana:
                return config.CanJumpOverBanana;

            case ThrowableItemType.Slipper:
                return config.CanJumpOverSlipper &&
                       this.DogObjCtrl.DogInputData.VisionDetected;

            default:
                return false;
        }
    }

    protected override void OnAbilityStarted()
    {
        base.OnAbilityStarted();

        this.DogObjCtrl.DogInputMovement.ChangeSpeed(
            this.DogObjCtrl.DogConfig.SpeedAbility
        );

        this.DogObjCtrl.DogModel.Play(
            DogAnimationState.Jump
        );
    }

    public virtual bool ShouldIgnoreStun(ObjInteraction sender)
    {
        if (!this._IsActive) return false;

        ItemThrowableInteraction item =
            sender as ItemThrowableInteraction;

        if (item == null) return false;

        return this.CanJumpOver(item);
    }

    protected override void OnAbilityEnded()
    {
        base.OnAbilityEnded();

        // Khôi phục tốc độ theo trạng thái AI hiện tại
        this.DogObjCtrl.DogInputMovement.ChangeSpeedData(this.DogObjCtrl.DogBrain.CurrentState);

        this.RestoreAnimation();
    }

    protected virtual void RestoreAnimation()
    {
        switch (this.DogObjCtrl.DogBrain.CurrentState)
        {
            case DogState.Idle:
                this.DogObjCtrl.DogModel.Play(
                    DogAnimationState.Idle
                );
                break;

            case DogState.Patrol:
            case DogState.Inspect:
            case DogState.ReturnHome:
                this.DogObjCtrl.DogModel.Play(
                    DogAnimationState.Walk
                );
                break;

            case DogState.Search:
                this.DogObjCtrl.DogModel.Play(
                    DogAnimationState.Search
                );
                break;

            case DogState.Chase:
                this.DogObjCtrl.DogModel.Play(
                    DogAnimationState.Run
                );
                break;

            case DogState.Attack:
                this.DogObjCtrl.DogModel.Play(
                    DogAnimationState.Attack
                );
                break;

            case DogState.Stun:
                this.DogObjCtrl.DogModel.Play(
                    DogAnimationState.Stun
                );
                break;

            case DogState.Sleep:
                this.DogObjCtrl.DogModel.Play(
                    DogAnimationState.Sleep
                );
                break;
        }
    }
}
