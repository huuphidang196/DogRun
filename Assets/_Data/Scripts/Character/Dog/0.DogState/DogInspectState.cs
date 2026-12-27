
using UnityEngine;

public class DogInspectState : DogStateAbstract, IDogState
{
    public DogState StateType => DogState.Inspect;

    public void Enter()
    {
        this.DogObjCtrl.DogInputMovement.ChangeSpeedData(
            this.StateType);

        this.DogObjCtrl.DogCollisionController.UpdateCollisionByState(
            this.StateType);

        this.DogObjCtrl.DogModel.Play(
            DogAnimationState.Walk);

        this.DogObjCtrl.DogInputData.SetMoveTargetPosition(
            this.DogObjCtrl.DogInputData.LastSeenPosition);

        this.StartSpecial();
    }

    // Bản mới: đứng lại diễn động tác riêng (dựng tai nghe, nghiêng đầu tính) rồi mới đi tới xem
    private const float SPECIAL_AGAIN_TIME = 5f;

    private float _SpecialTimer;
    private float _LastSpecialTime = -100f;

    private void StartSpecial()
    {
        this._SpecialTimer = 0f;

        if (!this.HasSpecial(DogSpecialMoment.OnInspect)) return;
        if (Time.time - this._LastSpecialTime < SPECIAL_AGAIN_TIME) return;

        this._LastSpecialTime = Time.time;
        this._SpecialTimer = this.DogObjCtrl.DogConfig.SpecialTime;

        this.DogObjCtrl.DogInputMovement.ChangeSpeed(0f);
        this.DogObjCtrl.DogModel.Play(DogAnimationState.Special);

        // Quay về phía có động, không thấy player thì nhìn về chỗ vừa nghe hay thấy lần cuối
        DogInputData inputData = this.DogObjCtrl.DogInputData;
        this.DogObjCtrl.DogModel.FaceTo(inputData.Target != null ? (Vector2)inputData.Target.position : (Vector2)inputData.LastSeenPosition);
    }

    public void Tick()
    {
        // Khi đến vị trí cần kiểm tra,
        // DogBrain sẽ xử lý chuyển State.

        if (this._SpecialTimer <= 0f) return;

        this._SpecialTimer -= Time.deltaTime;
        if (this._SpecialTimer > 0f) return;

        this.DogObjCtrl.DogInputMovement.ChangeSpeedData(this.StateType);
        this.DogObjCtrl.DogModel.Play(DogAnimationState.Walk);
    }

    public void Exit()
    {
    }
}
