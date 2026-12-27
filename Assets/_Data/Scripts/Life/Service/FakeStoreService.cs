using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Mua thử: không gọi CH Play, không trừ tiền. Hiện bảng hỏi "Mua thử" để bấm đồng ý hoặc thôi.
/// Bản dựng để đưa lên CH Play mà còn ở chế độ thử thì không bán gì cả, tránh phát đồ miễn phí cho mọi người.
/// </summary>
public class FakeStoreService : IStoreServiceAdapter
{
    public bool IsReady => true;

    private static bool IsBlocked => IapManager.Config.IsStoreBuild && !Application.isEditor;

    public void Init(List<ShopItemSO> items, Action onPricesChanged) => Debug.Log("Mua hàng: đang ở chế độ thử, " + items.Count + " món.");

    public string GetPrice(string productId) => null;

    public void Buy(ShopItemSO item, Action<string> onBought, Action<string> onFailed)
    {
        if (IsBlocked)
        {
            onFailed?.Invoke("iap.soon");
            return;
        }

        UITestBuyPanel panel = IapManager.Instance != null ? IapManager.Instance.TestPanel : null;
        if (panel == null)
        {
            onBought?.Invoke(item.ProductId);
            return;
        }

        panel.Show(item, isYes =>
        {
            if (isYes) onBought?.Invoke(item.ProductId);
            else onFailed?.Invoke("iap.cancel");
        });
    }

    // Mua thử thì đồ nằm sẵn trong máy, không có gì để hỏi lại
    public void Restore(Action<int> onDone)
    {
        int count = 0;
        foreach (ShopItemSO item in ShopService.All) if (PurchaseStore.Has(item.Id)) count++;
        onDone?.Invoke(count);
    }
}
