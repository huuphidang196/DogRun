
using UnityEngine;

public class DogInputData : StandMonoBehaviour
{
    [Header("Target")]
    [SerializeField] protected Transform _target;
    public Transform Target => this._target;
    public bool HasTarget => this._target != null;

    [Header("Detection")]
    [SerializeField] protected VisionLevel _VisionLevel = VisionLevel.None;
    public VisionLevel VisionLevel => this._VisionLevel;

    public bool VisionDetected { get; private set; }
    public bool HearingDetected { get; private set; }
    public bool SmellDetected { get; private set; }

    private VisionLevel _VisionDetectionLevel = VisionLevel.None;

    private Transform _VisionTarget;
    private Transform _HearingTarget;
    private Transform _SmellTarget;

    [Header("Position")]
    [SerializeField] protected Vector2 _LastSeenPosition;
    public Vector2 LastSeenPosition => this._LastSeenPosition;

    [SerializeField] protected Vector2 _LastHeardPosition;
    public Vector2 LastHeardPosition => this._LastHeardPosition;

    [SerializeField] protected Vector2 _LastSmelledPosition;
    public Vector2 LastSmelledPosition => this._LastSmelledPosition;

    [SerializeField] protected Vector2 _MoveTargetPosition;
    public Vector2 MoveTargetPosition => this._MoveTargetPosition;

    [SerializeField] protected Vector2 _AlarmPosition;
    public Vector2 AlarmPosition => this._AlarmPosition;

    public bool HasAlarm { get; private set; }

    // =========================
    // VISION
    // =========================

    public virtual void SetVisionResult(
        bool detected,
        Transform target,
        VisionLevel level,
        Vector2 position)
    {
        this.VisionDetected = detected;

        if (detected && target != null)
        {
            this._VisionTarget = target;
            this._LastSeenPosition = position;
            this._VisionDetectionLevel = level;
        }
        else
        {
            this._VisionTarget = null;
            this._VisionDetectionLevel = VisionLevel.None;
        }

        this.RecalculateVisionLevel();
    }

    public virtual void ClearVisionResult()
    {
        this.SetVisionResult(
            false,
            null,
            VisionLevel.None,
            this._LastSeenPosition
        );
    }

    // =========================
    // HEARING
    // =========================

    public virtual void SetHearingResult(
        bool detected,
        Transform target)
    {
        this.HearingDetected = detected;

        if (detected && target != null)
        {
            this._HearingTarget = target;
            this._LastHeardPosition = target.position;
        }
        else
        {
            this._HearingTarget = null;
        }

        this.RecalculateVisionLevel();
    }

    public virtual void ClearHearingResult()
    {
        this.SetHearingResult(false, null);
    }

    // =========================
    // SMELL
    // =========================

    public virtual void SetSmellResult(
        bool detected,
        Transform target)
    {
        this.SmellDetected = detected;

        if (detected && target != null)
        {
            this._SmellTarget = target;
            this._LastSmelledPosition = target.position;
        }
        else
        {
            this._SmellTarget = null;
        }

        this.RecalculateVisionLevel();
    }

    public virtual void ClearSmellResult()
    {
        this.SetSmellResult(false, null);
    }

    // =========================
    // RECALCULATE
    // =========================

    protected virtual void RecalculateVisionLevel()
    {
        // 1. Vision luôn được ưu tiên cao nhất.
        if (this.VisionDetected && this._VisionTarget != null)
        {
            this._target = this._VisionTarget;
            this._VisionLevel = this._VisionDetectionLevel;
            this._MoveTargetPosition = this._VisionTarget.position;
            return;
        }

        // 2. Hearing ưu tiên sau Vision.
        if (this.HearingDetected && this._HearingTarget != null)
        {
            this._target = this._HearingTarget;
            this._VisionLevel = VisionLevel.Inspection;
            this._MoveTargetPosition = this._HearingTarget.position;
            return;
        }

        // 3. Smell ưu tiên sau Hearing.
        if (this.SmellDetected && this._SmellTarget != null)
        {
            this._target = this._SmellTarget;
            this._VisionLevel = VisionLevel.Inspection;
            this._MoveTargetPosition = this._SmellTarget.position;
            return;
        }

        // 4. Không còn nguồn phát hiện nào.
        this._target = null;
        this._VisionLevel = VisionLevel.None;
    }

    // =========================
    // POSITION
    // =========================

    public virtual void SetLastSeenPosition(Vector2 position)
    {
        this._LastSeenPosition = position;
    }

    public virtual void SetMoveTargetPosition(Vector2 position)
    {
        this._MoveTargetPosition = position;
    }

    // =========================
    // ALARM
    // =========================

    public virtual void SetAlarmPosition(Vector2 position)
    {
        this._AlarmPosition = position;
        this.HasAlarm = true;
        this._MoveTargetPosition = position;
    }

    public virtual void ClearAlarm()
    {
        this.HasAlarm = false;
    }

    // =========================
    // GENERAL
    // =========================

    public virtual void SetTarget(Transform target)
    {
        this._target = target;
    }

    public virtual void SetVisionLevel(VisionLevel visionLevel)
    {
        this._VisionLevel = visionLevel;
    }

    public virtual void ClearTarget()
    {
        this._target = null;

        this._VisionTarget = null;
        this._HearingTarget = null;
        this._SmellTarget = null;

        this.VisionDetected = false;
        this.HearingDetected = false;
        this.SmellDetected = false;

        this._VisionDetectionLevel = VisionLevel.None;
        this._VisionLevel = VisionLevel.None;
    }
}
