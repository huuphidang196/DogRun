using UnityEngine;

public class UICenterMarketPuschasingManager : StandMonoBehaviour
{
    [Header("References")]
    [SerializeField] protected ContentPurchasingManager _ContentPurchasing;
    [Header("Bool Variable")]
    [SerializeField] protected private bool _WasInsideMarket;

    protected override void LoadComponents()
    {
        base.LoadComponents();

        this.LoadContentPurchasing();
    }

    protected virtual void LoadContentPurchasing()
    {
        if (this._ContentPurchasing != null) return;

        Transform content = transform.Find("Content_Purchasing");

        if (content == null)
        {
            Debug.LogWarning("Cannot find Content_Purchasing!", this);
            return;
        }

        this._ContentPurchasing =
            content.GetComponent<ContentPurchasingManager>();

        if (this._ContentPurchasing == null)
        {
            Debug.LogWarning(
                "Cannot find ContentPurchasingManager!",
                this
            );
        }
        this.ClosePurchasing();
    }

    protected override void Start()
    {
        base.Start();

        this.ClosePurchasing();
    }

    protected virtual void Update()
    {
        this.CheckMarketArea();
    }

    protected virtual void CheckMarketArea()
    {
        if (AreaManager.Instance == null) return;

        MarketAreaManager marketArea =
            AreaManager.Instance.MarketAreaManager;

        if (marketArea == null) return;

        bool isInsideMarket =
            marketArea.CheckPlayerInMarketArea();

        // Player vừa đi vào Market
        if (isInsideMarket && !this._WasInsideMarket)
        {
            this.OpenPurchasing();
        }

        // Player vừa đi ra khỏi Market
        if (!isInsideMarket && this._WasInsideMarket)
        {
            this.ClosePurchasing();
        }

        this._WasInsideMarket = isInsideMarket;
    }

    public virtual void OpenPurchasing()
    {
        if (this._ContentPurchasing == null) return;

        this._ContentPurchasing.gameObject.SetActive(true);

        this.UpdatePurchasingStatus(true);
    }

    public virtual void ClosePurchasing()
    {
        if (this._ContentPurchasing == null) return;

        this._ContentPurchasing.gameObject.SetActive(false);

        this.UpdatePurchasingStatus(false);
    }

    protected virtual void UpdatePurchasingStatus(bool value)
    {
        if (AreaManager.Instance == null) return;

        MarketAreaManager marketArea =
            AreaManager.Instance.MarketAreaManager;

        if (marketArea == null) return;

        marketArea.SetPurchasing(value);
    }
}