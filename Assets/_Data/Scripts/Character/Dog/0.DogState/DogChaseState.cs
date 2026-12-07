using Pathfinding;
using UnityEngine;

/// <summary>
/// Chase có 2 tình huống:
/// - Đuổi Player (có Target): đích = vị trí Player.
/// - Chạy theo Alarm (không có Target, HasAlarm): đích = vị trí Alarm; tới nơi thì ClearAlarm → Search.
/// Bị kẹt (ví dụ cả bầy chắn nhau) thì đi vòng sang một hướng khác rồi quay lại đuổi tiếp.
/// </summary>
public class DogChaseState : DogStateAbstract, IDogState, IDogStuckHandler
{
    public DogState StateType => DogState.Chase;

    // Khoảng cách coi như đã tới vị trí Alarm
    private const float ALARM_REACHED_DISTANCE = 1.5f;

    // Các góc lệch thử khi đi vòng (độ), so với hướng tới mục tiêu
    private static readonly float[] DETOUR_ANGLES = { 60f, 90f, 120f };

    // Dự phòng khi thiếu DogConfigSO
    private const int DEFAULT_MAX_STUCK_RETRIES = 3;
    private const float DEFAULT_DETOUR_DISTANCE = 2f;
    private const float DEFAULT_DETOUR_MAX_TIME = 1.5f;

    [Header("Detour (Debug)")]
    [SerializeField] private bool _IsDetouring;
    [SerializeField] private Vector2 _DetourPoint;

    private float _DetourTimer;
    private int _StuckCount;
    private int _DetourSide = 1;

    public void Enter()
    {
        this.DogObjCtrl.DogInputMovement.ChangeSpeedData(
            this.StateType);

        this.DogObjCtrl.DogCollisionController.UpdateCollisionByState(
            this.StateType);

        this.DogObjCtrl.DogModel.Play(
            DogAnimationState.Run);

        this._IsDetouring = false;
        this._StuckCount = 0;
    }

    public void Tick()
    {
        DogInputData inputData = this.DogObjCtrl.DogInputData;

        // Đang đi vòng: giữ đích là điểm vòng
        if (this._IsDetouring && this.ProcessDetour(inputData))
            return;

        Transform target = inputData.Target;

        // Chase Player
        if (target != null)
        {
            Vector2 targetPosition = target.position;

            inputData.SetMoveTargetPosition(targetPosition);
            return;
        }

        // Chase theo Alarm: tới nơi thì xoá Alarm,
        // DogBrain sẽ chuyển sang Search quanh vị trí Alarm.
        if (inputData.HasAlarm)
        {
            inputData.SetMoveTargetPosition(inputData.AlarmPosition);

            // Vị trí Alarm nằm trong khu ruộng: không chạy vào,
            // xoá Alarm → DogBrain chuyển Search (điểm Search đã được lọc ngoài ruộng)
            if (DogPathValidator.IsInsideFarmArea(inputData.AlarmPosition))
            {
                inputData.ClearAlarm();
                return;
            }

            if (this.HasReachedAlarm(inputData))
                inputData.ClearAlarm();
        }
    }

    public void Exit()
    {
        // Đang đi vòng mà rời Chase (mất dấu...): trả đích về mục tiêu thật,
        // để Search lấy đúng tâm tìm kiếm.
        if (this._IsDetouring)
        {
            DogInputData inputData = this.DogObjCtrl.DogInputData;

            inputData.SetMoveTargetPosition(
                inputData.HasAlarm
                    ? inputData.AlarmPosition
                    : inputData.LastSeenPosition);
        }

        this._IsDetouring = false;
    }

    // =========================================================
    // STUCK
    // =========================================================

    public void OnStuck()
    {
        DogInputData inputData = this.DogObjCtrl.DogInputData;

        bool isChasingPlayer = inputData.Target != null;
        bool isChasingAlarm = !isChasingPlayer && inputData.HasAlarm;

        if (!isChasingPlayer && !isChasingAlarm) return;

        this._StuckCount++;

        if (this._StuckCount <= this.GetMaxStuckRetries() &&
            this.TryStartDetour(inputData))
        {
            return;
        }

        // Hết lượt thử đi vòng
        this._IsDetouring = false;
        this._StuckCount = 0;

        // Alarm: coi như đã tới nơi → DogBrain chuyển Search quanh vị trí Alarm
        if (isChasingAlarm)
        {
            inputData.SetMoveTargetPosition(inputData.AlarmPosition);
            inputData.ClearAlarm();
        }

        // Player: đuổi thẳng tiếp, lần kẹt sau lại thử đi vòng.
    }

