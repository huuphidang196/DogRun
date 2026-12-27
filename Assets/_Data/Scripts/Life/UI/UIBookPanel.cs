using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Sổ kỷ niệm mở ra: hai trang, mỗi trang bốn chỗ dán. Chỗ trống hiện bóng mờ của món chưa có, chạm vào thì gợi ý chỗ tìm.
/// Sổ đầy thì mời mua quyển mới bằng tiền thật hoặc bằng xu, món dư nằm trong hộp bánh quy.
/// </summary>
public class UIBookPanel : UIPanelBase
{
    [System.Serializable]
    public class Slot
    {
        public Button Button;
        public Image Frame;
        public Image Icon;
        public TMP_Text Title;
    }

    [SerializeField] protected List<Slot> _Slots = new List<Slot>();
    [SerializeField] protected List<Button> _Covers = new List<Button>();
    [SerializeField] protected List<GameObject> _CoverLocks = new List<GameObject>();
    [SerializeField] protected Button _ButtonBack;
    [SerializeField] protected Button _ButtonNext;
    [SerializeField] protected Button _ButtonClose;
    [SerializeField] protected TMP_Text _TextPage;
    [SerializeField] protected TMP_Text _TextTin;
    [SerializeField] protected Image _ImageDetail;
    [SerializeField] protected TMP_Text _TextDetailTitle;
    [SerializeField] protected TMP_Text _TextDetail;

    [Header("Mời mua quyển mới")]
    [SerializeField] protected GameObject _Offer;
    [SerializeField] protected TMP_Text _TextOffer;
    [SerializeField] protected Button _ButtonCoins;
    [SerializeField] protected TMP_Text _TextCoins;
    [SerializeField] protected Button _ButtonMoney;
    [SerializeField] protected TMP_Text _TextMoney;
    [SerializeField] protected RectTransform _CoinFill;
    [SerializeField] protected float _CoinWidth = 420f;
    [SerializeField] protected Button _ButtonLater;

    private int _Spread;

    private static readonly Color SHADOW = new Color(.35f, .27f, .18f, .28f);

    protected int PerSpread => this._Slots.Count;
    protected int SpreadsPerBook => MemoryBook.SLOTS_PER_BOOK / Mathf.Max(1, this.PerSpread);

    protected override void Start()
    {
        base.Start();
        this._ButtonClose.onClick.AddListener(this.Close);
        this._ButtonBack.onClick.AddListener(() => this.Turn(-1));
        this._ButtonNext.onClick.AddListener(() => this.Turn(1));
        this._ButtonLater.onClick.AddListener(() => this._Offer.SetActive(false));
        this._ButtonCoins.onClick.AddListener(this.BuyWithCoins);
        this._ButtonMoney.onClick.AddListener(this.BuyWithMoney);

        for (int i = 0; i < this._Slots.Count; i++)
        {
            int index = i;
            this._Slots[i].Button.onClick.AddListener(() => this.ShowDetail(index));
        }

        for (int i = 0; i < this._Covers.Count; i++)
        {
            int book = i;
            this._Covers[i].onClick.AddListener(() => this.OpenBook(book));
        }
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        ShopService.OnBought += this.HandleBought;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        ShopService.OnBought -= this.HandleBought;
    }

    /// <param name="isOffer">Sổ vừa đầy: mở thẳng bảng mời mua quyển mới</param>
    public virtual void Show(bool isOffer = false)
    {
        if (this.IsOpen) return;

        // Mở đúng trang vừa dán gần nhất
        this._Spread = Mathf.Clamp((MemoryBook.Glued - 1) / this.PerSpread, 0, MemoryBook.Slots / this.PerSpread - 1);
        this.OpenPanel();
        AudioManager.Play(SoundId.PAGE);
        this.Refresh();
        this.ShowDetail(Mathf.Clamp(MemoryBook.Glued - 1 - this._Spread * this.PerSpread, 0, this.PerSpread - 1));
        this._Offer.SetActive(false);
        if (isOffer) this.ShowOffer();
    }

    protected virtual void Close()
    {
        if (this.IsOpen) this.ClosePanel();
    }

    protected virtual void Turn(int step)
    {
        int next = this._Spread + step;

        // Lật quá trang cuối của các quyển đang có: mời mua thêm
        if (next >= MemoryBook.Slots / this.PerSpread)
        {
            if (MemoryBook.NextBookId != null) this.ShowOffer();
            return;
        }

        if (next < 0) return;

        this._Spread = next;
        AudioManager.Play(SoundId.PAGE);
        this.Refresh();
        this.ShowDetail(0);
    }

