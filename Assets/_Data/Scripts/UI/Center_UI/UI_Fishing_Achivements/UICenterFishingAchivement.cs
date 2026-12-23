using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UICenterFishingAchivement : StandMonoBehaviour
{
    [Header("References")]
    [SerializeField] private TextShowCountFishAchivement _txt_fishCountText;

    [Header("Settings")]
    [SerializeField] private ItemType itemType = ItemType.Fish;

    [SerializeField] protected float _TimeDelayDisablePanel = 3f;

    [SerializeField] protected UIFishingAchievementFx _Fx;     // hiệu ứng hiện / tắt bảng, không có thì bật tắt thẳng như cũ

    public static event Action OnPanelClosed;                   // bảng "Câu được" đã tắt hẳn: LakeFishingManager cho nhân vật ngồi câu lại

    protected override void ResetValue()
    {
        base.ResetValue();

        this.RefreshStatePanel(false);                           // lúc mới bật: ẩn ngay, không chạy hiệu ứng tắt
    }

    protected override void Start()
    {
        base.Start();
        LoadInventory();
    }
    protected override void OnDisable()
    {
        base.OnDisable();
        UnsubscribeInventoryEvent();
    }

    private void LoadInventory()
    {
        if (PlayerCtrl.Instance == null) return;

        if (PlayerCtrl.Instance.PlayerInventory == null) return;

        PlayerCtrl.Instance.PlayerInventory.OnItemAmountChanged += HandleItemAmountChanged;
    }

    private void UnsubscribeInventoryEvent()
    {
        if (PlayerCtrl.Instance == null) return;

        if (PlayerCtrl.Instance.PlayerInventory == null) return;

        PlayerCtrl.Instance.PlayerInventory.OnItemAmountChanged -= HandleItemAmountChanged;
    }

    protected override void LoadComponents()
    {
        base.LoadComponents();

        this.LoadTextShowCountFishAchivement();

        if (this._Fx == null) this._Fx = GetComponent<UIFishingAchievementFx>();
    }

    protected virtual void LoadTextShowCountFishAchivement()
    {
        this.RefreshStatePanel(true);

        if (this._txt_fishCountText != null) return;

        this._txt_fishCountText = GetComponentInChildren<TextShowCountFishAchivement>();


    }

    private void HandleItemAmountChanged(ItemType type, int amountChanged)
    {
        if (type != itemType) return;

        RefreshCount(amountChanged);
    }

    private void RefreshCount(int amountChanged)
    {
        if (PlayerCtrl.Instance == null) return;

        if (PlayerCtrl.Instance.PlayerInventory == null) return;

        // chỉ khi câu được thêm cá; bán cá ở chợ (số âm) không hiện bảng "Câu được"
        if (amountChanged <= 0) return;

        this._txt_fishCountText.SetText("x " + amountChanged.ToString());

        this.RefreshStatePanel(true);

        if (this._Fx != null) this._Fx.Play(amountChanged);

        // câu liên tiếp: hẹn giờ tắt tính lại từ lần mới nhất, không để lần cũ tắt bảng giữa chừng
        CancelInvoke(nameof(this.ScheduleDisablePanel));
        Invoke(nameof(this.ScheduleDisablePanel), this._TimeDelayDisablePanel);
    }

    protected virtual void RefreshStatePanel(bool active)
    {
        foreach (Transform item in this.transform)
        {
            item.gameObject.SetActive(active);
        }
    }
    private void ScheduleDisablePanel()
    {
        if (this._Fx != null) this._Fx.Hide(this.ClosePanel);
        else this.ClosePanel();
    }

    private void ClosePanel()
    {
        this.RefreshStatePanel(false);
        OnPanelClosed?.Invoke();
    }
}
