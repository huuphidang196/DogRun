using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bộ hình vật phẩm dùng riêng cho một kiểu giao diện, không đụng tới Icon trong ItemExchangeDataSO mà các scene khác đang dùng.
/// </summary>
[CreateAssetMenu(fileName = "ItemIconSet", menuName = "SO/UI/Item Icon Set")]
public class ItemIconSetSO : ScriptableObject
{
    [Serializable]
    public class ItemIcon
    {
        public ItemType Type;
        public Sprite Icon;
    }

    [SerializeField] private List<ItemIcon> _Icons = new List<ItemIcon>();
    public List<ItemIcon> Icons => this._Icons;

    public Sprite Get(ItemType type, Sprite defaultIcon)
    {
        ItemIcon found = this._Icons.Find(x => x.Type == type);

        return found != null && found.Icon != null ? found.Icon : defaultIcon;
    }
}
