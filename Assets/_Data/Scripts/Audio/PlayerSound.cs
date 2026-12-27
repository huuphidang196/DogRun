using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tiếng từ việc player làm: bước chân, ném, làm ruộng, câu cá, tiền, nhặt đồ, bị cắn.
/// Chỉ nghe sự kiện và nhìn trạng thái, không sửa cách các hệ thống khác chạy.
/// </summary>
public class PlayerSound : PlayerCtrlAbstract
{
    [Header("Bước chân")]
    [Tooltip("Cứ đi được chừng này unit thì một bước")]
    [SerializeField] protected float _StepDistance = 1.9f;
    [Tooltip("Khu lát gỗ (bến thuyền): bước nghe tiếng gỗ")]
    [SerializeField] protected List<Rect> _WoodAreas = new List<Rect>();

    private readonly Dictionary<PlotData, PlotState> _PlotStates = new Dictionary<PlotData, PlotState>();

    private Vector2 _LastPosition;
    private float _Walked;
    private int _Money = -1;
    private bool _WasFishing;
    private bool _WasCatching;

    protected override void OnEnable()
    {
        base.OnEnable();

        if (this.PlayerCtrl.PlayerModel != null) this.PlayerCtrl.PlayerModel.OnThrowRelease += this.PlayThrow;
        MissionManager.OnPicked += this.PlayPick;
        GameFlowManager.OnBittenStarted += this.PlayBitten;
        ItemThrowableDespawn.OnEnded += this.PlayThrowEnd;
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        if (this.PlayerCtrl.PlayerModel != null) this.PlayerCtrl.PlayerModel.OnThrowRelease -= this.PlayThrow;
        MissionManager.OnPicked -= this.PlayPick;
        GameFlowManager.OnBittenStarted -= this.PlayBitten;
        ItemThrowableDespawn.OnEnded -= this.PlayThrowEnd;
    }

    protected override void Start()
    {
        base.Start();
        this._LastPosition = this.PlayerCtrl.transform.position;
    }

    protected virtual void PlayThrow() => AudioManager.Play(SoundId.THROW);
    protected virtual void PlayPick() => AudioManager.Play(SoundId.JINGLE_PICK);
    protected virtual void PlayBitten(DogObjCtrl dog) => AudioManager.Play(SoundId.BITTEN);

    // Dép trúng chó hoặc chó giẫm vỏ chuối
    protected virtual void PlayThrowEnd(ItemThrowableCtrl item, ThrowEndReason reason)
    {
        if (reason != ThrowEndReason.HitDog) return;

        bool isTrap = item.ItemThrowableInteraction != null && item.ItemThrowableInteraction.IsTrap;
        AudioManager.PlayAt(isTrap ? SoundId.SLIP : SoundId.HIT_DOG, item.transform.position, 5f, 24f);
    }

    protected virtual void Update()
    {
        this.UpdateSteps();
        this.UpdateMoney();
        this.UpdateFarm();
        this.UpdateFishing();
    }

    // =========================================================
    // BƯỚC CHÂN
    // =========================================================

    protected virtual void UpdateSteps()
    {
        Vector2 position = this.PlayerCtrl.transform.position;
        float moved = Vector2.Distance(position, this._LastPosition);
        this._LastPosition = position;

        // Dịch chuyển tức thời (tỉnh dậy ở Trạm xá, ngồi vào chỗ câu) thì không tính là bước
        if (moved > 1.5f) return;

        this._Walked += moved;
        if (this._Walked < this._StepDistance) return;
        this._Walked = 0f;

        // Đi rón rén thì bước nhẹ hẳn
        float volume = Mathf.Lerp(.25f, 1f, PlayerNoise.Level);
        AudioManager.Play(this.IsOnWood(position) ? SoundId.STEP_WOOD : SoundId.STEP_DIRT, volume);
    }

    protected virtual bool IsOnWood(Vector2 position)
    {
        foreach (Rect area in this._WoodAreas)
            if (area.Contains(position)) return true;

        return false;
    }

    // =========================================================
    // TIỀN, RUỘNG, CÂU CÁ
    // =========================================================

    protected virtual void UpdateMoney()
    {
        int money = this.PlayerCtrl.PlayerWallet.Money;
        if (money == this._Money) return;

        if (this._Money >= 0) AudioManager.Play(SoundId.COIN);
        this._Money = money;
    }

    protected virtual void UpdateFarm()
    {
        if (FarmingPlantManager.Instance == null) return;

        foreach (PlotData plot in FarmingPlantManager.Instance.Plots)
        {
            if (!this._PlotStates.TryGetValue(plot, out PlotState old))
            {
                this._PlotStates[plot] = plot.State;
                continue;
            }

            if (old == plot.State) continue;
            this._PlotStates[plot] = plot.State;

            if (plot.State == PlotState.Plowed) AudioManager.Play(SoundId.DIG);
            else if (plot.State == PlotState.Growing) AudioManager.Play(SoundId.WATER);
            else if (plot.State == PlotState.Empty && old == PlotState.Harvestable) AudioManager.Play(SoundId.HARVEST);
        }
    }

    protected virtual void UpdateFishing()
    {
        LakeFishingManager lake = AreaManager.Instance != null ? AreaManager.Instance.LakeFishingManager : null;
        if (lake == null) return;

        if (lake.IsAutoFishing && !this._WasFishing) AudioManager.Play(SoundId.ROD_CAST);
        this._WasFishing = lake.IsAutoFishing;

        if (lake.IsCatching && !this._WasCatching)
        {
            AudioManager.Play(SoundId.FISH_BITE);
            this.Invoke(nameof(this.PlayCatch), 1.4f);
        }

        this._WasCatching = lake.IsCatching;
    }

    protected virtual void PlayCatch() => AudioManager.Play(SoundId.FISH_CATCH);
}
