using Pathfinding;
using UnityEngine;

public class DogSearchState : DogStateAbstract, IDogState, IDogStuckHandler
{
    public DogState StateType => DogState.Search;

    [Header("Search")]
    [SerializeField] private int _MaxAttempts = 5;

    private const int MAX_SEARCH_POINTS = 4;

    private float _SearchTimer;
    private int _SearchPointCount;

    private Vector2 _SearchCenter;

    public bool IsFinished { get; private set; }
    public bool IsCompleted { get; private set; }

    // Không còn điểm tìm kiếm hợp lệ (ví dụ tất cả đều nằm trong khu ruộng):
    // DogBrain sẽ cho chó về nhà.
    public bool RequestReturnHome { get; private set; }

    public void Enter()
    {
        this.IsFinished = false;
        this.IsCompleted = false;
        this.RequestReturnHome = false;

        this._SearchTimer = 0f;
        this._SearchPointCount = 0;

        this._SearchCenter =
            this.DogObjCtrl.DogInputData.MoveTargetPosition;

        this.DogObjCtrl.DogInputMovement.ChangeSpeedData(
            this.StateType
        );

        // Search dùng layer Passive (không còn dính Solid từ Chase)
        this.DogObjCtrl.DogCollisionController.UpdateCollisionByState(
            this.StateType
        );

        this.DogObjCtrl.DogModel.Play(
            DogAnimationState.Search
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

    // Bị kẹt: chuyển ngay sang điểm tìm kiếm tiếp theo
    public void OnStuck()
    {
        if (this.IsFinished) return;

        this.FindNextDestination();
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
                .TryGetValidDestination(candidate, out Vector2 validPosition))
            {
                continue;
            }

            // Điểm Search phải nằm ngoài PatrolArea
            if (InputManagerInstance.Instance != null &&
                InputManagerInstance.Instance.CheckInsidePatrolArea(validPosition))
            {
                continue;
            }

            this.DogObjCtrl.DogPathValidator.SetDestination(validPosition);

            this._SearchPointCount++;
            return;
        }

        // Không tìm được điểm hợp lệ (không đi được, nằm trong khu ruộng hoặc trong PatrolArea) → về nhà
        this.RequestReturnHome = true;
        this.FinishSearch();
    }


}