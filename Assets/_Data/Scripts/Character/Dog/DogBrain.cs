
using Pathfinding;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// Chạy sau các cảm biến (DogVision, Ability...) để mỗi frame Brain đọc dữ liệu mới nhất,
// và đích do State đặt (ví dụ đi vòng khi kẹt) không bị cảm biến ghi đè trong cùng frame.
[DefaultExecutionOrder(100)]
public class DogBrain : DogCtrlAbstract
{
    [SerializeField] protected List<IDogState> _States = new List<IDogState>();

    [SerializeField] private IDogState _currentIState;

    [SerializeField] protected DogState _current_DogState;
    public DogState CurrentState => this._current_DogState;

    #region Wander

    // Dự phòng khi thiếu DogConfigSO (thông số chính nằm trong SO, nhóm Idle)
    private const float DEFAULT_MIN_IDLE_TIME = 0.5f;
    private const float DEFAULT_MAX_IDLE_TIME = 5f;

    [SerializeField] protected float _wanderTimer_State;
    public float WanderTimer => _wanderTimer_State;

    private float _wanderDuration_Idle;
    public float WanderDuration => this._wanderDuration_Idle;

    #endregion

    #region Search

    // Chó đã từng phát hiện mục tiêu trong lần truy đuổi hiện tại
    private bool _hasDetectedTarget;

    // Đã thực hiện Search cho lần mất dấu hiện tại
    private bool _hasSearchedForCurrentTarget;

    #endregion

    #region Return Home

    // Về nhà bắt buộc (Player vào ruộng, hoặc Search hết điểm hợp lệ):
    // giữ ReturnHome cho tới khi tới nhà, trừ khi thấy Player hoặc nhận Alarm.
    private bool _forceReturnHome;

    #endregion

    #region Sleep

    // Frame trước chó Sleeper có đang ngủ không (để nhận biết vừa thức dậy)
    private bool _wasSleeping;

    #endregion

    // Gọi trong OnEnable (vào game hoặc lấy lại từ Pool): về trạng thái ban đầu
    protected override void ResetValue()
    {
        base.ResetValue();

        this._currentIState = null;
        this._current_DogState = DogState.Idle;

        this._hasDetectedTarget = false;
        this._hasSearchedForCurrentTarget = false;
        this._forceReturnHome = false;
        this._wasSleeping = false;

        this.ResetWander();
    }

    protected override void OnEnable()
    {
        base.OnEnable();

        DogAlertSystem.OnDogAlert += ReceiveAlert;
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        DogAlertSystem.OnDogAlert -= ReceiveAlert;
    }

    protected override void LoadComponents()
    {
        base.LoadComponents();

        this.LoadStatesEnum();
    }

    protected virtual void LoadStatesEnum()
    {
        if (this._States.Count > 0) return;

        this._States.Clear();

        this._States.AddRange(
            GetComponentsInChildren<IDogState>(true)
        );
    }

    protected override void LoadObjCtrl()
    {
        if (this._ObjCtrl != null) return;

        this._ObjCtrl = transform.GetComponent<ObjCtrl>();
    }

    // =========================================================
    // CHANGE STATE
    // =========================================================

    public void ChangeState(IDogState newState)
    {
        if (newState == _currentIState || newState == null)
            return;

        _currentIState?.Exit();

        _currentIState = newState;

        this._current_DogState = _currentIState.StateType;

        _currentIState.Enter();

        // Đổi State: đo kẹt lại từ đầu
        this.DogObjCtrl.DogStuckDetector?.ResetDetector();
    }

    // =========================================================
    // WANDER
    // =========================================================

    public virtual void ResetWander()
    {
        _wanderTimer_State = 0f;
        _wanderDuration_Idle = 0f;
    }

    public virtual void SetTimeDurationIdle()
    {
        DogConfigSO config = this.DogObjCtrl.DogConfig;

        float minIdleTime = config != null ? config.MinIdleTime : DEFAULT_MIN_IDLE_TIME;
        float maxIdleTime = config != null ? config.MaxIdleTime : DEFAULT_MAX_IDLE_TIME;

        this._wanderDuration_Idle =
            Random.Range(minIdleTime, maxIdleTime);
    }

    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        this.ProcessState();

