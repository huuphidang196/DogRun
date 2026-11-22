using Pathfinding;
using UnityEngine;

public class DogPatrolState : DogStateAbstract, IDogState
{
    public DogState StateType => DogState.Patrol;

    [Header("Patrol")]
    [SerializeField] private int _MaxAttempts = 8;

    private bool _HasDestination;
    public bool IsFinished { get; private set; }

    public void Enter()
    {
        this.DogObjCtrl.DogInputMovement.ChangeSpeedData(
            this.StateType
        );

        this.DogObjCtrl.DogCollisionController.UpdateCollisionByState(
            this.StateType
        );

        this.DogObjCtrl.DogModel.Play(DogAnimationState.Walk);

        if (!this.TrySetRandomPatrolDestination())
        {
            Debug.LogWarning(
                "DogPatrolState: Cannot find valid destination!",
                this.DogObjCtrl.gameObject
            );
        }
    }

    public void Tick()
    {
        if (this.IsFinished) return;

        if (!this._HasDestination)
            return;

        AIPath aiPath = this.DogObjCtrl.AIPath;

        if (aiPath.pathPending)
            return;

        if (aiPath.reachedDestination)
        {
            this.FindNextDestination();
        }
    }

    public void Exit()
    {
        this._HasDestination = false;
    }

    protected virtual void FindNextDestination()
    {
        this._HasDestination = false;

        for (int i = 0; i < this._MaxAttempts; i++)
        {
            if (!InputManagerInstance.Instance
                .TryGetRandomPointInPatrolArea(
                    out Vector2 candidate))
            {
                break;
            }

            if (!this.DogObjCtrl.DogPathValidator
                .TrySetDestination(candidate))
            {
                continue;
            }

            this._HasDestination = true;
            return;
        }

        // Không tìm được điểm hợp lệ.
        this.IsFinished = true;
    }

    private bool TrySetRandomPatrolDestination()
    {
        DogPathValidator validator =
            this.DogObjCtrl.GetComponent<DogPathValidator>();

        if (validator == null)
            return false;

        for (int i = 0; i < 20; i++)
        {
            if (!InputManagerInstance.Instance
                .TryGetRandomPointInPatrolArea(out Vector2 candidate))
            {
                return false;
            }

            if (!InputManagerInstance.Instance
                .CheckInsidePatrolArea(candidate))
            {
                continue;
            }

            if (validator.TrySetDestination(candidate))
                return true;
        }

        return false;
    }

}