
using UnityEngine;

public class DogSleepState : DogCtrlAbstract, IDogState
{
    public DogState StateType => DogState.Sleep;

    public virtual void Enter()
    {
        // Đứng yên: tốc độ = 0 và đích di chuyển = vị trí hiện tại
        this.DogObjCtrl.DogInputMovement.ChangeSpeedData(
            this.StateType
        );

        // Ngủ dùng layer Passive
        this.DogObjCtrl.DogCollisionController.UpdateCollisionByState(
            this.StateType
        );

        this.DogObjCtrl.DogInputData.SetMoveTargetPosition(
            this.DogObjCtrl.transform.position
        );

        // Vào ngủ: xoá sạch Target, Vision, Hearing, Smell, VisionLevel
        this.DogObjCtrl.DogInputData.ClearTarget();

        this.DogObjCtrl.DogModel.Play(
            DogAnimationState.Sleep
        );
    }

    public virtual void Tick()
    {
        // Chó đứng yên trong lúc ngủ.
    }

    public virtual void Exit()
    {
        // Không xử lý đánh thức tại đây.
        // DogBrain sẽ chuyển sang State tiếp theo.
    }
}
