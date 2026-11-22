
using UnityEngine;

public class DogChaseState : DogStateAbstract, IDogState
{
    public DogState StateType => DogState.Chase;

    public void Enter()
    {
        this.DogObjCtrl.DogInputMovement.ChangeSpeedData(
            this.StateType);

        this.DogObjCtrl.DogCollisionController.UpdateCollisionByState(
            this.StateType);

        this.DogObjCtrl.DogModel.Play(
            DogAnimationState.Run);
    }

    public void Tick()
    {
        Transform target =
            this.DogObjCtrl.DogInputData.Target;

        if (target == null) return;

        Vector2 targetPosition = target.position;

        this.DogObjCtrl.DogInputData.SetMoveTargetPosition(
            targetPosition);
    }

    public void Exit()
    {
    }
}
