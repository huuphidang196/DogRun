using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

public class PlayerInventory : PlayerCtrlAbstract
{
    [SerializeField] protected List<ItemData> items;
    public List<ItemData> Items => this.items;

    /// <summary>Đặt thẳng số lượng khi nạp game đã lưu, không báo sự kiện (không hiện bảng Câu được...).</summary>
    public virtual void SetAmount(ItemType type, int amount)
    {
        ItemData item = this.GetItemDateByType(type);
        if (item != null) item.Amount = Mathf.Max(0, amount);
    }
    public ItemData GetItemDateByType(ItemType type) => items.Find(x => x.ItemDefinitionSO.ItemType == type);

    public event System.Action<ItemType, int> OnItemAmountChanged;

    protected override void OnEnable()
    {
        base.OnEnable();
        if (this.PlayerCtrl.PlayerModel != null)
            this.PlayerCtrl.PlayerModel.OnThrowAnimationEnd += this.OnThrowAnimationJustFinished;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (this.PlayerCtrl.PlayerModel != null)
            this.PlayerCtrl.PlayerModel.OnThrowAnimationEnd -= this.OnThrowAnimationJustFinished;
    }

    protected virtual void OnThrowAnimationJustFinished()
    {
        this.RemoveItem(PlayerWeaponSpawner.Instance.CurrentThrowItem);
    }

    protected override void LoadComponents()
    {
        base.LoadComponents();

        this.LoadAllItem();
        this.CheckDuplicateItemType();
    }
    protected virtual void LoadAllItem()
    {
        if (this.items.Count > 0) return;

        items.Clear();

        ItemDefinition[] definitions =
            Resources.LoadAll<ItemDefinition>("SO/Item");

        foreach (ItemDefinition definition in definitions)
        {
            items.Add(new ItemData(definition));
        }
    }

    /// <summary>
    /// Hai SO trùng ItemType thì SO đứng sau không bao giờ được tìm thấy → báo lỗi ngay khi vào game.
    /// </summary>
    protected virtual void CheckDuplicateItemType()
    {
        Dictionary<ItemType, ItemDefinition> checkedItems = new Dictionary<ItemType, ItemDefinition>();

        foreach (ItemData item in this.items)
        {
            if (item == null || item.ItemDefinitionSO == null) continue;

            ItemDefinition definition = item.ItemDefinitionSO;

            if (checkedItems.TryGetValue(definition.ItemType, out ItemDefinition existed))
            {
                Debug.LogError($"Trùng ItemType '{definition.ItemType}': '{existed.name}' và '{definition.name}'.", definition);
                continue;
            }

            checkedItems.Add(definition.ItemType, definition);
        }
    }

    //------------------------------------
    // Add
    //------------------------------------

    /// <returns>true nếu đã cộng được vật phẩm vào kho.</returns>
    public bool AddItem(ItemType type, int amount = 1)
    {
        ItemData item = items.Find(x =>
            x.ItemDefinitionSO.ItemType == type);

        if (item == null)
        {
            Debug.LogError($"Không cộng được '{type}': kho chưa có ItemDefinition nào mang ItemType này.", this);
            return false;
        }

        item.Amount += amount;

        OnItemAmountChanged?.Invoke(type, amount);

        return true;
    }

    //------------------------------------
    // Remove
    //------------------------------------

    public bool RemoveItem(ItemType type, int amount = 1)
    {
        ItemData item = items.Find(x =>
            x.ItemDefinitionSO.ItemType == type);

        if (item == null)
            return false;

        if (item.Amount < amount)
            return false;

        item.Amount -= amount;

        OnItemAmountChanged?.Invoke(type, -1 * amount);

        return true;
    }

    //------------------------------------
    // Count
    //------------------------------------

    public int GetAmount(ItemType itemType)
    {
        ItemData item =
            items.Find(x => x.ItemDefinitionSO.ItemType == itemType);

        if (item == null)
            return 0;

        return item.Amount;
    }

    //------------------------------------
    // Has
    //------------------------------------

    public bool HasItem(ItemType itemType)
    {
        return GetAmount(itemType) > 0;
    }

    public virtual bool HasItemThrowable()
    {
        return items.Exists(item => item.ItemDefinitionSO.Throwable && item.Amount > 0);
    }

    public virtual bool HasPlantableItem()
    {
        foreach (ItemData item in items)
        {
            if (item == null || item.Amount <= 0)
                continue;

            if (item.ItemDefinitionSO.Throwable)
                continue;

            switch (item.ItemDefinitionSO.ItemType)
            {
                case ItemType.RiceSeeds:
                case ItemType.CabbageSeeds:
                case ItemType.PumpkinSeeds:
                    return true;
            }
        }

        return false;
    }
}

[System.Serializable]
public class ItemData
{
    public ItemDefinition ItemDefinitionSO;

    public int Amount;

    public ItemData(ItemDefinition definition)
    {
        ItemDefinitionSO = definition;
        Amount = 0;
    }
    public ItemData(ItemDefinition definition, int count)
    {
        ItemDefinitionSO = definition;
        Amount = count;
    }
}

[System.Serializable]
public enum ItemType
{
    None,
    Slipper,
    Banana,
    Fish,

    RiceSeeds,
    CabbageSeeds,
    PumpkinSeeds,

    HarvestedRice,
    HarvestedCabbage,
    HarvestedPumpkin,

    SuperFishingBait, ///Mồi câu siêu đỉnh
    AdvancedFishingRod, //Cần câu siêu cấp
    WaterBottle,  //Bình tưới nước

    // Bản mới: thêm ở cuối để số thứ tự của các món cũ không đổi
    BigFish,        // cá to
    Bone,           // khúc xương: chó dừng lại gặm
    RattleDrum      // trống bỏi: dụ chó sang hướng khác
}