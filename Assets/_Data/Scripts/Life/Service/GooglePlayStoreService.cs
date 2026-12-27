using System;
using System.Collections.Generic;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Security;

/// <summary>
/// Mua hàng thật trên CH Play bằng Unity In-App Purchasing 5.
/// Thứ tự: nghe sự kiện, kết nối, hỏi giá các món, hỏi các món đã mua. Trả tiền xong thì kiểm biên nhận,
/// trao đồ rồi mới xác nhận với CH Play (không xác nhận trong 3 ngày thì CH Play tự hoàn tiền).
/// </summary>
public class GooglePlayStoreService : IStoreServiceAdapter
{
    private const string SEASON_ID = "season_pass";

    private readonly IapConfigSO _Config;
    private StoreController _Store;
    private CrossPlatformValidator _Validator;
    private List<ShopItemSO> _Items;
    private Action _OnPricesChanged;
    private Action<string> _OnBought;
    private Action<string> _OnFailed;
    private Action<int> _OnRestored;
    private string _Buying;

    public GooglePlayStoreService(IapConfigSO config) => this._Config = config;

    public bool IsReady { get; private set; }

    public async void Init(List<ShopItemSO> items, Action onPricesChanged)
    {
        this._Items = items;
        this._OnPricesChanged = onPricesChanged;
        this.CreateValidator();

        try
        {
            // Chỉ để Unity thống kê doanh thu, không được cũng vẫn mua bán bình thường
            await UnityServices.InitializeAsync();
        }
        catch (Exception error)
        {
            Debug.Log("Mua hàng: bỏ qua Unity Services. " + error.Message);
        }

        try
        {
            this._Store = UnityIAPServices.StoreController();
            this._Store.OnProductsFetched += this.HandleProducts;
            this._Store.OnProductsFetchFailed += failed => Debug.LogWarning("Mua hàng: CH Play không trả về món nào. " + failed.FailureReason);
            this._Store.OnPurchasesFetched += this.HandlePurchases;
            this._Store.OnPurchasesFetchFailed += failed => Debug.LogWarning("Mua hàng: chưa hỏi được các món đã mua.");
            this._Store.OnPurchasePending += this.HandlePending;
            this._Store.OnPurchaseConfirmed += order => Debug.Log("Mua hàng: CH Play đã ghi nhận đơn " + order.Info.TransactionID);
            this._Store.OnPurchaseFailed += this.HandleFailed;
            this._Store.OnPurchaseDeferred += order => this.Fail("iap.wait");
            this._Store.OnStoreDisconnected += failure => { this.IsReady = false; Debug.Log("Mua hàng: mất kết nối. " + failure.message); };

            await this._Store.Connect();

            List<ProductDefinition> products = new List<ProductDefinition>();
            foreach (ShopItemSO item in items)
                products.Add(new ProductDefinition(item.ProductId, item.Id == SEASON_ID ? ProductType.Consumable : ProductType.NonConsumable));

            this._Store.FetchProducts(products);
        }
        catch (Exception error)
        {
            Debug.LogWarning("Mua hàng: không mở được CH Play. " + error.Message);
        }
    }

    // Khoá công khai dán trong IapConfig. Sai khoá thì báo lỗi và coi như không kiểm tra được, không trao đồ.
    // Bộ kiểm biên nhận chỉ có trên điện thoại, trong Unity thì chỉ xem khoá có đúng dạng không
    private void CreateValidator()
    {
        if (string.IsNullOrWhiteSpace(this._Config.GooglePlayKey)) return;

        if (!this._Config.IsKeyFormatRight)
        {
            Debug.LogError("Mua hàng: khoá CH Play trong IapConfig không đúng dạng. Chép lại cả chuỗi ở mục Cấp phép trong Play Console.");
            return;
        }

        if (Application.isEditor) return;

        try
        {
            this._Validator = new CrossPlatformValidator(Convert.FromBase64String(this._Config.GooglePlayKey.Trim()), Application.identifier);
        }
        catch (Exception error)
        {
            Debug.LogError("Mua hàng: không dùng được khoá CH Play trong IapConfig. " + error.Message);
        }
    }

