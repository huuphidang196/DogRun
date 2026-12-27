
using UnityEngine;

public class DogVision : DogCtrlAbstract
{
    private const string GRASS_TAG = "Grass";

    [Header("Layer")]
    [SerializeField] private LayerMask _TargetMask;
    [SerializeField] private LayerMask _ObstacleMask;

    // Góc nhìn và các tầm Inspection, Chase, Attack lấy từ DogConfigSO, chỉnh ở SO của từng con
    [Header("Range")]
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

        // Player ở khu đặc biệt (chợ, bến câu cá, ruộng của Player): coi như không thấy, để DogBrain cho về nhà.
        // Tí nấp trong đống rơm, tiếng trống bỏi đang đánh lạc hướng, hoặc con này không thèm món Tí đang ôm: cũng không thấy
        if (AreaManager.IsPlayerInDogFreeArea() || HideSpot.IsHidden || Time.time < this._BlindUntil ||
            DogHunger.IsActive && !DogHunger.IsHungry(this.DogObjCtrl))
        {
            this.DogObjCtrl.DogInputData.ClearVisionResult();
            return;
        }

        this._ScanTimer -= Time.deltaTime;

        if (this._ScanTimer > 0f) return;

        this._ScanTimer = this.DogObjCtrl.DogConfig.ScanInterval;

