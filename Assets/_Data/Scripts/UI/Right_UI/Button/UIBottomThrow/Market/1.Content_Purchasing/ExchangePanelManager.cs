using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ExchangePanelManager : ContentPurchasingManagerAbstract
{
    [Header("Panel")]
    [SerializeField] private GameObject _Panel;

    [Header("Item Information")]
    [SerializeField] private Image _ItemIcon;
    [SerializeField] private TMP_Text _ItemName;
    [SerializeField] private TMP_Text _UnitPrice;
    [SerializeField] private TMP_Text _AmountText;
    [SerializeField] private TMP_Text _TotalPrice;
    [SerializeField] private TMP_Text _TextExchangeMode;
    [SerializeField] private TMP_Text _TextExchangeNotify;

    [Header("Buttons")]
    [SerializeField] private Button _ButtonPlus;
    [SerializeField] private Button _ButtonMinus;
    [SerializeField] private Button _ButtonConfirm;
    [SerializeField] private Button _ButtonClose;

    [Header("Landscape (để trống nếu không dùng)")]
    [SerializeField] private TMP_Text _TextConfirm;             // chữ trên nút xác nhận: MUA / BÁN
    [SerializeField] private Image _ImageConfirm;
    [SerializeField] private Image _ImageModeRibbon;
    [SerializeField] private Sprite _SpriteConfirmBuy, _SpriteConfirmSell;
    [SerializeField] private Sprite _SpriteRibbonBuy, _SpriteRibbonSell;
    [SerializeField] private TMP_Text _TextHave;                // "Đang có: 3"
    [SerializeField] private TMP_Text _TextNote;                // món này để làm gì (để trống nếu không dùng)
    [SerializeField] private Color _ColorSuccess = Color.green;
    [SerializeField] private Color _ColorFail = Color.red;
    [SerializeField] private ItemIconSetSO _IconSet;            // bộ hình riêng của giao diện này

    private ItemExchangeDataSO _CurrentItem;
    private ExchangeMode _CurrentMode;
    private int _Amount = 1;

    protected override void OnEnable()
    {
        base.OnEnable();

        if (_ButtonPlus != null)
            _ButtonPlus.onClick.AddListener(AddAmount);

        if (_ButtonMinus != null)
            _ButtonMinus.onClick.AddListener(SubtractAmount);

        if (_ButtonConfirm != null)
            _ButtonConfirm.onClick.AddListener(ConfirmExchange);

        if (_ButtonClose != null)
            _ButtonClose.onClick.AddListener(ClosePanel);
    }

    protected override void OnDisable()
    {
        if (_ButtonPlus != null)
            _ButtonPlus.onClick.RemoveListener(AddAmount);

        if (_ButtonMinus != null)
            _ButtonMinus.onClick.RemoveListener(SubtractAmount);

        if (_ButtonConfirm != null)
            _ButtonConfirm.onClick.RemoveListener(ConfirmExchange);

        if (_ButtonClose != null)
            _ButtonClose.onClick.RemoveListener(ClosePanel);

        base.OnDisable();
    }

    #region LoadComponents
    protected override void LoadComponents()
    {
        base.LoadComponents();

        this.LoadPanelExchange();
        this.LoadItemIcon();
        this.LoadItemName();
        this.LoadUnitPrice();
        this.LoadAmountText();
        this.LoadTotalPrice();
        this.LoadTextExchangeMode();
        this.LoadTextExchangeNotify();

        this.LoadButtonPlus();
        this.LoadButtonMinus();
        this.LoadButtonConfirm();
        this.LoadButtonClose();
        this.LoadContentPurchasingManager();
    }
    protected virtual void LoadTextExchangeNotify()
    {
        if (this._TextExchangeNotify != null) return;

        this._TextExchangeNotify = transform.Find(
            "Exchange_Panel/Exchange_Information/Exchange_Notify_Parent/Text_Exchange_Notify").GetComponent<TMP_Text>();

        if (this._TextExchangeNotify != null)
            this._TextExchangeNotify.transform.parent.gameObject.SetActive(false);
    }
    protected virtual void LoadTextExchangeMode()
    {
        if (this._TextExchangeMode != null) return;

        this._TextExchangeMode = transform.Find(
            "Exchange_Panel/Exchange_Information/Text_Exchange_Mode"
        ).GetComponent<TMP_Text>();
    }
    protected virtual void LoadPanelExchange()
    {
        if (this._Panel != null) return;

        this._Panel = transform.Find("Exchange_Panel").gameObject;
        this._Panel.gameObject.SetActive(false);
    }

    protected virtual void LoadItemIcon()
    {
        if (this._ItemIcon != null) return;

        this._ItemIcon = transform.Find("Exchange_Panel/Item_Information/Image_Item")
            .GetComponent<Image>();
    }

    protected virtual void LoadItemName()
    {
        if (this._ItemName != null) return;

        this._ItemName = transform.Find("Exchange_Panel/Item_Information/Text_Item_Name")
            .GetComponent<TMP_Text>();
    }

    protected virtual void LoadUnitPrice()
    {
        if (this._UnitPrice != null) return;

        this._UnitPrice = transform.Find("Exchange_Panel/Exchange_Information/Text_Unit_Price")
            .GetComponent<TMP_Text>();
    }

    protected virtual void LoadAmountText()
    {
        if (this._AmountText != null) return;

        this._AmountText = transform.Find("Exchange_Panel/Exchange_Information/Text_Amount")
            .GetComponent<TMP_Text>();
    }

    protected virtual void LoadTotalPrice()
    {
        if (this._TotalPrice != null) return;

        this._TotalPrice = transform.Find("Exchange_Panel/Exchange_Information/Text_Total_Price")
            .GetComponent<TMP_Text>();
    }

    protected virtual void LoadButtonPlus()
    {
        if (this._ButtonPlus != null) return;

        this._ButtonPlus = transform.Find("Exchange_Panel/Exchange_Information/Button_Plus")
            .GetComponent<Button>();
    }

    protected virtual void LoadButtonMinus()
    {
        if (this._ButtonMinus != null) return;

        this._ButtonMinus = transform.Find("Exchange_Panel/Exchange_Information/Button_Minus")
            .GetComponent<Button>();
    }

    protected virtual void LoadButtonConfirm()
    {
        if (this._ButtonConfirm != null) return;

        this._ButtonConfirm = transform.Find("Exchange_Panel/Button_Confirm")
            .GetComponent<Button>();
    }

    protected virtual void LoadButtonClose()
    {
        if (this._ButtonClose != null) return;

        this._ButtonClose = transform.Find("Exchange_Panel/Header/Button_Close")
            .GetComponent<Button>();
    }

    #endregion LoadComponents
    protected virtual void ShowExchangeNotify(string message, Color color)
    {
        if (this._TextExchangeNotify == null) return;

        this._TextExchangeNotify.text = message;
        this._TextExchangeNotify.color = color;
        this._TextExchangeNotify.transform.parent.gameObject.SetActive(true);
    }

    protected virtual void HideExchangeNotify()
    {
        if (this._TextExchangeNotify == null) return;

        this._TextExchangeNotify.text = string.Empty;
        this._TextExchangeNotify.transform.parent.gameObject.SetActive(false);
    }

    public virtual void Show(ItemExchangeDataSO itemData, ExchangeMode mode)
    {
        if (itemData == null) return;

        this._CurrentItem = itemData;
        this._CurrentMode = mode;
        this._Amount = 1;

        this.HideExchangeNotify();
        this.RefreshUI();

        this._Panel.SetActive(true);
    }

    // Chỉ đóng giao diện, giữ nguyên CurrentItem và Selected Button.
    public virtual void ClosePanel()
    {
        this.HideExchangeNotify();

        if (this._Panel != null)
            this._Panel.SetActive(false);
    }

    public virtual void ResetPanel()
    {
        this.ClosePanel();

        this._CurrentItem = null;
        this._CurrentMode = ExchangeMode.Buy;
        this._Amount = 1;
    }

    protected virtual void AddAmount()
    {
        if (_Amount >= int.MaxValue) return;

        _Amount++;
        RefreshUI();
    }

    protected virtual void SubtractAmount()
    {
        if (_Amount <= 1) return;

        _Amount--;
        RefreshUI();
    }

    protected virtual void RefreshUI()
    {
        if (_CurrentItem == null) return;

        int unitPrice = GetUnitPrice();

        if (_ItemIcon != null)
            _ItemIcon.sprite = _IconSet != null
                ? _IconSet.Get(_CurrentItem.ItemType, _CurrentItem.Icon)
                : _CurrentItem.Icon;

        if (_ItemName != null)
            _ItemName.text = LanguageManager.Current == GameLanguage.English
                ? _CurrentItem.ItemName_Eng
                : _CurrentItem.ItemName_Vie;

        if (_TextExchangeMode != null)
        {
            _TextExchangeMode.text = _CurrentMode == ExchangeMode.Buy
                ? "MUA"
                : "BÁN";
        }

        this.RefreshLandscapeUI();

        if (_UnitPrice != null)
            _UnitPrice.text = unitPrice.ToString();

        if (_AmountText != null)
            _AmountText.text = _Amount.ToString();

        long totalPrice = (long)unitPrice * _Amount;

        if (_TotalPrice != null)
            _TotalPrice.text = totalPrice.ToString();

        RefreshButtonState();
    }

    /// <summary>
    /// Mua: nút và dải tiêu đề màu xanh lá. Bán: màu cam. Kèm số lượng đang có trong kho.
    /// </summary>
    protected virtual void RefreshLandscapeUI()
    {
        bool isBuy = _CurrentMode == ExchangeMode.Buy;

        if (_TextConfirm != null)
        {
            string mode = LanguageManager.Get(isBuy ? "shop.buy" : "shop.sell");

            _TextConfirm.text = mode;
            if (_TextExchangeMode != null) _TextExchangeMode.text = mode;
        }

        if (_ImageConfirm != null) _ImageConfirm.sprite = isBuy ? _SpriteConfirmBuy : _SpriteConfirmSell;
        if (_ImageModeRibbon != null) _ImageModeRibbon.sprite = isBuy ? _SpriteRibbonBuy : _SpriteRibbonSell;

        if (_TextHave != null && PlayerCtrl.Instance != null)
        {
            int amount = PlayerCtrl.Instance.PlayerInventory.GetAmount(_CurrentItem.ItemType);

            _TextHave.text = string.Format(LanguageManager.Get("shop.have"), amount);
        }

        // Dòng nói món này để làm gì
        if (_TextNote != null)
            _TextNote.text = string.IsNullOrEmpty(_CurrentItem.NoteKey) ? "" : LanguageManager.Get(_CurrentItem.NoteKey);
    }

    protected virtual int GetUnitPrice()
    {
        return _CurrentMode == ExchangeMode.Buy
            ? DayEffects.GetBuyPrice(_CurrentItem)
            : _CurrentItem.SellPrice;
    }

    protected virtual void RefreshButtonState()
    {
        // Minus: Không cho giảm số lượng dưới 1.
        if (_ButtonMinus != null)
            _ButtonMinus.interactable = _Amount > 1;

        // Plus: Không cho vượt giới hạn int.
        if (_ButtonPlus != null)
            _ButtonPlus.interactable = _Amount < (_CurrentMode == ExchangeMode.Buy && _CurrentItem != null && _CurrentItem.MaxOwn > 0 ? _CurrentItem.MaxOwn : int.MaxValue);

        if (_ButtonConfirm == null || _CurrentItem == null)
            return;

        int unitPrice = GetUnitPrice();

        long totalPrice = (long)unitPrice * _Amount;

        bool valid = unitPrice > 0 &&
                     totalPrice <= int.MaxValue;

        _ButtonConfirm.interactable = valid;
    }

    protected virtual void ConfirmExchange()
    {
        if (_CurrentItem == null ||
            _ContentPurchasingManager == null ||
            _ContentPurchasingManager.ItemExchangeTransaction == null)
            return;

        bool success = _ContentPurchasingManager.ItemExchangeTransaction.TryExchange(
            _CurrentItem,
            _CurrentMode,
            _Amount
        );

        if (success)
        {
            this.ShowExchangeNotify(
                LanguageManager.Get("shop.ok"),
                this._ColorSuccess
            );

            this.RefreshLandscapeUI();

            Debug.Log("Giao dịch thành công!");
            return;
        }

        this.ShowExchangeNotify(LanguageManager.Get(this.GetFailKey()), this._ColorFail);

        Debug.Log("Giao dịch thất bại!");
    }

    /// <summary>
    /// Vật phẩm chưa có ItemDefinition trong kho thì không mua được dù đủ tiền: báo đúng lý do thay vì báo thiếu tiền.
    /// </summary>
    protected virtual string GetFailKey()
    {
        if (PlayerCtrl.Instance.PlayerInventory.GetItemDateByType(_CurrentItem.ItemType) == null)
            return "shop.soon";

        if (this._CurrentMode == ExchangeMode.Buy && this._CurrentItem.MaxOwn > 0 &&
            PlayerCtrl.Instance.PlayerInventory.GetAmount(this._CurrentItem.ItemType) >= this._CurrentItem.MaxOwn)
            return "shop.enough";

        return this._CurrentMode == ExchangeMode.Buy ? "shop.nomoney" : "shop.nogoods";
    }
}