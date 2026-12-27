using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UITypeItemButtonThrowParent : UITypeItemButtonParent
{
    [SerializeField] protected UIBottomThrowManager _UIBottomThrowManager;
    [SerializeField] protected List<Sprite> _Sprites_Throw_Item;
    [SerializeField] protected ButtonSelectItemManager _Fish_ItemSelected_Manager;

    protected override void LoadComponents()
    {
        base.LoadComponents();

        this.LoadUIBottomThrowManager();
        this.LoadButtonSelectFishingManager();
    }

    protected virtual void LoadButtonSelectFishingManager()
    {
        if (this._Fish_ItemSelected_Manager != null) return;

        this._Fish_ItemSelected_Manager = GetComponentInParent<ButtonSelectItemManager>();
    }

    protected virtual void LoadUIBottomThrowManager()
    {
        if (this._UIBottomThrowManager != null) return;

        this._UIBottomThrowManager = GetComponentInParent<UIBottomThrowManager>();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        Life.OnChanged += this.RefreshSkin;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        Life.OnChanged -= this.RefreshSkin;
    }

    private Sprite _ShownSkin;

    // Vừa đổi kiểu dép trong cửa hàng
    protected virtual void RefreshSkin()
    {
        if (this._ShownSkin == SlipperSkin.Current || PlayerWeaponSpawner.Instance == null) return;

        this._ShownSkin = SlipperSkin.Current;
        if (this._CurrentSelected == ItemType.Slipper) this.SelectItem(ItemType.Slipper);
    }

    // 👉 Được gọi từ UnityEvent OnClick của mỗi button trong Inspector
    public override void SelectItem(ItemType type)
    {
        if (type == ItemType.Fish) return;

        //Không cần check nữa vì nếu muốn swap thì đã check trước, đề phòng trường hợp update count item selected không được chọn
       // if (!PlayerCtrl.Instance.PlayerInventory.HasItem(type)) return; 

        this._CurrentSelected = type;

        // 1. Báo cho Spawner biết loại item đang chọn
        PlayerWeaponSpawner.Instance.SelectThrowItem(type);

        //Notify for Button Throw changeRep
        this._UIBottomThrowManager.ThrowButtonUIActiveParent.ChangeItemToThrow(type, this.GetItemSpriteByType(type));

        base.SelectItem(type);
    }
    public virtual Sprite GetItemSpriteByType(ItemType type)
    {
        if (type == ItemType.None || type == ItemType.Fish) return null;

        // Kiểu dép đang dùng thì hiện luôn trên nút ném
        if (type == ItemType.Slipper && SlipperSkin.Current != null) return SlipperSkin.Current;

        int index = System.Array.IndexOf(_Order, type);
        return index >= 0 && index < this._Sprites_Throw_Item.Count ? this._Sprites_Throw_Item[index] : this._Sprites_Throw_Item[1];
    }

    // Thứ tự đổi món. Scene cũ chỉ có hai hình (dép, chuối) thì chỉ đổi qua lại hai món đó
    private static readonly ItemType[] _Order = { ItemType.Slipper, ItemType.Banana, ItemType.Bone, ItemType.RattleDrum };

    /// <summary>Món kế tiếp còn trong túi. Không còn món nào khác thì trả về món kia trong cặp dép, chuối.</summary>
    public virtual ItemType GetNextItem(ItemType current)
    {
        ItemType fallback = current == ItemType.Slipper ? ItemType.Banana : ItemType.Slipper;
        if (PlayerCtrl.Instance == null) return fallback;

        int count = Mathf.Min(_Order.Length, this._Sprites_Throw_Item.Count);
        int from = Mathf.Max(0, System.Array.IndexOf(_Order, current));

        for (int i = 1; i < count; i++)
        {
            ItemType next = _Order[(from + i) % count];
            if (PlayerCtrl.Instance.PlayerInventory.HasItem(next)) return next;
        }

        return fallback;
    }

   
}
