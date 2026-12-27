using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Danh mục cửa hàng và chuyện món nào đã là của người chơi.
/// Mua bằng xu thì lưu trong file game, mua bằng tiền thật thì lưu ở PurchaseStore (chơi mới không mất).
/// </summary>
public static class ShopService
{
    private const string ITEM_PATH = "SO/Shop";

    public static event Action<ShopItemSO> OnBought;

    private static List<ShopItemSO> _All;

    public static List<ShopItemSO> All
    {
        get
        {
            if (_All != null) return _All;

            _All = new List<ShopItemSO>(Resources.LoadAll<ShopItemSO>(ITEM_PATH));
            _All.Sort((a, b) => a.Tab != b.Tab ? a.Tab.CompareTo(b.Tab) : a.Order.CompareTo(b.Order));
            return _All;
        }
    }

    public static ShopItemSO Find(string id) => All.Find(x => x.Id == id);
    public static ShopItemSO FindProduct(string productId) => All.Find(x => !string.IsNullOrEmpty(productId) && x.ProductId == productId);

    public static bool IsOwned(string id)
    {
        if (string.IsNullOrEmpty(id)) return false;
        if (Life.Data.Owned.Contains(id) || PurchaseStore.Has(id)) return true;

        // Món nằm trong một gói đã mua
        foreach (ShopItemSO item in All)
        {
            if (item.Includes == null || Array.IndexOf(item.Includes, id) < 0) continue;
            if (Life.Data.Owned.Contains(item.Id) || PurchaseStore.Has(item.Id)) return true;
        }

        return false;
    }

    public static bool IsOnSale(ShopItemSO item)
    {
        if (item == null) return false;
        if (!string.IsNullOrEmpty(item.RequireId) && !IsOwned(item.RequireId)) return false;
        return string.IsNullOrEmpty(item.Season) || SeasonCalendar.Current == item.Season || IsOwned(item.Id);
    }

    public static bool CanBuyWithCoins(ShopItemSO item) =>
        item != null && item.CoinPrice > 0 && !IsOwned(item.Id) && IsOnSale(item) &&
        PlayerCtrl.Instance != null && PlayerCtrl.Instance.PlayerWallet.HasEnoughMoney(item.CoinPrice);

    public static bool BuyWithCoins(ShopItemSO item)
    {
        if (!CanBuyWithCoins(item) || !PlayerCtrl.Instance.PlayerWallet.SpendMoney(item.CoinPrice)) return false;

        Life.Data.Owned.Add(item.Id);
        Finish(item);
        return true;
    }

    /// <summary>IapManager gọi khi CH Play báo đã trả tiền xong.</summary>
    public static void GrantPurchase(string productId)
    {
        ShopItemSO item = FindProduct(productId);

        if (item == null)
        {
            Debug.LogWarning("ShopService: mã " + productId + " không có trong danh mục.");
            return;
        }

        bool isNew = !IsOwned(item.Id);
        PurchaseStore.Add(item.Id);
        if (isNew) Finish(item);
    }

    private const string ROD_ID = "super_rod";

    /// <summary>Món nào là đồ trong túi (cần câu siêu cấp của Gói câu cá) thì bỏ vào túi. Bấm Chơi mới cũng được trả lại.</summary>
    public static void SyncInventory()
    {
        if (PlayerCtrl.Instance == null || !IsOwned(ROD_ID)) return;

        PlayerInventory inventory = PlayerCtrl.Instance.PlayerInventory;
        if (inventory.GetAmount(ItemType.AdvancedFishingRod) <= 0) inventory.AddItem(ItemType.AdvancedFishingRod, 1);
    }

    private static void Finish(ShopItemSO item)
    {
        SyncInventory();
        Life.Save();
        OnBought?.Invoke(item);
    }

    public static string FormatVnd(int price) => UITextMoney.Format(price) + "đ";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _All = null;
        OnBought = null;
    }
}
