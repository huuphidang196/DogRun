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

    [Header("Bản mới: đúng loài cá vừa câu (để trống thì giữ hình cũ)")]
    [SerializeField] protected UnityEngine.UI.Image _ImageFish;
    [SerializeField] protected TMPro.TMP_Text _TextFishName;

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
        LakeFishingManager.OnCaught += this.HandleCaught;
    }

    private void UnsubscribeInventoryEvent()
    {
        if (PlayerCtrl.Instance == null) return;

        if (PlayerCtrl.Instance.PlayerInventory == null) return;

        LakeFishingManager.OnCaught -= this.HandleCaught;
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

        // Bản mới hiện bảng theo loài cá, không theo số cá trong túi (thưởng, quà cũng cộng cá)
        if (AreaManager.Instance != null && AreaManager.Instance.LakeFishingManager != null && AreaManager.Instance.LakeFishingManager.IsGame) return;

        RefreshCount(amountChanged);
    }

    private void HandleCaught(FishSO fish, int amount)
    {
        if (this._ImageFish != null) this._ImageFish.sprite = fish.Icon;
        if (this._TextFishName != null) this._TextFishName.text = LanguageManager.Get(fish.NameKey);
        this.RefreshCount(amount);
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