    /// <summary>
    /// Thử các hướng lệch ±60°, ±90°, ±120° so với hướng tới mục tiêu,
    /// luân phiên ưu tiên trái/phải giữa các lần kẹt.
    /// </summary>
    protected virtual bool TryStartDetour(DogInputData inputData)
    {
        DogPathValidator validator = this.DogObjCtrl.DogPathValidator;

        if (validator == null) return false;

        Vector2 dogPosition = this.DogObjCtrl.transform.position;

        Vector2 goal = inputData.Target != null
            ? (Vector2)inputData.Target.position
            : inputData.AlarmPosition;

        Vector2 direction = goal - dogPosition;

        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector2.right;

        direction.Normalize();

        float detourDistance = this.GetDetourDistance();

        this._DetourSide = -this._DetourSide;

        foreach (float angle in DETOUR_ANGLES)
        {
            for (int s = 0; s < 2; s++)
            {
                int side = s == 0 ? this._DetourSide : -this._DetourSide;

                Vector2 detourDirection =
                    Quaternion.Euler(0f, 0f, angle * side) * direction;

                Vector2 candidate =
                    dogPosition + detourDirection * detourDistance;

                if (!validator.TryGetValidDestination(candidate, out Vector2 point))
                    continue;

                validator.SetDestination(point);

                this._DetourPoint = point;
                this._DetourTimer = 0f;
                this._IsDetouring = true;
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Trả về true khi vẫn đang đi vòng.
    /// </summary>
    protected virtual bool ProcessDetour(DogInputData inputData)
    {
        // Không còn mục tiêu nào để đuổi
        if (inputData.Target == null && !inputData.HasAlarm)
        {
            this._IsDetouring = false;
            return false;
        }

        this._DetourTimer += Time.deltaTime;

        AIPath aiPath = this.DogObjCtrl.AIPath;

        bool reached =
            aiPath != null &&
            !aiPath.pathPending &&
            aiPath.reachedDestination;

        if (reached)
        {
            // Đi vòng thành công: cho phép thử lại từ đầu ở lần kẹt sau
            this._IsDetouring = false;
            this._StuckCount = 0;
            return false;
        }

        if (this._DetourTimer >= this.GetDetourMaxTime())
        {
            this._IsDetouring = false;
            return false;
        }

        inputData.SetMoveTargetPosition(this._DetourPoint);
        return true;
    }

    protected virtual bool HasReachedAlarm(DogInputData inputData)
    {
        AIPath aiPath = this.DogObjCtrl.AIPath;

        if (aiPath == null || aiPath.pathPending) return false;

        // AIPath phải đang nhắm tới vị trí Alarm hiện tại
        // (destination được cập nhật ở FixedUpdate, tránh dùng kết quả của đích cũ)
        Vector2 destination = aiPath.destination;

        if ((destination - inputData.AlarmPosition).sqrMagnitude > 0.01f)
            return false;

        if (aiPath.reachedDestination) return true;

        // Vị trí Alarm hơi lệch khỏi vùng đi được (AIPath không tới đúng đích):
        // chấp nhận khi chó đã ở đủ gần vị trí Alarm.
        Vector2 dogPosition = this.DogObjCtrl.transform.position;

        return (dogPosition - inputData.AlarmPosition).sqrMagnitude
               <= ALARM_REACHED_DISTANCE * ALARM_REACHED_DISTANCE;
    }

    // =========================================================
    // CONFIG
    // =========================================================

    protected int GetMaxStuckRetries()
    {
        DogConfigSO config = this.DogObjCtrl.DogConfig;
        return config != null ? config.MaxStuckRetries : DEFAULT_MAX_STUCK_RETRIES;
    }

    protected float GetDetourDistance()
    {
        DogConfigSO config = this.DogObjCtrl.DogConfig;
        return config != null ? config.DetourDistance : DEFAULT_DETOUR_DISTANCE;
    }

    protected float GetDetourMaxTime()
    {
        DogConfigSO config = this.DogObjCtrl.DogConfig;
        return config != null ? config.DetourMaxTime : DEFAULT_DETOUR_MAX_TIME;
    }
}
