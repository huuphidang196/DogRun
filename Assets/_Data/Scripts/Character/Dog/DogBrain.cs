
using Pathfinding;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class DogBrain : DogCtrlAbstract
{
    [SerializeField] protected List<IDogState> _States = new List<IDogState>();

    [SerializeField] private IDogState _currentIState;

    [SerializeField] protected DogState _current_DogState;
    public DogState CurrentState => this._current_DogState;

    #region Wander

    [SerializeField] private float minIdleTime = 0.5f;
    [SerializeField] private float maxIdleTime = 5f;

    public float MinIdleTime => minIdleTime;
    public float MaxIdleTime => maxIdleTime;

    private float _wanderTimer_State;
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
        this._wanderDuration_Idle =
            Random.Range(minIdleTime, maxIdleTime);
    }

    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        this.ProcessState();

        _currentIState?.Tick();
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
        }

        // 1. Stun
        if (this.DogObjCtrl.DogReceiver.IsStun)
        {
            this.ChangeState(this.GetState(DogState.Stun));

            this.ProcessStateStun();

            return;
        }

        // 2. Sleep
        DogSleepingAbility sleeping = this.DogObjCtrl.DogAbilityBase as DogSleepingAbility;

        if (sleeping != null && sleeping.IsSleeping)
        {
            this.ChangeState(this.GetState(DogState.Sleep));
            return;
        }

        Vector3 pos = this.DogObjCtrl.transform.position;
        // 3. Return Home
        if (pos.y < -2f || FarmingPlantManager.Instance != null && FarmingPlantManager.Instance.CheckPlayerInPlot())
        {
            inputData.ClearTarget();
            inputData.ClearAlarm();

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

        // 7. Inspect do nhận Alarm
        if (inputData.HasAlarm)
        {
            inputData.SetMoveTargetPosition(
                inputData.AlarmPosition
            );

            this.ChangeState(this.GetState(DogState.Inspect));
            return;
        }

        // =====================================================
        // 8. SEARCH
        // =====================================================

        // Chỉ Search khi:
        // - Đã từng phát hiện mục tiêu
        // - Hiện tại đã mất toàn bộ tín hiệu
        // - Chưa Search cho lần mất dấu này

        if (this._hasDetectedTarget &&
            !isDetected &&
            !this._hasSearchedForCurrentTarget)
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

            if (searchState != null && !searchState.IsCompleted)
                return;

            // Search hoàn tất, cho phép chuyển về trạng thái bình thường
            this._hasDetectedTarget = false;
        }

        // 9. Return Home khi ra ngoài Patrol Area
        if (!inputData.HasTarget &&
            !this.DogObjCtrl.DogInputMovement.CheckInsidePatrolArea())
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
    // IDLE
    // =========================================================

    protected virtual void ProcessStateIdle()
    {
        _wanderTimer_State += Time.deltaTime;

        if (_wanderTimer_State >= _wanderDuration_Idle)
        {
            this.ChangeState(
                this._States.Find(x => x.StateType == DogState.Patrol)
            );
        }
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
    public virtual void ReceiveAlert(Vector2 alarmPosition)
    {
        if (this.DogObjCtrl.DogReceiver.IsStun) return;

        // Chó ở trong PatrolArea bỏ qua Alarm.
        if (this.DogObjCtrl.DogInputMovement.CheckInsidePatrolArea())
            return;

        DogSleepingAbility sleeping =
            this.DogObjCtrl.DogAbilityBase as DogSleepingAbility;

        if (sleeping != null && sleeping.IsSleeping)
            sleeping.WakeUpByAlarm();

        this.DogObjCtrl.DogInputData.SetAlarmPosition(alarmPosition);
        this.DogObjCtrl.DogInputData.SetMoveTargetPosition(alarmPosition);

        if (this._current_DogState == DogState.Chase ||
            this._current_DogState == DogState.Attack)
            return;

        this.ChangeState(this.GetState(DogState.Inspect));
    }
}

// =============================================================
// DOG STATE
// =============================================================

public enum DogState
{
    Idle,
    Patrol,
    Inspect,
    Search,
    Chase,
    Attack,
    ReturnHome,
    Stun,
    Sleep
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
