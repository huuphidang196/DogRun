
using UnityEngine;

public abstract class DogAbilityBase : DogCtrlAbstract
{
    [Header("Ability")]
    [SerializeField] protected bool _IsActive;

    protected float _AbilityTimer;

    public bool IsActive => this._IsActive;
    public float AbilityTimer => this._AbilityTimer;

    protected virtual void Update()
    {
        if (!this._IsActive) return;

        this.ProcessAbility();
    }

    protected virtual bool CanActivate()
    {
        return this.DogObjCtrl != null &&
               this.DogObjCtrl.DogConfig != null;
    }

    protected virtual bool TryActivate()
    {
        if (this._IsActive) return false;
        if (!this.CanActivate()) return false;

        this.ActivateAbility();
        return true;
    }

    protected virtual void ActivateAbility()
    {
        this._IsActive = true;

        this._AbilityTimer =
            this.DogObjCtrl.DogConfig.DogAbilityTimer;

        this.OnAbilityStarted();
    }

    protected virtual void OnAbilityStarted() { }

    protected virtual void ProcessAbility()
    {
        this._AbilityTimer -= Time.deltaTime;

        if (this._AbilityTimer > 0f) return;

        this.EndAbility();
    }

    protected virtual void EndAbility()
    {
        this._IsActive = false;
        this._AbilityTimer = 0f;

        this.OnAbilityEnded();
    }

    /// <summary>
    /// Hủy Ability mà không gọi OnAbilityEnded().
    /// Dùng khi cần dừng bộ đếm nhưng không muốn thực hiện
    /// hành vi kết thúc Ability.
    /// </summary>
    protected virtual void CancelAbility()
    {
        this._IsActive = false;
        this._AbilityTimer = 0f;
    }

    protected virtual void OnAbilityEnded() { }
}
