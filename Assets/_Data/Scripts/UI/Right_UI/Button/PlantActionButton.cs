using UnityEngine;

/// <summary>
/// Nút cuốc / tưới / thu hoạch. Chỉ báo "người chơi đã bấm"; việc đổi trạng thái thửa do PlayerPlantActionManager xử lý.
/// Ẩn / hiện và đổi hình do UIBottomPlantManager quản lý.
/// </summary>
public class PlantActionButton : ButtonUIStandard
{
    protected override void OnClick()
    {
        if (FarmingPlantManager.Instance == null) return;

        FarmingPlantManager.Instance.GroundPlant.ChangePlotStateByUserAction();
    }
}
