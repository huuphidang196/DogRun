using System;
using UnityEngine;

/// <summary>
/// Vồ cắn. SO để BiteWindup = 0 thì chỉ đứng diễn hoạt ảnh như bản cũ.
/// Có BiteWindup thì một cú vồ gồm 4 nhịp:
/// - Windup: gầm, vẫn chạy bám sát (người chơi nghe tiếng gầm thì còn kịp né hoặc ném dép).
/// - Aim: khựng lại thủ thế, chốt hướng đón đầu theo đường player chạy LÚC NÓ GẦM.
/// - Lunge: nhảy theo hướng đã chốt. Cứ chạy thẳng là bị cắn, đổi hướng sau tiếng gầm thì hụt.
/// - Recover: hụt thì đứng thở một lúc.
/// </summary>
public class DogAttackState : DogStateAbstract, IDogState
{
    public DogState StateType => DogState.Attack;

    private enum BitePhase
    {
        None,
        Windup,
        Aim,
        Lunge,
        Recover
    }

    // Clip Attack của bản mới có 8 khung: gầm, thu người | bật lên, bay, cắn, hạ xuống | tiếp đất, đứng dậy
    private const float CLIP_CROUCH_FROM = 0.125f;
    private const float CLIP_LUNGE_FROM = 0.25f;
    private const float CLIP_LUNGE_TO = 0.75f;
    // Cắn trúng thì hiện tiếp từ khung cắn, dù cú nhảy ngắn tới đâu
    private const float CLIP_BITE_FROM = 0.5f;
    private const float BITE_LAND_TIME = 0.55f;

    // Vồ hụt, tiếp đất xong thì đứng thở (hoạt ảnh đứng yên) chứ không giữ mãi khung cuối
    private const float LAND_TIME = 0.4f;

    // Hết nhịp gầm mà player đã chạy xa hơn tầm vồ chừng này thì thôi không vồ, chạy đuổi tiếp
    private const float LUNGE_EXTRA_RANGE = 1f;

    // Đang gầm thì bám theo chứ không áp sát hơn chừng này phần tầm vồ, để nghe tiếng gầm còn kịp né sang ngang
    private const float WINDUP_KEEP_SHARE = 0.65f;
    private const float WINDUP_KEEP_MIN = 1.7f;

    protected float KeepDistance =>
        Mathf.Max(WINDUP_KEEP_MIN, this.DogObjCtrl.DogConfig.AttackRange * WINDUP_KEEP_SHARE);

    // Đón đầu bao nhiêu phần đường player sẽ chạy trong lúc chó thủ thế và nhảy (0 = nhắm đúng chỗ đang đứng)
    private const float AIM_LEAD = 0.7f;

    [Header("Bite (Debug)")]
    [SerializeField] private BitePhase _Phase = BitePhase.None;
    [SerializeField] private float _Timer;

    private Vector2 _LungeDirection;
    private Vector2 _GrowlVelocity;
    private float _NextGrowlTime;
    private bool _IsGrowlPose;
    private bool _IsResting;
    private float _LandTime;

    public event Action OnGrowl;
    public event Action OnLunge;
    public event Action OnMiss;

    /// <summary>Đang giữa cú vồ: DogBrain chờ làm xong mới đổi State.</summary>
    public bool IsBusy => this._Phase != BitePhase.None;

    protected bool CanBite =>
        this.DogObjCtrl.DogConfig != null &&
        this.DogObjCtrl.DogConfig.BiteWindup > 0f &&
        this.DogObjCtrl.DogBiteInteraction != null;

    protected override void ResetValue()
    {
        base.ResetValue();

        this._Phase = BitePhase.None;
    }

    // Chó bị tắt giữa chừng (đưa về chỗ canh sau End Game): trả lại lượt vồ, không giữ mãi
    protected override void OnDisable()
    {
        base.OnDisable();
        if (this.DogObjCtrl != null) DogPack.EndAttack(this.DogObjCtrl);
    }

    public void Enter()
    {
        this.DogObjCtrl.DogInputMovement.ChangeSpeedData(this.StateType);

        this.DogObjCtrl.DogCollisionController.UpdateCollisionByState(this.StateType);

        if (this.CanBite)
        {
            DogPack.BeginAttack(this.DogObjCtrl);

            if (this.CanGrowl) this.StartWindup();
            else this.DogObjCtrl.DogModel.Play(DogAnimationState.Run);
            return;
        }

        this.DogObjCtrl.DogModel.Play(DogAnimationState.Attack);
    }