    protected virtual void OpenBook(int book)
    {
        if (book >= MemoryBook.Books)
        {
            this.ShowOffer();
            return;
        }

        this._Spread = book * this.SpreadsPerBook;
        AudioManager.Play(SoundId.PAGE);
        this.Refresh();
        this.ShowDetail(0);
    }

    protected virtual void HandleBought(ShopItemSO item)
    {
        if (!this.IsOpen || item.Tab != ShopTab.Book) return;

        this._Offer.SetActive(false);
        AudioManager.Play(SoundId.JINGLE_MEMORY);
        this._Spread = (MemoryBook.Books - 1) * this.SpreadsPerBook;
        this.Refresh();
        this.ShowDetail(0);
    }

    // =========================================================
    // HIỆN TRANG
    // =========================================================

    // Chỗ đã dán: theo thứ tự nhặt được. Chỗ trống: lần lượt bóng mờ của các món còn thiếu
    protected virtual MemorySO GetMemory(int index, out bool isGlued)
    {
        List<string> have = Life.Data.Memories;
        isGlued = index < Mathf.Min(have.Count, MemoryBook.Slots);
        if (isGlued) return MemoryBook.Find(have[index]);

        List<MemorySO> missing = MemoryBook.All.FindAll(x => !MemoryBook.Has(x.Id));
        int empty = index - Mathf.Min(have.Count, MemoryBook.Slots);
        return empty >= 0 && empty < missing.Count ? missing[empty] : null;
    }

    protected virtual void Refresh()
    {
        for (int i = 0; i < this._Slots.Count; i++)
        {
            Slot slot = this._Slots[i];
            MemorySO memory = this.GetMemory(this._Spread * this.PerSpread + i, out bool isGlued);

            slot.Icon.enabled = memory != null && memory.Icon != null;
            slot.Icon.sprite = memory != null ? memory.Icon : null;
            slot.Icon.color = isGlued ? Color.white : SHADOW;
            slot.Frame.color = isGlued ? Color.white : new Color(1f, 1f, 1f, .45f);
            slot.Title.text = memory == null ? "" : isGlued ? LanguageManager.Get(memory.TitleKey) : "?";
        }

        int book = this._Spread / this.SpreadsPerBook;
        for (int i = 0; i < this._Covers.Count; i++)
        {
            this._Covers[i].transform.localScale = Vector3.one * (i == book ? 1.14f : 1f);
            this._CoverLocks[i].SetActive(i >= MemoryBook.Books);
        }

        this._TextPage.text = string.Format(LanguageManager.Get("book.page"), MemoryBook.Glued, MemoryBook.All.Count);
        this._TextTin.text = MemoryBook.InTin > 0 ? string.Format(LanguageManager.Get("book.tin"), MemoryBook.InTin) : LanguageManager.Get("book.tin.empty");
    }

    protected virtual void ShowDetail(int index)
    {
        MemorySO memory = this.GetMemory(this._Spread * this.PerSpread + index, out bool isGlued);
        this._ImageDetail.enabled = memory != null;
        if (memory == null)
        {
            this._TextDetailTitle.text = this._TextDetail.text = "";
            return;
        }

        this._ImageDetail.sprite = memory.Icon;
        this._ImageDetail.color = isGlued ? Color.white : SHADOW;
        this._TextDetailTitle.text = LanguageManager.Get(isGlued ? memory.TitleKey : "book.missing");
        this._TextDetail.text = LanguageManager.Get(isGlued ? memory.TextKey : memory.HintKey);
    }

    // =========================================================
    // MUA QUYỂN MỚI
    // =========================================================

    protected virtual void ShowOffer()
    {
        ShopItemSO item = ShopService.Find(MemoryBook.NextBookId);
        if (item == null) return;

        int money = PlayerCtrl.Instance.PlayerWallet.Money;
        this._TextOffer.text = MemoryBook.InTin > 0 ? string.Format(LanguageManager.Get("book.offer.tin"), MemoryBook.InTin) : LanguageManager.Get("book.offer");
        this._TextCoins.text = UITextMoney.Format(item.CoinPrice);
        this._TextMoney.text = IapManager.GetPrice(item);
        this._ButtonCoins.interactable = ShopService.CanBuyWithCoins(item);
        this._CoinFill.sizeDelta = new Vector2(this._CoinWidth * Mathf.Clamp01(money / (float)Mathf.Max(1, item.CoinPrice)), this._CoinFill.sizeDelta.y);
        this._Offer.SetActive(true);
    }

    protected virtual void BuyWithCoins()
    {
        if (!ShopService.BuyWithCoins(ShopService.Find(MemoryBook.NextBookId))) UIToast.ShowKey("shop.nomoney");
    }

    protected virtual void BuyWithMoney() => IapManager.Buy(ShopService.Find(MemoryBook.NextBookId));
}
