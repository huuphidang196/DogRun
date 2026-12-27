using UnityEngine;

/// <summary>
/// Chỉ phụ trách việc ngủ: ngủ bao lâu, khi nào thức.
/// Việc chuyển State (Sleep / Patrol / Idle) do DogBrain quyết định.
/// Đường duy nhất để ngủ: DogBrain gọi EnterSleep() khi Idle kết thúc (trong PatrolArea).
/// </summary>
public class DogSleepingAbility : DogAbilityBase
{
    [Header("Sleep")]
    [SerializeField] private float _SleepDuration = 10f;

    [Header("Runtime")]
    [SerializeField] private bool _IsSleeping = false;

    private float _SleepTimer;

    public bool IsSleeping => this._IsSleeping;

    public float SleepTimer => this._SleepTimer;

    // Gọi trong OnEnable (vào game hoặc lấy lại từ Pool):
    // đè giá trị đã lưu trong scene / prefab, luôn bắt đầu ở trạng thái thức.
    protected override void ResetValue()
    {
        base.ResetValue();

        this._IsSleeping = false;
        this._SleepTimer = 0f;
        this._WakingTimer = 0f;
    }

    // Tự đếm thời gian ngủ, hết giờ thì thức dậy
    protected override void Update()
    {
        base.Update();

        if (!this._IsSleeping) return;

        // Bản mới: player chạy sát bên thì giật mình tỉnh dậy, và lúc dậy có vươn vai
        if (this.TickWaking()) return;
        if (this.IsWokenByNoise()) this._SleepTimer = 0f;

        this._SleepTimer -= Time.deltaTime;

        if (this._SleepTimer > 0f) return;

        if (this.StartWaking()) return;

        this.WakeUp();
    }

    private float _WakingTimer;
    public bool IsWaking => this._WakingTimer > 0f;

    protected virtual bool IsWokenByNoise()
    {
        DogConfigSO config = this.DogObjCtrl != null ? this.DogObjCtrl.DogConfig : null;

        if (config == null || config.WakeUpRange <= 0f || PlayerCtrl.Instance == null) return false;

        float range = config.WakeUpRange * PlayerNoise.Level;
        Vector2 toPlayer = PlayerCtrl.Instance.transform.position - this.DogObjCtrl.transform.position;

        return range > 0f && toPlayer.sqrMagnitude <= range * range;
    }

    // Vươn vai xong mới thật sự thức: trong lúc đó vẫn chưa nhìn thấy gì, player còn kịp lùi ra
    protected virtual bool StartWaking()
    {
        DogConfigSO config = this.DogObjCtrl != null ? this.DogObjCtrl.DogConfig : null;

        if (config == null ||
            config.SpecialMoment != DogSpecialMoment.OnWake ||
            config.SpecialTime <= 0f ||
            !this.DogObjCtrl.DogModel.HasSpecialClip)
        {
            return false;
        }

        this._WakingTimer = config.SpecialTime;
        this.DogObjCtrl.DogModel.Play(DogAnimationState.Special);
        return true;
    }

    protected virtual bool TickWaking()
    {
        if (this._WakingTimer <= 0f) return false;

        this._WakingTimer -= Time.deltaTime;
        if (this._WakingTimer > 0f) return true;

        this.WakeUp();
        return true;
    }

    /// <summary>
    /// DogBrain gọi khi cho chó ngủ (chỉ khi ở trong PatrolArea).
    /// </summary>
    public virtual void EnterSleep()
    {
        if (this._IsSleeping) return;

        this._IsSleeping = true;
        this._SleepTimer = Mathf.Max(0f, this._SleepDuration);
    }

    /// <summary>
    /// Thức dậy: hết giờ ngủ, hết Stun, hoặc ra ngoài PatrolArea.
    /// </summary>
    public virtual void WakeUp()
    {
        if (!this._IsSleeping) return;

        this._IsSleeping = false;
        this._SleepTimer = 0f;
        this._WakingTimer = 0f;
    }
}
