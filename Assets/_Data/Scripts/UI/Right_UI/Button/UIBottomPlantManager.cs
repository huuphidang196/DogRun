using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UIBottomPlantManager : StandMonoBehaviour
{
    [SerializeField] protected Transform _Scroll_UI_Plant;
    [SerializeField] protected bool isPlantable = true;

    [Header("Plant Action Button")]
    [SerializeField] protected Transform _Plant_Action_ButtonParent;
    [SerializeField] protected Image _Image_Rep_Action;

    [SerializeField] protected Sprite _Sprite_Hoe;         // Empty
    [SerializeField] protected Sprite _Sprite_WateringCan; // Plowed
    [SerializeField] protected Sprite _Sprite_Sickle;      // Harvestable

    [Header("Landscape (để trống nếu không dùng)")]
    [SerializeField] protected Transform _Water_Button;    // nút bình tưới, chỉ hiện trong khu ruộng

    protected override void LoadComponents()
    {
        base.LoadComponents();

        this.LoadScrollUIPlant();
        this.LoadPlantActionButton();
    }

    protected virtual void LoadScrollUIPlant()
    {
        if (this._Scroll_UI_Plant != null) return;

        this._Scroll_UI_Plant = transform.Find("Scroll_UI_Plant");
    }

    protected virtual void LoadPlantActionButton()
    {
        if (this._Plant_Action_ButtonParent == null)
            this._Plant_Action_ButtonParent = transform.Find("Plant_Action_ButtonParent");

        if (this._Image_Rep_Action != null || this._Plant_Action_ButtonParent == null) return;

        this._Image_Rep_Action = this._Plant_Action_ButtonParent.Find("Sprite_Rep_Action").GetComponent<Image>();
    }

    protected virtual void FixedUpdate()
    {
        this.UpdateScrollUIPlant();
        this.UpdatePlantActionButton();
        this.UpdateWaterButton();
    }

    protected virtual void UpdateWaterButton()
    {
        if (this._Water_Button == null) return;

        bool isShow = FarmingPlantManager.Instance.CheckPlayerInPlot();

        if (this._Water_Button.gameObject.activeSelf == isShow) return;

        this._Water_Button.gameObject.SetActive(isShow);
    }

    protected virtual void UpdateScrollUIPlant()
    {
        this.isPlantable = FarmingPlantManager.Instance.CheckPlayerInPlot() && PlayerCtrl.Instance.PlayerInventory.HasPlantableItem();

        if (this._Scroll_UI_Plant.gameObject.activeInHierarchy == this.isPlantable) return;

        this._Scroll_UI_Plant.gameObject.SetActive(this.isPlantable);
    }

    /// <summary>
    /// Nút chỉ hiện khi thửa đang chọn cho phép thao tác, hình trên nút theo trạng thái của thửa đó.
    /// </summary>
    protected virtual void UpdatePlantActionButton()
    {
        // Scene chưa gắn nút
        if (this._Plant_Action_ButtonParent == null || this._Image_Rep_Action == null) return;

        Sprite sprite = this.GetSpriteActionCurrentPlot();

        if (sprite != null) this._Image_Rep_Action.sprite = sprite;

        bool isShow = sprite != null;

        if (this._Plant_Action_ButtonParent.gameObject.activeSelf == isShow) return;

        this._Plant_Action_ButtonParent.gameObject.SetActive(isShow);
    }

    protected virtual Sprite GetSpriteActionCurrentPlot()
    {
        FarmingPlantManager farm = FarmingPlantManager.Instance;

        if (farm == null || farm.CurrentPlotData == null || !farm.AllowChangeState) return null;

        switch (farm.CurrentPlotData.State)
        {
            case PlotState.Empty:
                return this._Sprite_Hoe;

            case PlotState.Plowed:
                return this._Sprite_WateringCan;

            case PlotState.Harvestable:
                return this._Sprite_Sickle;

            // Growing: chờ cây lớn, không có gì để bấm
            default:
                return null;
        }
    }
}
