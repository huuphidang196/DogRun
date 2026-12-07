using Pathfinding;
using UnityEngine;

/// <summary>
/// Cảm biến kẹt: đo xem chó có nhích được không trong lúc đáng lẽ phải di chuyển.
/// Chỉ báo kết quả, không tự đổi State hay đích đến.
/// Việc thoát kẹt do State hiện tại (IDogStuckHandler.OnStuck) quyết định.
/// DogBrain gọi Tick() mỗi frame: sau ProcessState(), trước State.Tick().
/// </summary>
public class DogStuckDetector : DogCtrlAbstract
{
    // Đích nhảy quá khoảng này trong 1 frame = đích mới (đổi điểm Patrol, nhận Alarm, đi vòng...)
    // Player di chuyển liên tục thì mỗi lần chỉ đổi một chút, không bị tính là đích mới.
    private const float DESTINATION_JUMP_DISTANCE = 1f;

    // Tốc độ nhỏ hơn mức này coi như State không di chuyển (Idle, Sleep, Stun, Attack)
    private const float MIN_MOVE_SPEED = 0.01f;

    [Header("Debug")]
    [SerializeField] private bool _IsStuck;
    [SerializeField] private float _Timer;
    [SerializeField] private Vector2 _LastPosition;
    [SerializeField] private Vector2 _LastDestination;

    public bool IsStuck => this._IsStuck;

    // Gọi trong OnEnable (vào game hoặc lấy lại từ Pool)
    protected override void ResetValue()
    {
        base.ResetValue();

        this.ResetDetector();
    }

    /// <summary>
    /// Bắt đầu một cửa sổ đo mới tại vị trí và đích hiện tại.
    /// </summary>
    public virtual void ResetDetector()
    {
        this._Timer = 0f;
        this._IsStuck = false;

        if (this.DogObjCtrl == null || this.DogObjCtrl.DogInputData == null)
            return;

        this._LastPosition = this.DogObjCtrl.transform.position;
        this._LastDestination = this.DogObjCtrl.DogInputData.MoveTargetPosition;
    }

    /// <summary>
    /// Trả về true khi phát hiện chó bị kẹt.
    /// </summary>
    public virtual bool Tick()
    {
        if (this.DogObjCtrl == null) return false;

        AIPath aiPath = this.DogObjCtrl.AIPath;
        DogConfigSO config = this.DogObjCtrl.DogConfig;
        DogInputData inputData = this.DogObjCtrl.DogInputData;

        if (aiPath == null || config == null || inputData == null)
            return false;

        // ① Đích nhảy đột ngột → đích mới → đo lại từ đầu
        Vector2 destination = inputData.MoveTargetPosition;

        bool destinationJumped =
            (destination - this._LastDestination).sqrMagnitude >
            DESTINATION_JUMP_DISTANCE * DESTINATION_JUMP_DISTANCE;

        this._LastDestination = destination;

        if (destinationJumped)
        {
            this.ResetDetector();
            return false;
        }

        // ② Chỉ đo khi chó đáng lẽ phải đang đi
        bool shouldMove =
            aiPath.maxSpeed > MIN_MOVE_SPEED &&
            !aiPath.pathPending &&
            !aiPath.reachedDestination;

        if (!shouldMove)
        {
            this.ResetDetector();
            return false;
        }

        // ③ Chưa đủ thời gian để kết luận
        this._Timer += Time.deltaTime;

        if (this._Timer < config.StuckTime)
            return false;

        // ④ Đủ StuckTime: so quãng đường đã đi
        Vector2 position = this.DogObjCtrl.transform.position;
        float minDistance = config.StuckMinDistance;

        this._IsStuck =
            (position - this._LastPosition).sqrMagnitude <
            minDistance * minDistance;

        // Bắt đầu cửa sổ đo mới
        this._Timer = 0f;
        this._LastPosition = position;

        return this._IsStuck;
    }
}
