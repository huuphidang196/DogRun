
using UnityEngine;

public class DogSleepState : DogCtrlAbstract, IDogState
{
    public DogState StateType => DogState.Sleep;

    public virtual void Enter()
    {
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
