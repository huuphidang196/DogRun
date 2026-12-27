using UnityEngine;

/// <summary>
/// Đổi trạng thái ô đất hiện tại theo thao tác của Player:
/// Empty → Plowed (gieo hạt, tốn 1 hạt) → Growing (bắt đầu lớn) → ... → Harvestable → Empty (thu hoạch).
/// Growing → Harvestable do FarmingPlantManager tự cập nhật theo thời gian.
/// </summary>
public class PlayerPlantActionManager : PlayerActionManagerAbstract, IPlayerAction
{
    [Tooltip("Bật: mỗi lần tưới tốn 1 Bình tưới nước (mua ở cửa hàng). Tắt: tưới miễn phí như cũ")]
    [SerializeField] protected bool _NeedWater = false;

    public PlayerActionType PlayerActionType => PlayerActionType.Plant;

    public bool CanExecute()
    {
        FarmingPlantManager farm = FarmingPlantManager.Instance;

        // Phải đứng gần một ô đất và ô đó đang cho phép đổi trạng thái
        return farm != null &&
               farm.CurrentPlotData != null &&
               farm.AllowChangeState;
    }

    public void Execute()
    {
        FarmingPlantManager farm = FarmingPlantManager.Instance;

        if (farm == null) return;

        PlotData plot = farm.CurrentPlotData;

        if (plot == null) return;

        switch (plot.State)
        {
            case PlotState.Empty:
                this.PlowAndSeed(farm, plot);
                break;

            case PlotState.Plowed:
                this.StartGrowing(farm, plot);
                break;

            case PlotState.Harvestable:
                this.Harvest(farm, plot);
                break;

            // Growing: chờ cây lớn, FarmingPlantManager tự chuyển sang Harvestable
            default:
                break;
        }
    }

    // =========================================================
    // EMPTY → PLOWED
    // =========================================================

    /// <summary>
    /// Gieo hạt đang chọn. Chỉ đổi trạng thái khi có hạt hợp lệ và trừ được 1 hạt.
    /// </summary>
    protected virtual void PlowAndSeed(FarmingPlantManager farm, PlotData plot)
    {
        ItemType seedType = GameDataManager.Instance.CropPlantUsing;

        CropDefinitionSO crop = this.GetCropBySeed(farm, seedType);

        // Không có hạt hợp lệ đang chọn → giữ nguyên ô đất
        if (crop == null) return;

        // Không trừ được hạt (hết hạt) → giữ nguyên ô đất, không trồng miễn phí
        if (!this._PlayerActionManager.PlayerCtrl.PlayerInventory.RemoveItem(seedType))
            return;

        plot.CropSO = crop;
        plot.State = PlotState.Plowed;
        plot.GrowthStage = GrowthStage.Seed;
        plot.GrowTimer = 0f;

        farm.GroundPlant.Plant(plot.Origin, plot.CropSO, plot.GrowthStage);
    }

    // =========================================================
    // PLOWED → GROWING
    // =========================================================

    protected virtual void StartGrowing(FarmingPlantManager farm, PlotData plot)
    {
        // Ô không có cây (dữ liệu hỏng) → trả về đất trống, tránh kẹt vĩnh viễn ở Growing
        if (plot.CropSO == null)
        {
            this.ResetPlot(farm, plot);
            return;
        }

        // Hết nước → giữ nguyên ô đã gieo, nhắc người chơi đi mua
        if (this._NeedWater && !this._PlayerActionManager.PlayerCtrl.PlayerInventory.RemoveItem(ItemType.WaterBottle))
        {
            UIToast.ShowKey("farm.nowater");
            return;
        }

        plot.State = PlotState.Growing;
        plot.GrowthStage = GrowthStage.Seed;
        plot.GrowTimer = 0f;

        farm.GroundPlant.Plant(plot.Origin, plot.CropSO, plot.GrowthStage);
    }

    // =========================================================
    // HARVESTABLE → EMPTY
    // =========================================================

    protected virtual void Harvest(FarmingPlantManager farm, PlotData plot)
    {
        if (plot.CropSO != null)
        {
            ItemType harvestedType = this.GetHarvestedItem(plot.CropSO.CropType);

            bool isAdded = this._PlayerActionManager.PlayerCtrl.PlayerInventory.AddItem(
                harvestedType,
                plot.CropSO.HarvestAmount
            );

            // Chưa cộng được nông sản vào kho → giữ nguyên cây, không để mất trắng
            if (!isAdded) return;
        }

        // Thu hoạch xong: xoá cây trên Tilemap và dữ liệu ô đất
        this.ResetPlot(farm, plot);
    }

    // =========================================================
    // HELPERS
    // =========================================================

    protected virtual void ResetPlot(FarmingPlantManager farm, PlotData plot)
    {
        farm.GroundPlant.ClearPlot(plot.Origin);

        plot.State = PlotState.Empty;
        plot.CropSO = null;
        plot.GrowthStage = GrowthStage.Seed;
        plot.GrowTimer = 0f;
    }

    protected virtual CropDefinitionSO GetCropBySeed(FarmingPlantManager farm, ItemType seedType)
    {
        switch (seedType)
        {
            case ItemType.RiceSeeds:
                return farm.CropSO_Needed(CropType.Rice);

            case ItemType.PumpkinSeeds:
                return farm.CropSO_Needed(CropType.Pumpkin);

            case ItemType.CabbageSeeds:
                return farm.CropSO_Needed(CropType.Cabbage);

            default:
                return null;
        }
    }

    protected virtual ItemType GetHarvestedItem(CropType cropType)
    {
        switch (cropType)
        {
            case CropType.Rice:
                return ItemType.HarvestedRice;

            case CropType.Pumpkin:
                return ItemType.HarvestedPumpkin;

            case CropType.Cabbage:
                return ItemType.HarvestedCabbage;

            default:
                return ItemType.None;
        }
    }
}
