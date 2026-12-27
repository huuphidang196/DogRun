using TMPro;
using UnityEngine;

/// <summary>
/// Nút bình tưới trong khu ruộng: hiện số bình đang có, bấm để tưới ô vừa gieo hạt.
/// Ẩn / hiện do UIBottomPlantManager quản lý, việc trừ nước do PlayerPlantActionManager xử lý.
/// </summary>
public class UIWaterButton : ButtonUIStandard
{
    [SerializeField] protected TMP_Text _TextCount;
    [SerializeField] protected CanvasGroup _Group;
    [SerializeField, Range(0f, 1f)] protected float _EmptyAlpha = .6f;

    private int _Shown = -1;

    protected virtual void Update()
    {
        if (PlayerCtrl.Instance == null || PlayerCtrl.Instance.PlayerInventory == null) return;

        int amount = PlayerCtrl.Instance.PlayerInventory.GetAmount(ItemType.WaterBottle);

        if (amount == this._Shown) return;

        this._Shown = amount;

        if (this._TextCount != null) this._TextCount.text = "x" + amount;
        if (this._Group != null) this._Group.alpha = amount > 0 ? 1f : this._EmptyAlpha;
    }

    protected override void OnClick()
    {
        FarmingPlantManager farm = FarmingPlantManager.Instance;

        if (farm == null) return;

        // Chưa đứng cạnh ô nào cần tưới
        if (farm.CurrentPlotData == null || farm.CurrentPlotData.State != PlotState.Plowed)
        {
            UIToast.ShowKey(this._Shown > 0 ? "farm.watertip" : "farm.nowater");
            return;
        }

        farm.GroundPlant.ChangePlotStateByUserAction();
    }
}
