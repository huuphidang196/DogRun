using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Bảng của mẹ ở quán: đưa nguyên liệu, đi giao hàng, phụ bưng bê, sắm thêm đồ cho quán.</summary>
public class UIEateryPanel : UIPanelBase
{
    [SerializeField] protected TMP_Text _TextStock;
    [SerializeField] protected TMP_Text _TextGive;
    [SerializeField] protected Button _ButtonGive;
    [SerializeField] protected Button _ButtonDeliver;
    [SerializeField] protected Button _ButtonServe;
    [SerializeField] protected Button _ButtonUpgrade;
    [SerializeField] protected Button _ButtonClose;
    [SerializeField] protected UIShopPanel _Shop;

    protected override void Start()
    {
        base.Start();
        this._ButtonGive.onClick.AddListener(this.ClickGive);
        this._ButtonDeliver.onClick.AddListener(() => this.StartWork(Eatery.Instance.StartDelivery));
        this._ButtonServe.onClick.AddListener(() => this.StartWork(Eatery.Instance.StartServe));
        this._ButtonUpgrade.onClick.AddListener(this.ClickUpgrade);
        this._ButtonClose.onClick.AddListener(this.Close);
    }

    public virtual void Show()
    {
        if (this.IsOpen) return;
        this.OpenPanel();
        this.Refresh();
    }

    protected virtual void Close()
    {
        if (this.IsOpen) this.ClosePanel();
    }

    protected virtual void Refresh()
    {
        int portions = Eatery.Instance.CountIngredients();
        this._TextStock.text = string.Format(LanguageManager.Get("eat.stock"), Eatery.Instance.Stock);
        this._TextGive.text = portions > 0 ? string.Format(LanguageManager.Get("eat.give"), portions) : LanguageManager.Get("eat.give.none");
        this._ButtonGive.interactable = portions > 0;
    }

    protected virtual void ClickGive()
    {
        int given = Eatery.Instance.GiveIngredients();
        if (given > 0) AudioManager.Play(SoundId.HARVEST);
        this.Refresh();
    }

    protected virtual void StartWork(System.Func<bool> start)
    {
        this.Close();
        if (!Eatery.Instance.IsOpen) UIToast.ShowKey("eat.closed");
        else if (!start()) UIToast.ShowKey("board.busy");
    }

    protected virtual void ClickUpgrade()
    {
        this.Close();
        this._Shop.Show(ShopTab.Eatery);
    }
}
