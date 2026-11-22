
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
    }

    public void Tick()
    {
        // Khi đến vị trí cần kiểm tra,
        // DogBrain sẽ xử lý chuyển State.
    }

    public void Exit()
    {
    }
}
