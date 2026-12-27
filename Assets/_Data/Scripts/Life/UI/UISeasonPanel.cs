using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Bảng sổ mùa: mười mốc quà, hàng trên ai cũng có, hàng dưới của người mua sổ mùa.</summary>
public class UISeasonPanel : UIPanelBase
{
    [System.Serializable]
    public class Cell
    {
        public Button Button;
        public Image Card;
        public Image Icon;
        public TMP_Text Text;
        public GameObject Done;
        public GameObject Lock;
    }

    [SerializeField] protected List<Cell> _Free = new List<Cell>();
    [SerializeField] protected List<Cell> _Paid = new List<Cell>();
    [SerializeField] protected RectTransform _Fill;
    [SerializeField] protected float _FillWidth = 1300f;
    [SerializeField] protected TMP_Text _TextPoints;
    [SerializeField] protected TMP_Text _TextDays;
    [SerializeField] protected Button _ButtonBuy;
    [SerializeField] protected TMP_Text _TextBuy;
    [SerializeField] protected Button _ButtonClose;
    [SerializeField] protected string _ShopItemId = "season_pass";

    protected override void Start()
    {
        base.Start();
        this._ButtonClose.onClick.AddListener(this.Close);
        this._ButtonBuy.onClick.AddListener(() => IapManager.Buy(ShopService.Find(this._ShopItemId)));

        for (int i = 0; i < this._Free.Count; i++)
        {
            int tier = i;
            this._Free[i].Button.onClick.AddListener(() => this.Claim(tier, false));
            this._Paid[i].Button.onClick.AddListener(() => this.Claim(tier, true));
        }
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        SeasonPass.OnChanged += this.Refresh;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        SeasonPass.OnChanged -= this.Refresh;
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

    protected virtual void Claim(int tier, bool isPaid)
    {
        if (SeasonPass.Claim(tier, isPaid)) AudioManager.Play(SoundId.JINGLE_MEMORY);
        else if (isPaid && !SeasonPass.IsPaid) UIToast.ShowKey("season.needpass");
    }

    protected virtual void Refresh()
    {
        if (!this.IsOpen || SeasonPass.Config == null) return;

        SeasonPassSO config = SeasonPass.Config;
        int points = SeasonPass.Points;
        int total = config.Tiers.Count * config.PointsPerTier;

        this._Fill.sizeDelta = new Vector2(this._FillWidth * Mathf.Clamp01(points / (float)Mathf.Max(1, total)), this._Fill.sizeDelta.y);
        this._TextPoints.text = string.Format(LanguageManager.Get("season.points"), points, total);
        this._TextDays.text = string.Format(LanguageManager.Get("season.days"), SeasonCalendar.DaysLeftInPass);
        this._ButtonBuy.gameObject.SetActive(!SeasonPass.IsPaid);
        this._TextBuy.text = IapManager.GetPrice(ShopService.Find(this._ShopItemId));

        for (int i = 0; i < this._Free.Count && i < config.Tiers.Count; i++)
        {
            this.ShowCell(this._Free[i], config.Tiers[i].Free, i, false);
            this.ShowCell(this._Paid[i], config.Tiers[i].Paid, i, true);
        }
    }

    protected virtual void ShowCell(Cell cell, SeasonPassSO.Gift gift, int tier, bool isPaid)
    {
        bool canClaim = SeasonPass.CanClaim(tier, isPaid);
        cell.Icon.sprite = gift.Icon;
        cell.Text.text = string.Format(LanguageManager.Get(gift.TextKey), gift.Money > 0 ? gift.Money : gift.Amount);
        cell.Done.SetActive(SeasonPass.IsClaimed(tier, isPaid));
        cell.Lock.SetActive(isPaid && !SeasonPass.IsPaid);
        cell.Card.color = canClaim ? Color.white : tier < SeasonPass.Tier ? new Color(.86f, .86f, .86f) : new Color(.72f, .72f, .72f);
        cell.Button.transform.localScale = Vector3.one * (canClaim ? 1.06f : 1f);
    }
}
