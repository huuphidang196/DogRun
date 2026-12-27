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

        if (this.IsQuick)
        {
            this.EnterQuickSearch();
            return;
        }

        this.DogObjCtrl.DogInputMovement.ChangeSpeedData(
            this.StateType
        );

        // Bản mới: tìm quanh nhanh hơn đi tuần
        if (this.DogObjCtrl.DogConfig.SearchSpeed > 0f)
            this.DogObjCtrl.DogInputMovement.ChangeSpeed(this.DogObjCtrl.DogConfig.SearchSpeed);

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

        if (this.IsQuick)
        {
            this.TickQuickSearch(aiPath);
            return;
        }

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
        DogPack.EndSearch(this.DogObjCtrl);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (this.DogObjCtrl != null) DogPack.EndSearch(this.DogObjCtrl);
    }

    // =========================================================
    // BẢN MỚI (SearchSpeed trong SO): tìm nhanh, mỗi con một hướng, rồi về nhà
    // =========================================================

    private const float POINT_GAP = 2.6f;           // hai con không tìm sát chỗ nhau hơn chừng này
    private const float POINT_REACHED = 1.3f;
    private const float LOOK_TIME = 0.6f;           // tới nơi thì đứng ngó hai bên chừng này giây
    private const float BLOCKED_TIME = 0.5f;        // không nhích được chừng này giây thì coi như tới nơi
    private const float LONG_SEARCH_TIME = 5f;      // SearchDuration dài hơn chừng này (con đánh hơi) thì tìm thêm một chỗ

    // Lệch bao nhiêu độ so với hướng player vừa chạy: con đầu tiên chạy thẳng theo, các con sau tỏa ra hai bên
    private static readonly float[] QUICK_ANGLES = { 0f, 60f, -60f, 115f, -115f, 170f, -150f, 30f, -30f };

    private bool IsQuick => this.DogObjCtrl.DogConfig != null && this.DogObjCtrl.DogConfig.SearchSpeed > 0f;

    private int _QuickOrder;
    private float _QuickHeading;
    private bool _IsLooking;
    private float _LookTimer;
    private float _BlockedTimer;
    private Vector2 _LastPosition;

    protected virtual void EnterQuickSearch()
    {
        this._QuickOrder = DogPack.StartSearch(this.DogObjCtrl);

        Vector2 heading = DogPack.GetSmoothVelocity();
        if (heading.sqrMagnitude < 1f) heading = this._SearchCenter - (Vector2)this.DogObjCtrl.transform.position;
        this._QuickHeading = Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg;

        this.DogObjCtrl.DogCollisionController.UpdateCollisionByState(this.StateType);
        this.FindQuickPoint();
    }

    protected virtual void TickQuickSearch(AIPath aiPath)
    {
        if (this._IsLooking)
        {
            float half = LOOK_TIME * 0.5f;
            bool isTurn = this._LookTimer > half && this._LookTimer - Time.deltaTime <= half;
            this._LookTimer -= Time.deltaTime;

            if (isTurn) this.LookBack();
            if (this._LookTimer <= 0f) this.FindQuickPoint();
            return;
        }

        Vector2 position = this.DogObjCtrl.transform.position;
        float speed = Time.deltaTime > 0f ? (position - this._LastPosition).magnitude / Time.deltaTime : 1f;
        this._LastPosition = position;
        this._BlockedTimer = speed < 0.4f ? this._BlockedTimer + Time.deltaTime : 0f;

        bool isReached = (this.DogObjCtrl.DogInputData.MoveTargetPosition - position).sqrMagnitude <= POINT_REACHED * POINT_REACHED;
        if (!isReached && this._BlockedTimer < BLOCKED_TIME) return;

        // Tới nơi: đứng lại ngó nghiêng
        this._IsLooking = true;
        this._LookTimer = LOOK_TIME;
        this.DogObjCtrl.DogInputMovement.ChangeSpeed(0f);
        this.DogObjCtrl.DogInputData.SetMoveTargetPosition(position);
        this.DogObjCtrl.DogModel.Play(DogAnimationState.Idle);
    }

    protected virtual void LookBack()
    {
        Vector2 facing = this.DogObjCtrl.DogMovementNavigation.GetFacingDirection();
        this.DogObjCtrl.DogModel.FaceTo((Vector2)this.DogObjCtrl.transform.position - facing);
    }

    protected virtual void FindQuickPoint()
    {
        this._IsLooking = false;
        this._BlockedTimer = 0f;
        this._LastPosition = this.DogObjCtrl.transform.position;

        DogConfigSO config = this.DogObjCtrl.DogConfig;
        int count = config.SearchDuration > LONG_SEARCH_TIME ? 3 : 2;

        if (this._SearchPointCount >= count)
        {
            this.FinishSearch();
            return;
        }

        for (int i = 0; i < QUICK_ANGLES.Length; i++)
        {
            float angle = (this._QuickHeading + QUICK_ANGLES[(this._QuickOrder + this._SearchPointCount * 2 + i) % QUICK_ANGLES.Length]) * Mathf.Deg2Rad;
            float distance = config.SearchRadius * (i % 2 == 0 ? 1f : 0.65f);
            Vector2 candidate = this._SearchCenter + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;

            if (!this.DogObjCtrl.DogPathValidator.TryGetValidDestination(candidate, out Vector2 point)) continue;
            if (!DogPack.IsSearchPointFree(this.DogObjCtrl, point, POINT_GAP)) continue;
            if (InputManagerInstance.Instance != null &&
                InputManagerInstance.Instance.CheckInsidePatrolArea(point)) continue;

            this._SearchPointCount++;
            DogPack.SetSearchPoint(this.DogObjCtrl, point);
            this.DogObjCtrl.DogPathValidator.SetDestination(point);
            this.DogObjCtrl.DogInputMovement.ChangeSpeed(config.SearchSpeed);
            this.DogObjCtrl.DogModel.Play(DogAnimationState.Run);
            return;
        }

        // Quanh đây hết chỗ để tìm: về nhà
        this.RequestReturnHome = true;
        this.FinishSearch();
    }

    // Bị kẹt: chuyển ngay sang điểm tìm kiếm tiếp theo
    public void OnStuck()
    {
        if (this.IsFinished) return;

        if (this.IsQuick)
        {
            this.FindQuickPoint();
            return;
        }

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