    private void HandleProducts(List<Product> products)
    {
        this.IsReady = products.Count > 0;
        this._OnPricesChanged?.Invoke();
        this._Store.FetchPurchases();
    }

    public string GetPrice(string productId)
    {
        if (this._Store == null || !this.IsReady || string.IsNullOrEmpty(productId)) return null;
        Product product = this._Store.GetProductById(productId);
        return product != null && product.metadata != null ? product.metadata.localizedPriceString : null;
    }

    // =========================================================
    // MUA
    // =========================================================

    public void Buy(ShopItemSO item, Action<string> onBought, Action<string> onFailed)
    {
        Product product = this._Store.GetProductById(item.ProductId);

        if (product == null || !product.availableToPurchase)
        {
            onFailed?.Invoke("iap.none");
            return;
        }

        this._Buying = item.ProductId;
        this._OnBought = onBought;
        this._OnFailed = onFailed;
        this._Store.PurchaseProduct(product);
    }

    private void HandlePending(PendingOrder order)
    {
        if (!this.IsValid(order))
        {
            Debug.LogWarning("Mua hàng: biên nhận không hợp lệ, không trao đồ.");
            this.Fail("iap.invalid");
            return;
        }

        foreach (CartItem item in order.CartOrdered.Items())
        {
            string productId = item.Product.definition.id;

            if (productId == this._Buying)
            {
                Action<string> bought = this._OnBought;
                this.ClearBuying();
                bought?.Invoke(productId);
            }
            else IapManager.Grant(productId);       // trả tiền xong mà game tắt giữa chừng: lần sau vào thì trao nốt
        }

        this._Store.ConfirmPurchase(order);
    }

    private void HandleFailed(FailedOrder order)
    {
        // Món này đã mua từ trước mà máy chưa biết: hỏi lại để trao
        if (order.FailureReason == PurchaseFailureReason.DuplicateTransaction || order.FailureReason == PurchaseFailureReason.ExistingPurchasePending) this._Store.FetchPurchases();

        Debug.Log("Mua hàng: " + order.FailureReason + " " + order.Details);
        this.Fail(order.FailureReason == PurchaseFailureReason.UserCancelled ? "iap.cancel" : "iap.fail");
    }

    private void Fail(string messageKey)
    {
        Action<string> failed = this._OnFailed;
        this.ClearBuying();
        failed?.Invoke(messageKey);
    }

    private void ClearBuying()
    {
        this._Buying = null;
        this._OnBought = null;
        this._OnFailed = null;
    }

    private bool IsValid(Order order)
    {
        if (string.IsNullOrWhiteSpace(this._Config.GooglePlayKey) || Application.isEditor) return true;
        if (this._Validator == null) return false;

        try
        {
            this._Validator.Validate(order.Info.Receipt);
            return true;
        }
        catch (IAPSecurityException error)
        {
            Debug.LogWarning("Mua hàng: biên nhận sai hoặc khoá trong IapConfig không phải của ứng dụng này. " + error.GetType().Name);
            return false;
        }
        catch (Exception error)
        {
            Debug.LogWarning("Mua hàng: không đọc được biên nhận. " + error.Message);
            return false;
        }
    }

    // =========================================================
    // ĐÃ MUA TỪ TRƯỚC (cài lại game, đổi máy)
    // =========================================================

    private void HandlePurchases(Orders orders)
    {
        int count = 0;

        foreach (ConfirmedOrder order in orders.ConfirmedOrders)
        {
            if (!this.IsValid(order)) continue;

            foreach (CartItem item in order.CartOrdered.Items())
            {
                ShopItemSO shop = ShopService.FindProduct(item.Product.definition.id);
                if (shop == null || shop.Id == SEASON_ID) continue;

                count++;
                if (!PurchaseStore.Has(shop.Id)) IapManager.Grant(shop.ProductId);
            }
        }

        this._OnRestored?.Invoke(count);
        this._OnRestored = null;
    }

    public void Restore(Action<int> onDone)
    {
        this._OnRestored = onDone;
        this._Store.FetchPurchases();
    }
}
