
using UnityEngine;

public class DogVision : DogCtrlAbstract
{
    private const string GRASS_TAG = "Grass";

    [Header("Layer")]
    [SerializeField] private LayerMask _TargetMask;
    [SerializeField] private LayerMask _ObstacleMask;

    [Header("View")]
    [SerializeField] private float _FOVAngle = 180f;

    [Header("Range")]
    [SerializeField] private float _InspectionRange = 12f;
    [SerializeField] private float _ChaseRange = 8f;
    [SerializeField] private float _AttackRange = 1.5f;
    [SerializeField] private float _SenseRange = 3f;

    [Header("Reference")]
    [SerializeField] private Transform _VisionPoint;

    [Header("Scan")]
    [SerializeField] private float _ScanTimer;

    protected override void LoadComponents()
    {
        base.LoadComponents();
        this.LoadVisionPoint();
    }

    protected virtual void LoadVisionPoint()
    {
        if (this._VisionPoint != null) return;

        this._VisionPoint = transform.Find("VisionPoint");
    }

    protected virtual void Update()
    {
        // Đang ngủ: xoá Vision và không quét (mỗi frame)
        DogSleepingAbility sleeping =
            this.DogObjCtrl.DogAbilityBase as DogSleepingAbility;

        if (sleeping != null && sleeping.IsSleeping)
        {
            this.DogObjCtrl.DogInputData.ClearVisionResult();
            return;
        }

        if (this.DogObjCtrl.transform.position.y < 2f || FarmingPlantManager.Instance != null && FarmingPlantManager.Instance.CheckPlayerInPlot())
        {
            this.DogObjCtrl.DogInputData.ClearVisionResult();
            return;
        }

        this._ScanTimer -= Time.deltaTime;

        if (this._ScanTimer > 0f) return;

        this._ScanTimer = this.DogObjCtrl.DogConfig.ScanInterval;

        this.ScanVision();
    }

    protected virtual void ScanVision()
    {
        Collider2D[] targets = Physics2D.OverlapCircleAll(
            transform.position,
            this._InspectionRange,
            this._TargetMask
        );

        Transform bestTarget = null;
        float bestDistance = float.MaxValue;
        VisionLevel bestLevel = VisionLevel.None;

        foreach (Collider2D target in targets)
        {
            if (target == null) continue;

            float distance = Vector2.Distance(
                this._VisionPoint.position,
                target.transform.position
            );

            if (distance > bestDistance) continue;

            Vector2 direction =
                ((Vector2)target.transform.position -
                 (Vector2)this._VisionPoint.position).normalized;

            if (!this.CheckFOV(direction, distance)) continue;
            if (!this.HasLineOfSight(target.transform, direction, distance))
                continue;

            bestDistance = distance;
            bestTarget = target.transform;
            bestLevel = this.GetVisionLevel(distance);
        }

        if (bestTarget == null)
        {
            this.DogObjCtrl.DogInputData.ClearVisionResult();
            return;
        }

        this.DogObjCtrl.DogInputData.SetVisionResult(
            true,
            bestTarget,
            bestLevel,
            bestTarget.position
        );
    }

    protected virtual bool CheckFOV(Vector2 direction, float distance)
    {
        if (distance <= this._SenseRange)
            return true;

        Vector2 facing =
            this.DogObjCtrl.DogMovementNavigation.GetFacingDirection();

        float angle = Vector2.Angle(facing, direction);

        return angle <= this._FOVAngle * 0.5f;
    }

    protected virtual bool HasLineOfSight(
        Transform target,
        Vector2 direction,
        float distance)
    {
        RaycastHit2D[] hits = Physics2D.RaycastAll(
            this._VisionPoint.position,
            direction,
            distance,
            this._TargetMask | this._ObstacleMask
        );

        Debug.DrawRay(
            this._VisionPoint.position,
            direction * distance,
            Color.red
        );

        // Vật đầu tiên chắn tầm nhìn. Bãi cỏ chỉ chặn đường đi, không che mắt.
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider.CompareTag(GRASS_TAG)) continue;

            return hit.collider.transform == target ||
                   hit.collider.transform.IsChildOf(target);
        }

        return false;
    }

    protected virtual VisionLevel GetVisionLevel(float distance)
    {
        if (distance <= this._AttackRange)
            return VisionLevel.Attack;

        if (distance <= this._ChaseRange)
            return VisionLevel.Chase;

        if (distance <= this._InspectionRange)
            return VisionLevel.Inspection;

        return VisionLevel.None;
    }
}
