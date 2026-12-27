using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cửa hàng của bác bán đồ chơi: các ngăn sổ, quán, sân nhà, quần áo, dép, câu cá, đồ lễ, đặc biệt.
/// Mỗi món có nút xu và nút tiền thật (món nào không bán bằng cách đó thì nút ẩn).
/// </summary>
public class UIShopPanel : UIPanelBase
{
    [System.Serializable]
    public class Tab
    {
        public ShopTab Kind;
        public Button Button;
        public Image Light;
    }

    [SerializeField] protected List<Tab> _Tabs = new List<Tab>();
    [SerializeField] protected Transform _Content;
    [SerializeField] protected UIShopCard _CardTemplate;
    [SerializeField] protected ScrollRect _Scroll;
    [SerializeField] protected TMP_Text _TextTitle;
    [SerializeField] protected Button _ButtonClose;
    [SerializeField] protected Button _ButtonRestore;
    [SerializeField] protected UISeasonPanel _Season;
    [Tooltip("Hiện khi ngăn này chưa có gì để bán (đồ lễ ngoài mùa)")]
    [SerializeField] protected TMP_Text _TextEmpty;

    private readonly List<UIShopCard> _Cards = new List<UIShopCard>();
    private ShopTab _Current;

    protected override void Start()
    {
        base.Start();
        this._CardTemplate.gameObject.SetActive(false);
        this._ButtonClose.onClick.AddListener(this.Close);
        this._ButtonRestore.onClick.AddListener(() => IapManager.Restore());

        foreach (Tab tab in this._Tabs)
        {
            ShopTab kind = tab.Kind;
            tab.Button.onClick.AddListener(() => this.Select(kind));
        }
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        ShopService.OnBought += this.HandleBought;
        IapManager.OnPricesChanged += this.Refresh;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        ShopService.OnBought -= this.HandleBought;
        IapManager.OnPricesChanged -= this.Refresh;
    }

    public virtual void Show(ShopTab tab = ShopTab.Book)
    {
        if (!this.IsOpen) this.OpenPanel();
        this.Select(tab);
    }

    protected virtual void Close()
    {
        if (this.IsOpen) this.ClosePanel();
    }

    protected virtual void HandleBought(ShopItemSO item)
    {
        if (!this.IsOpen) return;
        AudioManager.Play(SoundId.JINGLE_MEMORY);
        UIToast.Show(string.Format(LanguageManager.Get("shop.got"), LanguageManager.Get(item.TitleKey)));
        this.Refresh();
    }

    protected virtual void Select(ShopTab tab)
    {
        this._Current = tab;
        AudioManager.Play(SoundId.UI_CLICK);
        foreach (Tab item in this._Tabs) item.Light.enabled = item.Kind == tab;
        this._TextTitle.text = LanguageManager.Get("shop.tab." + tab);
        this.Refresh();
        this._Scroll.horizontalNormalizedPosition = 0f;
    }

    public virtual void Refresh()
    {
        if (!this.IsOpen) return;

        List<ShopItemSO> items = ShopService.All.FindAll(x => x.Tab == this._Current && ShopService.IsOnSale(x));
        this._TextEmpty.text = items.Count > 0 ? "" : LanguageManager.Get("shop.empty");
        while (this._Cards.Count < items.Count) this._Cards.Add(Instantiate(this._CardTemplate, this._Content));

        for (int i = 0; i < this._Cards.Count; i++)
        {
            this._Cards[i].gameObject.SetActive(i < items.Count);
            if (i < items.Count) this._Cards[i].Show(items[i], this);
        }
    }

    public virtual void OpenSeason()
    {
        this.Close();
        this._Season.Show();
    }
}