    public void Tick()
    {
        if (!this.CanBite) return;

        this._Timer -= Time.deltaTime;

        switch (this._Phase)
        {
            // Vừa vồ hụt xong mà player vẫn đứng sát bên: vồ tiếp. Vừa gầm hụt thì bám theo đã, lát sau mới gầm lại
            case BitePhase.None:
                if (this.CanGrowl && DogPack.CanAttack(this.DogObjCtrl)) this.StartWindup();
                else this.FollowPlayer();
                break;

            case BitePhase.Windup:
                this.TickWindup();
                break;

            case BitePhase.Aim:
                if (this._Timer <= 0f) this.StartLunge();
                break;

            case BitePhase.Lunge:
                this.TickLunge();
                break;

            case BitePhase.Recover:
                this.TickRecover();
                break;
        }
    }

    public void Exit()
    {
        this._Phase = BitePhase.None;
        DogPack.EndAttack(this.DogObjCtrl);
    }

    // =========================================================
    // WINDUP
    // =========================================================

    protected virtual void StartWindup()
    {
        Transform target = this.DogObjCtrl.DogInputData.Target;
        if (target == null) return;

        DogPack.BeginAttack(this.DogObjCtrl);

        this._Phase = BitePhase.Windup;
        this._Timer = this.GetWindupTime();
        this._GrowlVelocity = this.GetPlayerVelocity();
        this._IsGrowlPose = false;

        this.DogObjCtrl.DogModel.Play(DogAnimationState.Run);
        this.OnGrowl?.Invoke();

        this.TickWindup();
    }

    // Chừng này giây chưa vồ thì cú tới tính là cú đầu tiên của lần đuổi mới
    private const float NEW_CHASE_TIME = 8f;
    private float _LastWindupTime = -100f;

    // Cú đầu tiên gầm lâu hơn một chút để người đang chạy kịp né, các cú sau dồn dập hơn. Đứng yên thì không được nới
    protected virtual float GetWindupTime()
    {
        DogConfigSO config = this.DogObjCtrl.DogConfig;
        bool isFirst = Time.time - this._LastWindupTime > NEW_CHASE_TIME && !DogPack.IsPlayerStill;
        this._LastWindupTime = Time.time;

        return isFirst ? config.BiteWindup + config.FirstWindupExtra : config.BiteWindup;
    }

    protected virtual void TickWindup()
    {
        Transform player = this.GetPlayer();

        if (player == null)
        {
            this._Phase = BitePhase.None;
            return;
        }

        // Vẫn chạy áp sát trong lúc gầm
        float speed = this.FollowPlayer();
        this.UpdateGrowlPose(player, speed);

        if (this._Timer > 0f) return;

        float range = this.DogObjCtrl.DogConfig.AttackRange + LUNGE_EXTRA_RANGE;

        if (this.GetToPlayer(player).magnitude > range)
        {
            this._Phase = BitePhase.None;
            this._NextGrowlTime = Time.time + this.DogObjCtrl.DogConfig.GrowlCooldown;
            if (this._IsGrowlPose) this.DogObjCtrl.DogModel.Play(DogAnimationState.Run);
            return;
        }

        this.StartAim(player);
    }

    protected virtual bool CanGrowl => Time.time >= this._NextGrowlTime;

    /// <summary>Chạy bám theo player, không áp sát hơn KeepDistance. Trả về tốc độ đang chạy.</summary>
    protected virtual float FollowPlayer()
    {
        Transform player = this.GetPlayer();
        if (player == null) return 0f;

        float speed = this.DogObjCtrl.DogInputMovement.GetChaseSpeed();
        float brake = this.DogObjCtrl.DogMovementNavigation.SkidDeceleration;
        Vector2 toPlayer = this.GetToPlayer(player);

        if (brake > 0f)
        {
            // Phanh từ từ nên phải hãm từ trước: tới đúng khoảng cách cần giữ thì chỉ còn chạy bằng tốc độ player đang bỏ xa mình
            float gap = Mathf.Max(0f, toPlayer.magnitude - this.KeepDistance);
            float away = Mathf.Max(0f, Vector2.Dot(this.GetPlayerVelocity(), toPlayer.normalized));
            speed = Mathf.Min(speed, away + Mathf.Sqrt(1.6f * brake * gap));
        }
        else if (toPlayer.magnitude < this.KeepDistance) speed = Mathf.Min(speed, this.GetPlayerVelocity().magnitude);

        this.DogObjCtrl.DogInputMovement.ChangeSpeed(speed);
        this.DogObjCtrl.DogInputData.SetMoveTargetPosition(player.position);
        return speed;
    }

    // Player đứng yên thì chó cũng đứng lại nhe răng, không chạy tại chỗ
    protected virtual void UpdateGrowlPose(Transform player, float speed)
    {
        bool isStill = speed < 1f;
        if (isStill == this._IsGrowlPose) return;

        this._IsGrowlPose = isStill;

        if (!isStill)
        {
            this.DogObjCtrl.DogModel.Play(DogAnimationState.Run);
            return;
        }

        this.DogObjCtrl.DogModel.FaceTo(player.position);
        this.DogObjCtrl.DogModel.PlaySegment(DogAnimationState.Attack, 0f, CLIP_CROUCH_FROM - 0.01f, Mathf.Max(0.05f, this._Timer));
    }