        this.ScanVision();
    }

    private float _BlindUntil;

    /// <summary>Quên Player trong time giây (nghe tiếng trống bỏi ở chỗ khác).</summary>
    public virtual void Blind(float time)
    {
        this._BlindUntil = Time.time + time;
        this._LastTarget = null;
        this.DogObjCtrl.DogInputData.ClearTarget();
    }

    protected virtual void ScanVision()
    {
        Collider2D[] targets = Physics2D.OverlapCircleAll(
            transform.position,
            this.DogObjCtrl.DogConfig.InspectionRange,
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

            bool isHidden = !this.HasLineOfSight(target.transform, direction, distance, out bool isBlocked);

            // Bản mới: khuất sau đống rơm mà ở sát bên thì vẫn đánh hơi ra
            if (isHidden && (this.DogObjCtrl.DogConfig.CloseSenseRange <= 0f || distance > this.GetSenseRange())) continue;

            VisionLevel level = this.GetVisionLevel(distance);

            // Còn vật cản ở giữa thì chạy vòng qua đã, không vồ vào đống rơm hay hàng rào
            if ((isHidden || isBlocked) && level == VisionLevel.Attack) level = VisionLevel.Chase;

            // Bản mới: player đi rón rén thì ở quãng này chó chưa để ý
            if (level == VisionLevel.None && this.DogObjCtrl.DogConfig.SneakSightScale < 1f) continue;

            bestDistance = distance;
            bestTarget = target.transform;
            bestLevel = level;
        }

        if (bestTarget == null)
        {
            if (this.TryRememberTarget()) return;

            this.DogObjCtrl.DogInputData.ClearVisionResult();
            return;
        }

        this._LastTarget = bestTarget;
        this._LastSeenTime = Time.time;

        this.DogObjCtrl.DogInputData.SetVisionResult(
            true,
            bestTarget,
            bestLevel,
            bestTarget.position
        );
    }

    // Chọn con chó trong cửa sổ Scene thì thấy: đỏ = tầm vồ, cam = tầm đuổi, vàng = tầm dò xét, xanh = đánh hơi mọi phía
    protected virtual void OnDrawGizmosSelected()
    {
        DogObjCtrl dog = this.DogObjCtrl != null ? this.DogObjCtrl : this.GetComponentInParent<DogObjCtrl>();
        if (dog == null || dog.DogConfig == null) return;

        Vector3 center = this._VisionPoint != null ? this._VisionPoint.position : this.transform.position;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(center, dog.DogConfig.InspectionRange);
        Gizmos.color = new Color(1f, 0.55f, 0f);
        Gizmos.DrawWireSphere(center, dog.DogConfig.ChaseRange);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(center, Mathf.Max(this._SenseRange, dog.DogConfig.CloseSenseRange));
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(center, dog.DogConfig.AttackRange);
    }

    private Transform _LastTarget;
    private float _LastSeenTime = -100f;

    /// <summary>
    /// Bản mới (ChaseMemory trong SO): đang đuổi mà player khuất sau gốc cây, đống rơm thì vẫn đoán được đường một lúc,
    /// không đứng ngẩn ra ngay. Quá thời gian đó mới coi là mất dấu.
    /// </summary>
    protected virtual bool TryRememberTarget()
    {
        float memory = this.DogObjCtrl.DogConfig.ChaseMemory;

        if (memory <= 0f || this._LastTarget == null) return false;
        if (this.DogObjCtrl.DogBrain.CurrentState != DogState.Chase) return false;
        if (Time.time - this._LastSeenTime > memory) return false;

        this.DogObjCtrl.DogInputData.SetVisionResult(
            true,
            this._LastTarget,
            VisionLevel.Chase,
            this._LastTarget.position
        );
        return true;
    }

    // Quãng đánh hơi ra player ở mọi phía. Con đang thảnh thơi mà player đi rón rén thì chỉ nhận ra khi đã rất gần,
    // nhờ vậy vẫn lẻn sau lưng nó được. Chạy hay đứng sừng sững ở gần thì nó biết ngay
    protected virtual float GetSenseRange()
    {
        float close = this.DogObjCtrl.DogConfig.CloseSenseRange;
        if (close <= this._SenseRange) return this._SenseRange;

        return PlayerNoise.IsSneaking && !this.IsAlerted() ? this._SenseRange : close;
    }

    protected virtual bool CheckFOV(Vector2 direction, float distance)
    {
        if (distance <= this.GetSenseRange()) return true;

        // Bản mới: chó đang cảnh giác thì ngoái nhìn quanh, player ở trong tầm đuổi là thấy, kể cả ở sau lưng
        if (this.DogObjCtrl.DogConfig.CloseSenseRange > 0f &&
            distance <= this.DogObjCtrl.DogConfig.ChaseRange &&
            this.IsAlerted())
            return true;

        Vector2 facing =
            this.DogObjCtrl.DogMovementNavigation.GetFacingDirection();

        float angle = Vector2.Angle(facing, direction);

        // Bản mới: hình con chó chỉ quay trái, phải. Đang đi lên hay đi xuống thì mắt phải nhìn theo hướng đi,
        // không thì player đứng ngay trước mũi mà nó vẫn đi qua
        if (this.DogObjCtrl.DogConfig.CloseSenseRange > 0f && this.DogObjCtrl.AIPath != null)
        {
            Vector2 move = this.DogObjCtrl.AIPath.desiredVelocity;
            if (move.sqrMagnitude > 0.5f) angle = Mathf.Min(angle, Vector2.Angle(move, direction));
        }

        return angle <= this.DogObjCtrl.DogConfig.FOVAngle * 0.5f;
    }

    // Đồng bọn đang đuổi, đang vồ trong khoảng này thì con đứng gần cũng ngoái lại nhìn
    private const float FRIEND_BARK_RANGE = 6.5f;

    // Chỉ con đang thảnh thơi trong sân mới nhìn theo góc nhìn, để player còn lẻn sau lưng nó được.
    // Đang chạy về, đang tìm, đang đuổi, vừa bị ném trúng, hay nghe đồng bọn sủa ở gần thì để ý xung quanh
    protected virtual bool IsAlerted()
    {
        switch (this.DogObjCtrl.DogBrain.CurrentState)
        {
            case DogState.Idle:
            case DogState.Patrol:
                return DogPack.IsFriendHunting(this.DogObjCtrl, FRIEND_BARK_RANGE);

            case DogState.Sleep:
                return false;

            default:
                return true;
        }
    }

    protected virtual bool HasLineOfSight(
        Transform target,
        Vector2 direction,
        float distance,
        out bool isBlocked)
    {
        isBlocked = false;
        bool isSeeOver = this.DogObjCtrl.DogConfig.CloseSenseRange > 0f && this.IsAlerted();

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

            bool isTarget = hit.collider.transform == target || hit.collider.transform.IsChildOf(target);
            if (isTarget) return true;

            isBlocked = true;

            // Bản mới: hàng rào thấp, gốc cây, cột điện thì con chó đang cảnh giác vẫn nhìn qua được
            if (isSeeOver && hit.collider.GetComponentInParent<LowCover>() != null) continue;

            return false;
        }

        return false;
    }

    // Bản mới (có ChaseMemory): đã đuổi rồi thì bám tới hết tầm nhìn, không phải cứ xa hơn ChaseRange là bỏ.
    // Nhờ vậy chó đuổi player qua mấy con đường chứ không dừng ngay ngoài cổng.
    protected virtual float GetChaseRange()
    {
        DogConfigSO config = this.DogObjCtrl.DogConfig;
        DogState state = this.DogObjCtrl.DogBrain.CurrentState;

        bool isHotPursuit = config.ChaseMemory > 0f && (state == DogState.Chase || state == DogState.Attack);
        return isHotPursuit ? Mathf.Max(config.ChaseRange, config.InspectionRange) : config.ChaseRange;
    }

    // Bản mới (SneakSightScale trong SO): player đi rón rén thì con chó đang thảnh thơi, hay mới chỉ nghi ngờ tới dò xét,
    // phải ở gần hơn mới nhận ra. Nhờ vậy thấy dấu hỏi trên đầu chó thì còn kịp lùi lại.
    // Đứng yên trước mặt chó, hay chó đang trên đường về nhà, đang tìm, đang đuổi thì thấy đủ tầm như số trong SO.
    protected virtual float GetSightScale()
    {
        float scale = this.DogObjCtrl.DogConfig.SneakSightScale;
        if (scale >= 1f) return 1f;

        switch (this.DogObjCtrl.DogBrain.CurrentState)
        {
            case DogState.Idle:
            case DogState.Patrol:
            case DogState.Inspect:
                // Trưa nắng chó lim dim, nhìn gần hơn (DayLight)
                return (PlayerNoise.IsSneaking ? scale : 1f) * DayEffects.DogSense;

            default:
                return 1f;
        }
    }

    protected virtual VisionLevel GetVisionLevel(float distance)
    {
        if (distance <= this.DogObjCtrl.DogConfig.AttackRange)
            return VisionLevel.Attack;

        // Nhìn gần lại cũng như player đứng xa ra
        distance /= this.GetSightScale();

        if (distance <= this.GetChaseRange())
            return VisionLevel.Chase;

        if (distance <= this.DogObjCtrl.DogConfig.InspectionRange)
            return VisionLevel.Inspection;

        return VisionLevel.None;
    }
}
