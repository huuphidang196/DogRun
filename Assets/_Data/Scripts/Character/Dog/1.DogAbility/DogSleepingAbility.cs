
using UnityEngine;

public class DogSleepingAbility : DogAbilityBase
{
    [Header("Sleep Cycle")]
    [SerializeField] private float _SleepDuration = 10f;
    [SerializeField] private float _PatrolDuration = 5f;

    [Header("Runtime")]
    [SerializeField] private bool _IsSleeping = true;

    private float _SleepTimer;
    private float _PatrolTimer;

    public bool IsSleeping => this._IsSleeping;

    public float SleepTimer => this._SleepTimer;

    public float PatrolTimer => this._PatrolTimer;

    public bool CanEnterSleep =>
        !this._IsSleeping &&
        this._PatrolTimer <= 0f;

    protected override void Start()
    {
        this.StartSleeping();
    }

    /// <summary>
    /// Được DogBrain gọi mỗi frame.
    /// </summary>
    public virtual void Tick(bool isInsidePatrolArea, bool hasDetectedTarget)
    {
        if (this._IsSleeping)
        {
            this.ProcessSleepTimer();
            return;
        }

        this.ProcessPatrolTimer(
            isInsidePatrolArea,
            hasDetectedTarget
        );
    }

    protected virtual void ProcessSleepTimer()
    {
        this._SleepTimer -= Time.deltaTime;

        if (this._SleepTimer > 0f) return;

        this.WakeUp();
    }

    protected virtual void ProcessPatrolTimer(
        bool isInsidePatrolArea,
        bool hasDetectedTarget)
    {
        // Ra ngoài PatrolArea: khôi phục toàn bộ Patrol Timer.
        if (!isInsidePatrolArea)
        {
            this.RestorePatrolTimer();
            return;
        }

        // Đang phát hiện mục tiêu: tạm dừng Patrol Timer.
        if (hasDetectedTarget) return;

        // Đã hết thời gian thì giữ nguyên ở 0.
        if (this._PatrolTimer <= 0f) return;

        this._PatrolTimer -= Time.deltaTime;

        if (this._PatrolTimer < 0f)
            this._PatrolTimer = 0f;
    }

    protected virtual void StartSleeping()
    {
        this._IsSleeping = true;

        this._SleepTimer = Mathf.Max(0f, this._SleepDuration);
        this._PatrolTimer = Mathf.Max(0f, this._PatrolDuration);
    }

    protected virtual void WakeUp()
    {
        if (!this._IsSleeping) return;

        this._IsSleeping = false;

        this._SleepTimer = 0f;
        this.RestorePatrolTimer();
    }

    public virtual void WakeUpByAlarm()
    {
        this.WakeUp();
    }

    public virtual void RestorePatrolTimer()
    {
        this._PatrolTimer = Mathf.Max(0f, this._PatrolDuration);
    }
}
