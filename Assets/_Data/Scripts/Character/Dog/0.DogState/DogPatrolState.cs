using UnityEngine;

/// <summary>
/// Patrol: đi tới 1 điểm hợp lệ trong PatrolArea. Tới nơi thì DogBrain (bước 10) chuyển Idle.
/// Điểm không đi tới được thì chọn điểm khác; bị kẹt giữa đường thì đổi điểm.
/// </summary>
public class DogPatrolState : DogStateAbstract, IDogState, IDogStuckHandler
{
    public DogState StateType => DogState.Patrol;

    // Dự phòng khi thiếu DogConfigSO
    private const int DEFAULT_MAX_STUCK_RETRIES = 3;

    [Header("Patrol")]
    [Tooltip("Số điểm ngẫu nhiên thử mỗi lần chọn đích")]
    [SerializeField] private int _MaxAttempts = 20;

    private int _StuckRetryCount;

    public void Enter()
    {
        this.DogObjCtrl.DogInputMovement.ChangeSpeedData(
            this.StateType
        );

        this.DogObjCtrl.DogCollisionController.UpdateCollisionByState(
            this.StateType
        );

        this.DogObjCtrl.DogModel.Play(DogAnimationState.Walk);

        this._StuckRetryCount = 0;

        if (this.TryFindDestination()) return;

        Debug.LogWarning(
            "DogPatrolState: Cannot find valid destination!",
            this.DogObjCtrl.gameObject
        );

        this.StopHere();
    }

    public void Tick()
    {
        // Tới đích thì DogBrain (bước 10) tự chuyển sang Idle.
    }

    public void Exit()
    {
    }

    // Bị kẹt giữa đường: đổi sang điểm khác, quá số lần thì dừng tại chỗ
    public void OnStuck()
    {
        this._StuckRetryCount++;

        DogConfigSO config = this.DogObjCtrl.DogConfig;

        int maxRetries = config != null
            ? config.MaxStuckRetries
            : DEFAULT_MAX_STUCK_RETRIES;

        if (this._StuckRetryCount <= maxRetries &&
            this.TryFindDestination())
        {
            return;
        }

        // Nghỉ: DogBrain chuyển Idle, lượt Patrol sau thử lại
        this.StopHere();
    }

    /// <summary>
    /// Chọn 1 điểm ngẫu nhiên đi tới được, và điểm (sau khi nắn) phải nằm trong PatrolArea.
    /// </summary>
    protected virtual bool TryFindDestination()
    {
        DogPathValidator validator = this.DogObjCtrl.DogPathValidator;
        InputManagerInstance patrolArea = InputManagerInstance.Instance;

        if (validator == null || patrolArea == null)
            return false;

        for (int i = 0; i < this._MaxAttempts; i++)
        {
            if (!this.TryGetCandidate(patrolArea, out Vector2 candidate))
                return false;

            if (!validator.TryGetValidDestination(candidate, out Vector2 point))
                continue;

            // Điểm sau khi nắn về node đi được vẫn phải nằm trong PatrolArea
            if (!patrolArea.CheckInsidePatrolArea(point))
                continue;

            validator.SetDestination(point);
            return true;
        }

        return false;
    }

    // Điểm sát ngay chân thì bước một hai bước đã dừng, nhìn như giật mình: mỗi lần đi phải đi hẳn một đoạn
    private const float MIN_WALK = 1.5f;
    private const int MIN_WALK_ATTEMPTS = 8;

    // Con có chỗ canh riêng thì đi quanh chỗ đó, không thì đi khắp sân
    protected virtual bool TryGetCandidate(InputManagerInstance patrolArea, out Vector2 candidate)
    {
        float radius = this.DogObjCtrl.PatrolRadius;

        if (radius <= 0f) return patrolArea.TryGetRandomPointInPatrolArea(out candidate);

        Vector2 here = this.DogObjCtrl.transform.position;
        float min = Mathf.Min(MIN_WALK, radius * 0.8f);
        candidate = here;

        for (int i = 0; i < MIN_WALK_ATTEMPTS; i++)
        {
            candidate = this.DogObjCtrl.PatrolCenter + Random.insideUnitCircle * radius;
            if ((candidate - here).sqrMagnitude >= min * min) break;
        }

        return true;
    }

    /// <summary>
    /// Đích = chỗ đang đứng → DogBrain thấy "đã tới" → Idle.
    /// Không bao giờ đi tới đích cũ chưa được kiểm tra.
    /// </summary>
    protected virtual void StopHere()
    {
        Vector2 here = this.DogObjCtrl.transform.position;

        DogPathValidator validator = this.DogObjCtrl.DogPathValidator;

        if (validator != null)
        {
            validator.SetDestination(here);
            return;
        }

        this.DogObjCtrl.DogInputData.SetMoveTargetPosition(here);
    }
}
