using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UIBottomThrowManager : StandMonoBehaviour
{
    [SerializeField] protected UITypeItemButtonThrowParent _UITypeItemButtonThrowParent;
    public UITypeItemButtonThrowParent UITypeItemButtonThrowParent => _UITypeItemButtonThrowParent;

    [SerializeField] protected ThrowButtonUIActiveParent _ThrowButtonUIActiveParent;
    public ThrowButtonUIActiveParent ThrowButtonUIActiveParent => _ThrowButtonUIActiveParent;

    [SerializeField] protected ButtonSwapManager _ButtonSwapManager;

    [Tooltip("Bật cho màn ngang: đứng ở chỗ câu cá thì nút Câu cá thế chỗ nút ném")]
    [SerializeField] protected bool _HideInFishingArea = false;

    protected override void LoadComponents()
    {
        base.LoadComponents();

        this.LoadUITypeItemButtonThrowParent();
        this.LoadThrowButtonUIActiveParent();
        this.LoadButtonSwapManager();
    }

    protected virtual void LoadButtonSwapManager()
    {
        if (this._ButtonSwapManager != null) return;

        this._ButtonSwapManager = GetComponentInChildren<ButtonSwapManager>(true);
    }

    protected virtual void FixedUpdate()
    {
        this.UpdateActiveThrowUI();
    }

    /// <summary>
    /// Trong khu farm chó không vào được nên ẩn nút ném và nút đổi vũ khí, ra khỏi farm mới hiện lại.
    /// Ngược với UIBottomPlantManager.
    /// </summary>
    protected virtual void UpdateActiveThrowUI()
    {
        if (FarmingPlantManager.Instance == null || PlayerCtrl.Instance == null) return;

        bool isShow = !FarmingPlantManager.Instance.CheckPlayerInPlot() && !this.IsHiddenByFishing();

        this.SetActiveUI(this._ThrowButtonUIActiveParent, isShow);
        this.SetActiveUI(this._ButtonSwapManager, isShow);
    }

    protected virtual bool IsHiddenByFishing()
    {
        return this._HideInFishingArea &&
               AreaManager.Instance != null &&
               AreaManager.Instance.LakeFishingManager.CheckPlayerInPlotFishingArea();
    }

    protected virtual void SetActiveUI(Component ui, bool isShow)
    {
        if (ui == null || ui.gameObject.activeSelf == isShow) return;

        ui.gameObject.SetActive(isShow);
    }

    protected virtual void LoadThrowButtonUIActiveParent()
    {
        if (this._ThrowButtonUIActiveParent != null) return;

        this._ThrowButtonUIActiveParent = GetComponentInChildren<ThrowButtonUIActiveParent>();
    }

    protected virtual void LoadUITypeItemButtonThrowParent()
    {
        if (this._UITypeItemButtonThrowParent != null) return;

        this._UITypeItemButtonThrowParent = GetComponentInChildren<UITypeItemButtonThrowParent>();
    }

}
