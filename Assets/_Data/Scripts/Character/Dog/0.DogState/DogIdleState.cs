using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DogIdleState : DogStateAbstract, IDogState
{
    public DogState StateType => DogState.Idle;

    public void Enter()
    {
        this.DogObjCtrl.DogInputMovement.ChangeSpeedData(this.StateType);
        
        this.DogObjCtrl.DogCollisionController.UpdateCollisionByState(this.StateType); // 👉 thêm dòng này

        this.DogObjCtrl.DogModel.Play(DogAnimationState.Idle);

        this.DogObjCtrl.DogBrain.SetTimeDurationIdle();

        // Bản mới: thỉnh thoảng lúc đứng nghỉ thì diễn động tác riêng (đánh hơi, canh gác)
        this._SpecialTimer = 0f;
        if (!this.HasSpecial(DogSpecialMoment.OnIdle) || Random.value > SPECIAL_CHANCE) return;

        this._SpecialTimer = this.DogObjCtrl.DogConfig.SpecialTime;
        this.DogObjCtrl.DogModel.Play(DogAnimationState.Special);
    }

    private const float SPECIAL_CHANCE = 0.65f;

    private float _SpecialTimer;

    public void Exit()
    {
        this.DogObjCtrl.DogBrain.ResetWander();
    }

    public void Tick()
    {
        if (this._SpecialTimer <= 0f) return;

        this._SpecialTimer -= Time.deltaTime;
        if (this._SpecialTimer <= 0f) this.DogObjCtrl.DogModel.Play(DogAnimationState.Idle);
    }
}
