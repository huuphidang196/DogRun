using UnityEngine;

public class ButtonExitPurchasing : ButtonUIStandard
{
    [Header("References")]
    [SerializeField] private UICenterMarketPuschasingManager _PurchasingManager;

    protected override void LoadComponents()
    {
        base.LoadComponents();

        this.LoadPurchasingManager();
    }

    protected virtual void LoadPurchasingManager()
    {
        if (this._PurchasingManager != null) return;

        this._PurchasingManager =
            GetComponentInParent<UICenterMarketPuschasingManager>();

        if (this._PurchasingManager == null)
        {
            Debug.LogWarning(
                "Cannot find UICenterMarketPuschasingManager!",
                this
            );
        }
    }

    protected override void OnClick()
    {
        base.OnClick();

        if (this._PurchasingManager == null) return;

        this._PurchasingManager.ClosePurchasing();
    }
}