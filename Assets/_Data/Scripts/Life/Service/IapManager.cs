using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Nơi thật sự nói chuyện với cửa hàng. GooglePlayStoreService là bản thật, FakeStoreService là bản mua thử.</summary>
public interface IStoreServiceAdapter
{
    bool IsReady { get; }
    void Init(List<ShopItemSO> items, Action onPricesChanged);
    string GetPrice(string productId);
    void Buy(ShopItemSO item, Action<string> onBought, Action<string> onFailed);
    void Restore(Action<int> onDone);
}

/// <summary>
/// Mua hàng bằng tiền thật. Mua một lần, giữ mãi; cài lại game hay đổi máy thì hỏi lại CH Play để trả lại đồ.
/// Gọi: IapManager.Buy(món). Trả tiền xong thì ShopService trao đồ.
/// </summary>
public class IapManager : Singleton<IapManager>
{
    private const string CONFIG_PATH = "SO/Service/IapConfig";

    [SerializeField] protected UITestBuyPanel _TestPanel;

    private static IapConfigSO _Config;
    private bool _IsBusy;

    public static event Action OnPricesChanged;
    public static IStoreServiceAdapter Service { get; set; }
    public static IapConfigSO Config => _Config != null ? _Config : _Config = Resources.Load<IapConfigSO>(CONFIG_PATH);
    public UITestBuyPanel TestPanel => this._TestPanel;

    protected override void Start()
    {
        base.Start();
        ShopService.SyncInventory();
        if (Config == null || Service != null) return;

        Service = Config.IsTestMode ? (IStoreServiceAdapter)new FakeStoreService() : new GooglePlayStoreService(Config);
        Service.Init(ShopService.All.FindAll(x => !string.IsNullOrEmpty(x.ProductId)), () => OnPricesChanged?.Invoke());
    }

    /// <summary>Giá hiện trên nút: lấy từ CH Play, chưa hỏi được thì dùng giá ghi trong SO.</summary>
    public static string GetPrice(ShopItemSO item)
    {
        if (item == null) return "";
        string price = Service != null ? Service.GetPrice(item.ProductId) : null;
        return !string.IsNullOrEmpty(price) ? price : ShopService.FormatVnd(item.VndPrice);
    }

    public static void Buy(ShopItemSO item)
    {
        if (Instance == null || item == null || string.IsNullOrEmpty(item.ProductId) || Instance._IsBusy) return;

        if (Service == null || !Service.IsReady)
        {
            UIToast.ShowKey("iap.offline");
            return;
        }

        Instance._IsBusy = true;
        Service.Buy(item,
            productId =>
            {
                Instance._IsBusy = false;
                Grant(productId);
            },
            messageKey =>
            {
                Instance._IsBusy = false;
                if (!string.IsNullOrEmpty(messageKey)) UIToast.ShowKey(messageKey);
            });
    }

    /// <summary>Trao món đã trả tiền. Sổ mùa thì tính cho quý hiện tại.</summary>
    public static void Grant(string productId)
    {
        ShopItemSO item = ShopService.FindProduct(productId);
        if (item != null && item.Id == "season_pass")
        {
            SeasonPass.MarkPaid();
            UIToast.Show(string.Format(LanguageManager.Get("shop.got"), LanguageManager.Get(item.TitleKey)));
            return;
        }

        ShopService.GrantPurchase(productId);
    }

    public static void Restore()
    {
        if (Service == null || !Service.IsReady)
        {
            UIToast.ShowKey("iap.offline");
            return;
        }

        Service.Restore(count => UIToast.Show(string.Format(LanguageManager.Get("iap.restored"), count)));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _Config = null;
        Service = null;
        OnPricesChanged = null;
    }
}
