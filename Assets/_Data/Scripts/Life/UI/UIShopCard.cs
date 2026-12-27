using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Một thẻ hàng trong cửa hàng của bác bán đồ chơi.</summary>
public class UIShopCard : StandMonoBehaviour
{
    [SerializeField] protected Image _Icon;
    [SerializeField] protected TMP_Text _TextTitle;
    [SerializeField] protected TMP_Text _TextNote;
    [SerializeField] protected Button _ButtonCoins;
    [SerializeField] protected TMP_Text _TextCoins;
    [SerializeField] protected Button _ButtonMoney;
    [SerializeField] protected TMP_Text _TextMoney;
    [Tooltip("Đã mua: nút dùng, cất, mặc")]
    [SerializeField] protected Button _ButtonUse;
    [SerializeField] protected TMP_Text _TextUse;
    [SerializeField] protected GameObject _OwnedMark;

    private ShopItemSO _Item;
    private UIShopPanel _Panel;

    protected override void Awake()
    {
        base.Awake();
        this._ButtonCoins.onClick.AddListener(this.ClickCoins);
        this._ButtonMoney.onClick.AddListener(() => IapManager.Buy(this._Item));
        this._ButtonUse.onClick.AddListener(this.ClickUse);
    }

    public virtual void Show(ShopItemSO item, UIShopPanel panel)
    {
        this._Item = item;
        this._Panel = panel;
        bool isOwned = ShopService.IsOwned(item.Id);

        this._Icon.sprite = item.Icon;
        this._Icon.enabled = item.Icon != null;
        this._Icon.color = Color.white;
        this._Icon.material = OutfitManager.GetPreview(item.Id);
        this._TextTitle.text = LanguageManager.Get(item.TitleKey);
        this._TextNote.text = LanguageManager.Get(item.NoteKey);

        this._ButtonCoins.gameObject.SetActive(!isOwned && item.CoinPrice > 0);
        this._TextCoins.text = UITextMoney.Format(item.CoinPrice);
        this._ButtonMoney.gameObject.SetActive(!isOwned && !string.IsNullOrEmpty(item.ProductId));
        this._TextMoney.text = IapManager.GetPrice(item);

        string use = this.GetUseKey();
        this._ButtonUse.gameObject.SetActive(isOwned && use != null);
        if (use != null) this._TextUse.text = LanguageManager.Get(use);
        this._OwnedMark.SetActive(isOwned);
    }

    protected virtual string GetUseKey()
    {
        switch (this._Item.Tab)
        {
            case ShopTab.Outfit: return Life.Data.Outfit == this._Item.Id ? "shop.takeoff" : "shop.wear";
            case ShopTab.Slipper: return Life.Data.Slipper == this._Item.Id ? "shop.takeoff" : "shop.use";
            case ShopTab.Yard: return Life.Data.Hidden.Contains(this._Item.Id) ? "shop.place" : "shop.store";
            case ShopTab.Festival: return Life.Data.Outfit == this._Item.Id ? "shop.takeoff" : "shop.wear";
            case ShopTab.Fishing: return OutfitManager.GetPreview(this._Item.Id) == null ? null : Life.Data.Outfit == this._Item.Id ? "shop.takeoff" : "shop.wear";
            case ShopTab.Special: return this._Item.Id.StartsWith("season") ? "shop.open" : null;
            default: return null;
        }
    }

    protected virtual void ClickCoins()
    {
        if (!ShopService.BuyWithCoins(this._Item)) { UIToast.ShowKey("shop.nomoney"); AudioManager.Play(SoundId.UI_ERROR); }
    }

    protected virtual void ClickUse()
    {
        LifeData data = Life.Data;

        switch (this._Item.Tab)
        {
            case ShopTab.Outfit:
            case ShopTab.Fishing:
            case ShopTab.Festival:
                data.Outfit = data.Outfit == this._Item.Id ? "" : this._Item.Id;
                break;

            case ShopTab.Slipper:
                data.Slipper = data.Slipper == this._Item.Id ? "" : this._Item.Id;
                break;

            case ShopTab.Yard:
                if (!data.Hidden.Remove(this._Item.Id)) data.Hidden.Add(this._Item.Id);
                break;

            case ShopTab.Special:
                this._Panel.OpenSeason();
                return;
        }

        AudioManager.Play(SoundId.PLACE);
        Life.Save();
        this.Show(this._Item, this._Panel);
        this._Panel.Refresh();
    }
}
