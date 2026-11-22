using Pathfinding;
using UnityEngine;

public class DogSearchState : DogStateAbstract, IDogState
{
    public DogState StateType => DogState.Search;

    [Header("Search")]
    [SerializeField] private int _MaxAttempts = 8;

    private const int MAX_SEARCH_POINTS = 4;

    private float _SearchTimer;
    private int _SearchPointCount;

    private Vector2 _SearchCenter;

    public bool IsFinished { get; private set; }
    public bool IsCompleted { get; private set; }

    public void Enter()
    {
        this.IsFinished = false;
        this.IsCompleted = false;

        this._SearchTimer = 0f;
        this._SearchPointCount = 0;

        this._SearchCenter =
            this.DogObjCtrl.DogInputData.MoveTargetPosition;

        this.DogObjCtrl.DogInputMovement.ChangeSpeedData(
            this.StateType
        );

        this.DogObjCtrl.DogModel.Play(
            DogAnimationState.Walk
        );

        this.FindNextDestination();
    }

    protected virtual void FinishSearch()
    {
        this.IsFinished = true;
        this.IsCompleted = true;
    }
    public void Tick()
    {
        // Nếu phát hiện lại mục tiêu thì kết thúc Search ngay
        DogInputData inputData = this.DogObjCtrl.DogInputData;

        bool isDetected =
            inputData.VisionDetected ||
            inputData.HearingDetected ||
            inputData.SmellDetected;

        if (isDetected)
        {
            this.FinishSearch();
            return;
        }

        if (this.IsFinished) return;

        this._SearchTimer += Time.deltaTime;

        if (this._SearchTimer >=
            this.DogObjCtrl.DogConfig.SearchDuration)
        {
            this.FinishSearch();
            return;
        }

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
        this.IsFinished = false;
    }

    protected virtual void FindNextDestination()
    {
        if (this._SearchPointCount >= MAX_SEARCH_POINTS)
        {
            this.FinishSearch();
            return;
        }

        float radius =
            this.DogObjCtrl.DogConfig.SearchRadius;

        for (int i = 0; i < this._MaxAttempts; i++)
        {
            Vector2 candidate =
                this._SearchCenter +
                Random.insideUnitCircle * radius;

            if (!this.DogObjCtrl.DogPathValidator
                .TrySetDestination(candidate))
            {
                continue;
            }

            this._SearchPointCount++;
            return;
        }

        // Không tìm được điểm hợp lệ.
        this.FinishSearch();
    }


}