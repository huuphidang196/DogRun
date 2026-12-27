using UnityEngine;

/// <summary>Kiểu dép đang dùng. Dép ném ra và hình trên nút ném đều đổi theo.</summary>
public static class SlipperSkin
{
    /// <summary>Null là dép thường.</summary>
    public static Sprite Current
    {
        get
        {
            string id = Life.Data.Slipper;
            if (string.IsNullOrEmpty(id)) return null;

            ShopItemSO item = ShopService.Find(id);
            return item != null && ShopService.IsOwned(id) ? item.Icon : null;
        }
    }
}
