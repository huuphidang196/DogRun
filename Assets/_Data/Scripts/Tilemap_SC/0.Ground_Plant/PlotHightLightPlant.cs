using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Chỉ vẽ viền quanh thửa đang chọn.
/// Thao tác cuốc / tưới / thu hoạch nhận từ PlantActionButton trên Canvas, không đọc cú chạm ở đây
/// để tránh đụng với joystick.
/// </summary>
public class PlotHightLightPlant : FarmingPlantAbstract
{
    [SerializeField] protected PlotHighLightCountFly _PlotHighLightCountFly;

    [SerializeField] protected Transform _Frame_UI;
    [SerializeField] protected Transform _BG_HightLight;
    protected override void LoadComponents()
    {
        base.LoadComponents();

        this.LoadPlotHighLightCountFly();
        this.LoadFrameAndBackGround();
    }
    protected virtual void LoadFrameAndBackGround()
    {
        if (this._Frame_UI == null) this._Frame_UI = transform.Find("Frame_UI");

        if (this._BG_HightLight == null) this._BG_HightLight = transform.Find("BG_HightLight");
    }
    protected virtual void LoadPlotHighLightCountFly()
    {
        if (this._PlotHighLightCountFly != null) return;

        this._PlotHighLightCountFly = GetComponentInChildren<PlotHighLightCountFly>();
     }

    private void Update()
    {
        this.UpdatePositionHightLight();
        this.UpdateActiveHightLight();
    }

    /// <summary>
    /// Có viền nghĩa là thửa đang có việc để làm, cùng điều kiện với nút hành động.
    /// Chỉ ẩn viền và nền, không tắt cả object: hình bay (HightLight_Count_Fly) là con của nó và sẽ mất theo.
    /// </summary>
    protected virtual void UpdateActiveHightLight()
    {
        if (this._Frame_UI == null || this._BG_HightLight == null) return;

        bool isShow = this._FarmingPlantManager.AllowChangeState;

        if (this._Frame_UI.gameObject.activeSelf != isShow) this._Frame_UI.gameObject.SetActive(isShow);

        if (this._BG_HightLight.gameObject.activeSelf != isShow) this._BG_HightLight.gameObject.SetActive(isShow);
    }

    protected virtual void UpdatePositionHightLight()
    {
        //Change pos
        // Không còn ô đất nào được chọn (FarmingPlantManager sẽ tắt highlight)
        if (this._FarmingPlantManager.CurrentPlotData == null) return;

        this.transform.position = this._FarmingPlantManager.CurrentPlotData.Origin;
    }
}
