
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ItemButtonExchangeManager : StandMonoBehaviour
{
    [Header("Data")]
    [SerializeField] private ItemExchangeDataSO _ItemDataSO;

    [Header("UI References")]
    [SerializeField] private GameObject _ImageLight;
    [SerializeField] private Image _ImageItem;
    [SerializeField] private TMP_Text _TextNameItem;
    [SerializeField] private TMP_Text _TextExchange;

    [SerializeField] private Button _ButtonExchangeBG;
    [SerializeField] private Button _ButtonExchange;
    [SerializeField] private Image _ImageExchangeButton;

    [Header("Exchange Sprites")]
    [SerializeField] private Sprite _SpriteBuy;
    [SerializeField] private Sprite _SpriteSell;

    [Header("Landscape (để trống nếu không dùng)")]
    [SerializeField] private TMP_Text _TextPrice;           // có thì nút hiện giá tiền thay cho chữ MUA / BÁN
    [SerializeField] private GameObject _HaveBadge;         // số đang có trong kho, chỉ hiện ở mục Bán
    [SerializeField] private TMP_Text _TextHave;
    [SerializeField] private CanvasGroup _CanvasGroup;      // mờ đi khi không đủ tiền mua hoặc không có hàng để bán
    [SerializeField, Range(0f, 1f)] private float _LockedAlpha = 0.55f;
    [SerializeField] private Sprite _SpriteLocked;          // nền nút giá khi chưa đủ tiền / hết hàng (để trống thì giữ nguyên màu nút)
    [SerializeField] private ItemIconSetSO _IconSet;        // bộ hình riêng của giao diện này
    [SerializeField] private GameObject _SelectedMark;      // dấu tích ở góc thẻ, chỉ hiện khi đang chọn
    [SerializeField] private Image _ImageCard;              // mặt thẻ, đổi sang màu vàng khi đang chọn
    [SerializeField] private Sprite _SpriteCard;
    [SerializeField] private Sprite _SpriteCardSelected;

    private int _LastMoney = -1;
    private int _LastAmount = -1;
    private int _LastPrice = -1;

    private ItemExchangeManager _ExchangeManager;

    public ItemExchangeDataSO ItemData => _ItemDataSO;

    protected override void Awake()
    {
        base.Awake();

        this.RefreshUI();

        if (_ButtonExchangeBG != null)
            _ButtonExchangeBG.onClick.AddListener(OnButtonClick);

        if (_ButtonExchange != null)
            _ButtonExchange.onClick.AddListener(OnButtonClick);
    }

    protected override void OnEnable()
    {
        base.OnEnable();

        this._LastMoney = -1;
        LanguageManager.OnLanguageChanged += this.RefreshUI;
        this.RefreshUI();
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        LanguageManager.OnLanguageChanged -= this.RefreshUI;
    }

    protected virtual void Update()
    {
        if (this._CanvasGroup != null) this.RefreshAffordable();
    }

    /// <summary>
    /// Chỉ tính lại khi tiền hoặc số hàng đang có thay đổi.
    /// </summary>
    protected virtual void RefreshAffordable()
    {
        if (this._ExchangeManager == null || this._ItemDataSO == null) return;
        if (PlayerCtrl.Instance == null || PlayerCtrl.Instance.PlayerWallet == null) return;

        int money = PlayerCtrl.Instance.PlayerWallet.Money;
        int amount = PlayerCtrl.Instance.PlayerInventory.GetAmount(this._ItemDataSO.ItemType);

        // Sáng chợ rẻ hơn: đang mở cửa hàng mà sang trưa thì giá đổi theo
        int price = DayEffects.GetBuyPrice(this._ItemDataSO);
        if (money == this._LastMoney && amount == this._LastAmount && price == this._LastPrice) return;

        this._LastMoney = money;
        this._LastAmount = amount;
        this._LastPrice = price;

        bool isBuy = this._ExchangeManager.ExchangeMode == ExchangeMode.Buy;
        bool isEnough = isBuy && this._ItemDataSO.MaxOwn > 0 && amount >= this._ItemDataSO.MaxOwn;
        bool canExchange = isBuy ? money >= price && !isEnough : amount > 0;

        this._CanvasGroup.alpha = canExchange ? 1f : this._LockedAlpha;

        if (this._SpriteLocked != null && this._ImageExchangeButton != null)
            this._ImageExchangeButton.sprite = !canExchange ? this._SpriteLocked : isBuy ? this._SpriteBuy : this._SpriteSell;

        if (this._TextPrice != null && isBuy)
            this._TextPrice.text = isEnough ? LanguageManager.Get("shop.owned") : UITextMoney.Format(price);

        if (this._TextHave != null) this._TextHave.text = "x" + amount;
        if (this._HaveBadge != null) this._HaveBadge.SetActive(!isBuy);
    }

    protected virtual void OnDestroy()
    {
        if (_ButtonExchangeBG != null)
            _ButtonExchangeBG.onClick.RemoveListener(OnButtonClick);

        if (_ButtonExchange != null)
            _ButtonExchange.onClick.RemoveListener(OnButtonClick);
    }

    #region LoadComponents

    protected override void LoadComponents()
    {
        base.LoadComponents();

        this.LoadImageLight();
        this.LoadImageItem();
        this.LoadTextNameItem();
        this.LoadButtonExchangeBG();
        this.LoadButtonExchange();
        this.LoadTextExchange();
        this.LoadImageExchangeButton();
    }

    protected virtual void LoadButtonExchangeBG()
    {
        if (_ButtonExchangeBG != null) return;

        Transform buttonTransform = transform.Find("Button_Exchange_BG");

        if (buttonTransform != null)
            _ButtonExchangeBG = buttonTransform.GetComponent<Button>();
    }

    protected virtual void LoadButtonExchange()
    {
        if (_ButtonExchange != null) return;

        Transform buttonTransform = transform.Find("Button_Exchange");

        if (buttonTransform != null)
            _ButtonExchange = buttonTransform.GetComponent<Button>();
    }

    protected virtual void LoadTextExchange()
    {
        if (_TextExchange != null) return;

        Transform textTransform = transform.Find(
            "Button_Exchange/Content_Exchange"
        );

        if (textTransform != null)
            _TextExchange = textTransform.GetComponent<TMP_Text>();
    }

    protected virtual void LoadImageExchangeButton()
    {
        if (_ImageExchangeButton != null) return;

        if (_ButtonExchange != null)
            _ImageExchangeButton = _ButtonExchange.GetComponent<Image>();
    }

    protected virtual void LoadTextNameItem()
    {
        if (_TextNameItem != null) return;

        _TextNameItem = transform.Find("Text_Name_Item")?.GetComponent<TMP_Text>();
    }

    protected virtual void LoadImageItem()
    {
        if (_ImageItem != null) return;

        _ImageItem = transform.Find("Image_Item_Rep_Dynamic")?.GetComponent<Image>();
    }

    protected virtual void LoadImageLight()
    {
        if (_ImageLight != null) return;

        _ImageLight = transform.Find("Image_Light")?.gameObject;
    }

    #endregion LoadComponents

    public virtual void SetManager(ItemExchangeManager manager)
    {
        this._ExchangeManager = manager;
        this.RefreshExchangeUI();
    }

    protected virtual void RefreshExchangeUI()
    {
        if (this._ExchangeManager == null) return;

        bool isBuy = this._ExchangeManager.ExchangeMode == ExchangeMode.Buy;

        if (_TextExchange != null)
            _TextExchange.text = isBuy ? "MUA" : "BÁN";

        if (_TextPrice != null && _ItemDataSO != null)
            _TextPrice.text = isBuy
                ? UITextMoney.Format(DayEffects.GetBuyPrice(_ItemDataSO))
                : "+" + UITextMoney.Format(_ItemDataSO.SellPrice);

        this._LastMoney = -1;

        if (_ImageExchangeButton != null)
        {
            _ImageExchangeButton.sprite = isBuy
                ? _SpriteBuy
                : _SpriteSell;
        }
    }

    protected virtual void RefreshUI()
    {
        if (_ItemDataSO == null) return;

        if (_ImageItem != null)
            _ImageItem.sprite = _IconSet != null
                ? _IconSet.Get(_ItemDataSO.ItemType, _ItemDataSO.Icon)
                : _ItemDataSO.Icon;

        if (_TextNameItem != null)
            _TextNameItem.text = LanguageManager.Current == GameLanguage.English
                ? _ItemDataSO.ItemName_Eng
                : _ItemDataSO.ItemName_Vie;
    }

    protected virtual void OnButtonClick()
    {
        if (_ExchangeManager == null) return;
        if (_ItemDataSO == null) return;

        this._ExchangeManager.SelectItem(this);
    }

    public virtual void SetSelected(bool selected)
    {
        if (_ImageLight != null)
            _ImageLight.SetActive(selected);

        if (_SelectedMark != null)
            _SelectedMark.SetActive(selected);

        if (_ImageCard != null && _SpriteCard != null && _SpriteCardSelected != null)
            _ImageCard.sprite = selected ? _SpriteCardSelected : _SpriteCard;
    }

    public virtual void SetItemData(ItemExchangeDataSO itemData)
    {
        if (itemData == null) return;

        this._ItemDataSO = itemData;
        this.RefreshUI();
    }

    public virtual void ResetItem()
    {
        this._ItemDataSO = null;
        this._ExchangeManager = null;

        this.SetSelected(false);

        if (_ImageItem != null)
            _ImageItem.sprite = null;

        if (_TextNameItem != null)
            _TextNameItem.text = string.Empty;

        if (_TextExchange != null)
            _TextExchange.text = string.Empty;

        if (_ImageExchangeButton != null)
            _ImageExchangeButton.sprite = null;
    }
}
