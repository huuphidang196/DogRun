using System;
using UnityEngine;

/// <summary>
/// Gom dữ liệu trong scene để lưu, và trả dữ liệu về đúng chỗ khi vào lại game.
/// Chạy trước các script khác để lúc chúng Start thì kho đồ, tiền, ruộng đã đúng.
/// Tắt "Tự động lưu" trong Cài đặt thì chỉ lưu khi xong nhiệm vụ.
/// </summary>
[DefaultExecutionOrder(-60)]
public class GameSaver : Singleton<GameSaver>
{
    private const float DEFAULT_INTERVAL = 60f;

    public SaveData Data { get; private set; } = new SaveData();

    private float _Timer;
    private bool _IsReady;

    protected override void Start()
    {
        base.Start();

        SaveData saved = SaveManager.Load();
        if (saved != null)
        {
            this.Data = saved;
            this.Apply(saved);
        }

        this._Timer = this.GetInterval();
        this._IsReady = true;
    }

    protected virtual void Update()
    {
        this.Data.PlayTime += Time.deltaTime;

        if (!GameSettings.AutoSave || GamePause.IsPaused) return;

        this._Timer -= Time.deltaTime;
        if (this._Timer > 0f) return;

        this.SaveNow();
    }

    protected virtual void OnApplicationPause(bool isPaused)
    {
        if (isPaused) this.SaveOnLeave();
    }

    protected virtual void OnApplicationQuit() => this.SaveOnLeave();

    // Tắt Tự động lưu thì tiền, đồ đạc giữ như lần lưu trước, nhưng giờ trong làng vẫn nhớ
    protected virtual void SaveOnLeave()
    {
        if (GameSettings.AutoSave)
        {
            this.SaveNow();
            return;
        }

        SaveData saved = SaveManager.Load();
        if (!this._IsReady || saved == null || GameClock.Instance == null) return;

        saved.ClockMinutes = GameClock.Instance.TotalMinutes;
        SaveManager.Save(saved);
    }

    protected virtual float GetInterval()
    {
        SystemConfigSO config = GameController.Instance != null ? GameController.Instance.SystemConfig : null;
        return config != null && config.SaveInterval > 5f ? config.SaveInterval : DEFAULT_INTERVAL;
    }

    // =========================================================
    // LƯU
    // =========================================================

    public virtual void SaveNow()
    {
        if (!this._IsReady || PlayerCtrl.Instance == null) return;

        this._Timer = this.GetInterval();
        this.Collect();
        SaveManager.Save(this.Data);
    }

    protected virtual void Collect()
    {
        PlayerCtrl player = PlayerCtrl.Instance;

        this.Data.Money = player.PlayerWallet.Money;

        this.Data.Items.Clear();
        foreach (ItemData item in player.PlayerInventory.Items)
        {
            if (item == null || item.ItemDefinitionSO == null) continue;

            this.Data.Items.Add(new ItemSave
            {
                Type = item.ItemDefinitionSO.ItemType.ToString(),
                Amount = item.Amount
            });
        }

        this.CollectPlots();

        if (GameClock.Instance != null) this.Data.ClockMinutes = GameClock.Instance.TotalMinutes;

        // Vừa vào cảnh, cốt truyện chưa kịp chạy mà đã thoát: giữ nguyên tiến độ đang có trong file
        if (MissionManager.Instance != null && MissionManager.Instance.IsRunning)
        {
            this.Data.MissionIndex = MissionManager.Instance.Index;
            this.Data.MissionPhase = (int)MissionManager.Instance.GetPhaseToSave();
        }

        // Đang đứng trong sân chó hoặc đang bị đuổi thì không lưu chỗ đứng, lần sau vào từ cổng làng
        bool isSafe = (DogYard.Instance == null || !DogYard.Instance.IsPlayerInside) && DogPack.ChaserCount == 0;
        this.Data.HasPosition = isSafe;
        this.Data.X = player.transform.position.x;
        this.Data.Y = player.transform.position.y;
    }

    protected virtual void CollectPlots()
    {
        this.Data.Plots.Clear();
        if (FarmingPlantManager.Instance == null) return;

        foreach (PlotData plot in FarmingPlantManager.Instance.Plots)
        {
            if (plot.State == PlotState.Empty || plot.CropSO == null) continue;

            this.Data.Plots.Add(new PlotSave
            {
                X = plot.Origin.x,
                Y = plot.Origin.y,
                State = (int)plot.State,
                Crop = plot.CropSO.CropType.ToString(),
                Stage = (int)plot.GrowthStage,
                Timer = plot.GrowTimer
            });
        }
    }

    // =========================================================
    // TRẢ LẠI
    // =========================================================

    protected virtual void Apply(SaveData data)
    {
        PlayerCtrl player = PlayerCtrl.Instance;
        if (player == null) return;

        player.PlayerWallet.SetMoney(data.Money);
        if (GameClock.Instance != null && data.ClockMinutes >= 0f) GameClock.Instance.SetTotalMinutes(data.ClockMinutes);

        foreach (ItemSave item in data.Items)
        {
            if (Enum.TryParse(item.Type, out ItemType type))
                player.PlayerInventory.SetAmount(type, item.Amount);
        }

        if (FarmingPlantManager.Instance != null)
        {
            foreach (PlotSave plot in data.Plots)
            {
                if (!Enum.TryParse(plot.Crop, out CropType crop)) continue;

                FarmingPlantManager.Instance.RestorePlot(
                    new Vector3Int(plot.X, plot.Y, 0),
                    (PlotState)plot.State,
                    crop,
                    (GrowthStage)plot.Stage,
                    plot.Timer
                );
            }
        }

        if (!data.HasPosition) return;

        player.transform.position = new Vector3(data.X, data.Y, 0f);
        FindObjectOfType<CameraFollower>()?.Snap();
    }
}
