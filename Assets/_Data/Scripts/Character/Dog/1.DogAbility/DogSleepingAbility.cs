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
    }

    // Tự đếm thời gian ngủ, hết giờ thì thức dậy
    protected override void Update()
    {
        base.Update();

        if (!this._IsSleeping) return;

        this._SleepTimer -= Time.deltaTime;

        if (this._SleepTimer > 0f) return;

        this.WakeUp();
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
    }
}