        this.ProcessStuck();

        _currentIState?.Tick();
    }

    // =========================================================
    // STUCK
    // =========================================================

    protected virtual void ProcessStuck()
    {
        DogStuckDetector detector = this.DogObjCtrl.DogStuckDetector;

        if (detector == null) return;

        // Chỉ đo kẹt với State có xử lý kẹt (Patrol, Search, ReturnHome, Chase).
        // Idle, Sleep, Stun, Attack, Inspect... bị loại hẳn.
        if (!(this._currentIState is IDogStuckHandler handler))
        {
            detector.ResetDetector();
            return;
        }

        if (!detector.Tick()) return;

        handler.OnStuck();

        detector.ResetDetector();
    }

    // =========================================================
    // PROCESS STATE
    // =========================================================

    protected virtual void ProcessState()
    {
        DogInputData inputData = this.DogObjCtrl.DogInputData;

        // Kiểm tra các nguồn phát hiện mục tiêu
        bool isDetected =
            inputData.VisionDetected ||
            inputData.HearingDetected ||
            inputData.SmellDetected;

        // Có phát hiện mới: cho phép Search lại ở lần mất dấu tiếp theo
        if (isDetected)
        {
            this._hasDetectedTarget = true;
            this._hasSearchedForCurrentTarget = false;

            // Tự phát hiện mục tiêu: Alarm cũ không còn ý nghĩa
            inputData.ClearAlarm();

            // Thấy lại Player: thôi về nhà, xử lý như bình thường
            this._forceReturnHome = false;
        }

        // 1. Stun
        if (this.DogObjCtrl.DogReceiver.IsStun)
        {
            this.ChangeState(this.GetState(DogState.Stun));

            this.ProcessStateStun();

            return;
        }

        // 2. Sleep (chỉ với chó có DogSleepingAbility, chỉ ngủ trong PatrolArea)
        // Chu kỳ: Sleep -> Patrol -> Idle -> Sleep ... (khi không phát hiện Player)
        DogSleepingAbility sleeping = this.DogObjCtrl.DogAbilityBase as DogSleepingAbility;
        bool isInsidePatrolArea = this.DogObjCtrl.DogInputMovement.CheckInsidePatrolArea();
        if (sleeping != null)
        {

            // Không ngủ ngoài PatrolArea: đang ngủ mà ra ngoài thì thức dậy
            if (sleeping.IsSleeping && !isInsidePatrolArea)
                sleeping.WakeUp();

            if (sleeping.IsSleeping)
            {
                this._wasSleeping = true;

                this.ChangeState(this.GetState(DogState.Sleep));
                return;
            }

            // Vừa thức dậy (hết giờ ngủ hoặc hết Stun): bắt đầu bằng Patrol
            bool justWokeUp = this._wasSleeping;
            this._wasSleeping = false;

            if (justWokeUp &&
                isInsidePatrolArea &&
                !isDetected &&
                !inputData.HasAlarm)
            {
                this.ChangeState(this.GetState(DogState.Patrol));
                return;
            }
        }

        Vector3 pos = this.DogObjCtrl.transform.position;
        // 3. Return Home
        if (pos.y < -2f || FarmingPlantManager.Instance != null && FarmingPlantManager.Instance.CheckPlayerInPlot())
        {
            inputData.ClearTarget();
            inputData.ClearAlarm();

            // Bỏ cuộc truy đuổi hoàn toàn: Player rời ruộng thì không Search lại
            this._hasDetectedTarget = false;
            this._hasSearchedForCurrentTarget = false;

            // Về tới nhà mới thôi, kể cả khi Player đã rời ruộng
            this._forceReturnHome = true;

            this.ChangeState(this.GetState(DogState.ReturnHome));
            return;
        }

        // 4. Attack
        if (inputData.VisionLevel == VisionLevel.Attack)
        {
            this.ChangeState(this.GetState(DogState.Attack));
            return;
        }

        // 5. Chase
        // DogBrain, bước 5: chỉ Chase khi còn target
        if (inputData.VisionLevel == VisionLevel.Chase)
        {
            this.ChangeState(this.GetState(DogState.Chase));
            return;
        }

        // 6. Inspect do phát hiện Player
        if (inputData.VisionLevel == VisionLevel.Inspection)
        {
            this.ChangeState(this.GetState(DogState.Inspect));
            return;
        }

        // 7. Chase tới vị trí Alarm
        // Chạy (tốc độ Chase) tới chỗ con Alarm phát tín hiệu.
        // Tới nơi mà không thấy Player, DogChaseState xoá Alarm -> bước 8 Search.
        if (inputData.HasAlarm)
        {
            // Coi như đã phát hiện mục tiêu để được Search khi tới nơi
            this._hasDetectedTarget = true;
            this._hasSearchedForCurrentTarget = false;

            // Nhận Alarm: thôi về nhà, chạy tới chỗ phát
            this._forceReturnHome = false;

            // Đích đến (vị trí Alarm hoặc điểm đi vòng khi kẹt) do DogChaseState.Tick() đặt
            this.ChangeState(this.GetState(DogState.Chase));
            return;
        }

        // Về nhà bắt buộc: giữ ReturnHome cho tới khi tới nhà
        if (this._forceReturnHome)
        {
            if (!this.HasArrivedHome(inputData))
            {
                this.ChangeState(this.GetState(DogState.ReturnHome));
                return;
            }

            this._forceReturnHome = false;
        }

        // =====================================================
        // 8. SEARCH
        // =====================================================

        // Mất dấu khi đang trong PatrolArea: không Search, bỏ lần truy đuổi này
        // → rơi xuống bước 10/11 (Patrol / Idle)
        if (isInsidePatrolArea &&
            this._hasDetectedTarget &&
            !isDetected)
        {
            this._hasDetectedTarget = false;
            this._hasSearchedForCurrentTarget = false;
        }

        // Chỉ Search khi:
        // - Đã từng phát hiện mục tiêu
        // - Hiện tại đã mất toàn bộ tín hiệu
        // - Chưa Search cho lần mất dấu này
        // - Đang ở ngoài PatrolArea

        if (this._hasDetectedTarget &&
            !isDetected &&
            !this._hasSearchedForCurrentTarget &&
            !isInsidePatrolArea)
        {
            IDogState searchState = this.GetState(DogState.Search);

            if (searchState != null)
            {
                this._hasSearchedForCurrentTarget = true;

                this.ChangeState(searchState);
                return;
            }
        }

        // Nếu đang Search, chờ SearchState hoàn thành
        if (this._current_DogState == DogState.Search)
        {
            DogSearchState searchState =
                this.GetState(DogState.Search) as DogSearchState;

            // Vào PatrolArea giữa chừng: thôi Search ngay, không chờ IsCompleted
            if (!isInsidePatrolArea &&
                searchState != null && !searchState.IsCompleted)
                return;

            // Search hoàn tất, cho phép chuyển về trạng thái bình thường
            this._hasDetectedTarget = false;

            // Search hết điểm hợp lệ (ví dụ đều nằm trong khu ruộng) → về nhà
            if (searchState != null && searchState.RequestReturnHome)
            {
                this._forceReturnHome = true;

                this.ChangeState(this.GetState(DogState.ReturnHome));
                return;
            }
        }

        // 9. Return Home khi ra ngoài Patrol Area
        if (!inputData.HasTarget && !this.DogObjCtrl.DogInputMovement.CheckInsidePatrolArea())
        {
            this.ChangeState(this.GetState(DogState.ReturnHome));
            return;
        }

       
        // 10. Patrol
        if (!this.DogObjCtrl.AIPath.reachedDestination &&
            this.DogObjCtrl.DogInputMovement.CheckInsidePatrolArea())
        {
            this.ChangeState(this.GetState(DogState.Patrol));
            return;
        }

        // 11. Idle
        this.ChangeState(this.GetState(DogState.Idle));

        this.ProcessStateIdle();
    }

    // =========================================================
    // RETURN HOME
    // =========================================================

    protected virtual bool HasArrivedHome(DogInputData inputData)
    {
        if (this._current_DogState != DogState.ReturnHome) return false;

        AIPath aiPath = this.DogObjCtrl.AIPath;

        if (aiPath == null || aiPath.pathPending) return false;

        // AIPath phải đang nhắm tới đích hiện tại (tránh dùng kết quả của đích cũ)
        Vector2 destination = aiPath.destination;

        if ((destination - inputData.MoveTargetPosition).sqrMagnitude > 0.01f)
            return false;

        return aiPath.reachedDestination;
    }

    // =========================================================
    // IDLE
    // =========================================================

    protected virtual void ProcessStateIdle()
    {
        _wanderTimer_State += Time.deltaTime;

        if (_wanderTimer_State >= _wanderDuration_Idle)
        {
            // Chó Sleeper: Idle xong thì ngủ lại
            if (this.TryEnterSleep()) return;

            // Chỉ Patrol khi chó đang ở trong PatrolArea
            if (!this.DogObjCtrl.DogInputMovement.CheckInsidePatrolArea()) return;

            this.ChangeState(this.GetState(DogState.Patrol));
        }
    }

    // =========================================================
    // SLEEP
    // =========================================================

    protected virtual bool TryEnterSleep()
    {
        DogSleepingAbility sleeping =
            this.DogObjCtrl.DogAbilityBase as DogSleepingAbility;

        if (sleeping == null) return false;

        // Chỉ ngủ trong PatrolArea
        if (!this.DogObjCtrl.DogInputMovement.CheckInsidePatrolArea()) return false;

        sleeping.EnterSleep();

        this.ChangeState(this.GetState(DogState.Sleep));
        return true;
    }

    // =========================================================
    // STUN
    // =========================================================

    protected virtual void ProcessStateStun()
    {
        if (this.DogObjCtrl.DogConfig == null) return;

        _wanderTimer_State += Time.deltaTime;

        if (_wanderTimer_State <
            this.DogObjCtrl.DogConfig.StunDuration)
            return;

        this.DogObjCtrl.DogReceiver.ExitStunState();

        // Sleeper bị Stun lúc đang ngủ: hết Stun thì thức dậy
        if (this.DogObjCtrl.DogAbilityBase is DogSleepingAbility sleeping &&
            sleeping.IsSleeping)
        {
            sleeping.WakeUp();
        }

        // Bộ đếm dùng chung với Idle: reset để Idle kế tiếp đủ thời gian
        this.ResetWander();
    }

    // =========================================================
    // GET STATE
    // =========================================================

    public virtual IDogState GetState(DogState state)
    {
        return this._States.Find(x => x.StateType == state);
    }

    // =========================================================
    // RECEIVE ALERT
    // =========================================================
    public virtual void ReceiveAlert(DogObjCtrl sender, Vector2 alarmPosition)
    {
        // Không nhận cảnh báo do chính mình phát ra
        if (sender == this.DogObjCtrl) return;

        if (this.DogObjCtrl.DogReceiver.IsStun) return;

        // Chỉ chó chưa có target mới nhận Alarm
        // (chó đang Chase theo Alarm vẫn nhận để cập nhật vị trí mới)
        if (this.DogObjCtrl.DogInputData.HasTarget) return;

        // Chó ở trong PatrolArea bỏ qua Alarm.
        if (this.DogObjCtrl.DogInputMovement.CheckInsidePatrolArea())
            return;

        this.DogObjCtrl.DogInputData.SetAlarmPosition(alarmPosition);
        this.DogObjCtrl.DogInputData.SetMoveTargetPosition(alarmPosition);

        // Không đổi State tại đây: ProcessState (bước 7) sẽ chuyển sang Chase.
    }
}

// =============================================================
// DOG STATE
// =============================================================

public enum DogState
{
    Idle = 0,
    Patrol = 1,
    Inspect = 2,
    Search = 3,
    Chase = 4,
    Attack = 5,
    ReturnHome = 6,
    Stun = 7,
    Sleep = 8
}

public enum VisionLevel
{
    None,

    Inspection,

    Chase,

    Attack
}

public interface IDogState
{
    DogState StateType { get; }

    void Enter();

    void Tick();

    void Exit();
}

/// <summary>
/// State nào muốn tự thoát kẹt thì cài interface này.
/// DogBrain gọi OnStuck() khi DogStuckDetector báo chó không nhích được.
/// </summary>
public interface IDogStuckHandler
{
    void OnStuck();
}