    // =========================================================
    // AIM
    // =========================================================

    protected virtual void StartAim(Transform player)
    {
        DogConfigSO config = this.DogObjCtrl.DogConfig;

        this._Phase = BitePhase.Aim;
        this._Timer = config.BiteAimTime;

        // Đón đầu theo hướng player chạy lúc nghe tiếng gầm: đổi hướng sau tiếng gầm là né được
        float time = config.BiteAimTime + this.GetToPlayer(player).magnitude / Mathf.Max(1f, config.BiteLungeSpeed);
        Vector2 aim = this.GetToPlayer(player) + this._GrowlVelocity * time * AIM_LEAD;
        this._LungeDirection = aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.right;

        // Dừng AIPath, cú nhảy do AIPath.Move đẩy đi (vẫn va vào nhà, tường như thường)
        this.DogObjCtrl.DogInputMovement.ChangeSpeed(0f);
        this.DogObjCtrl.DogInputData.SetMoveTargetPosition(this.DogObjCtrl.transform.position);
        this.DogObjCtrl.DogModel.FaceTo((Vector2)this.DogObjCtrl.transform.position + this._LungeDirection);

        if (config.BiteAimTime <= 0f)
        {
            this.StartLunge();
            return;
        }

        this.DogObjCtrl.DogModel.PlaySegment(DogAnimationState.Attack, CLIP_CROUCH_FROM, CLIP_LUNGE_FROM - 0.01f, config.BiteAimTime);
    }

    // =========================================================
    // LUNGE
    // =========================================================

    protected virtual void StartLunge()
    {
        DogConfigSO config = this.DogObjCtrl.DogConfig;

        this._Phase = BitePhase.Lunge;
        this._Timer = config.BiteLungeTime;

        this.DogObjCtrl.DogModel.PlaySegment(
            DogAnimationState.Attack, CLIP_LUNGE_FROM, CLIP_LUNGE_TO, config.BiteLungeTime);

        this.OnLunge?.Invoke();
    }

    protected virtual void TickLunge()
    {
        DogConfigSO config = this.DogObjCtrl.DogConfig;

        this.DogObjCtrl.AIPath.Move(this._LungeDirection * config.BiteLungeSpeed * Time.deltaTime);

        Transform player = this.GetPlayer();

        if (player != null && this.GetToPlayer(player).magnitude <= config.BiteRadius)
        {
            this.StartRecover(true);
            this.DogObjCtrl.DogBiteInteraction.Interact(player.gameObject);
            return;
        }

        if (this._Timer > 0f) return;

        this.StartRecover(false);
        this.OnMiss?.Invoke();
    }

    // =========================================================
    // RECOVER
    // =========================================================

    protected virtual void StartRecover(bool isBite)
    {
        DogConfigSO config = this.DogObjCtrl.DogConfig;

        this._Phase = BitePhase.Recover;
        this._Timer = config.BiteRecover;

        // Nhảy xong là nhường lượt ngay. Giữ lượt cả lúc đứng thở thì một con vồ mãi, các con khác chỉ đứng nhìn
        DogPack.EndAttack(this.DogObjCtrl);

        this.DogObjCtrl.DogInputMovement.ChangeSpeed(0f);
        this.DogObjCtrl.DogInputData.SetMoveTargetPosition(this.DogObjCtrl.transform.position);

        this._LandTime = Mathf.Min(isBite ? BITE_LAND_TIME : LAND_TIME, config.BiteRecover);
        this.DogObjCtrl.DogModel.PlaySegment(
            DogAnimationState.Attack, isBite ? CLIP_BITE_FROM : CLIP_LUNGE_TO, 0.99f, this._LandTime);

        this._IsResting = false;
    }

    protected virtual void TickRecover()
    {
        if (!this._IsResting && this._Timer <= this.DogObjCtrl.DogConfig.BiteRecover - this._LandTime - 0.1f)
        {
            this._IsResting = true;
            this.DogObjCtrl.DogModel.Play(DogAnimationState.Idle);
        }

        if (this._Timer <= 0f) this._Phase = BitePhase.None;
    }

    // =========================================================
    // HELPERS
    // =========================================================

    protected virtual Transform GetPlayer()
    {
        return PlayerCtrl.Instance != null ? PlayerCtrl.Instance.transform : null;
    }

    protected virtual Vector2 GetPlayerVelocity()
    {
        ObjMovement movement = PlayerCtrl.Instance != null ? PlayerCtrl.Instance.ObjMovement : null;
        return movement != null && movement.Rigidbody2D != null ? movement.Rigidbody2D.velocity : Vector2.zero;
    }

    protected virtual Vector2 GetToPlayer(Transform player)
    {
        return (Vector2)player.position - (Vector2)this.DogObjCtrl.transform.position;
    }
}
