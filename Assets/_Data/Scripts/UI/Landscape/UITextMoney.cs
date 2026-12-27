using UnityEngine;

/// <summary>
/// Hiện số tiền trong ví, tự cập nhật và nảy nhẹ mỗi khi tiền thay đổi.
/// </summary>
public class UITextMoney : BaseText
{
    [SerializeField] protected float _PunchScale = 1.25f;
    [SerializeField] protected float _PunchSpeed = 9f;

    private int _Shown = int.MinValue;

    protected virtual void Update()
    {
        this.RefreshMoney();
        this.RelaxPunch();
    }

    protected virtual void RefreshMoney()
    {
        if (PlayerCtrl.Instance == null || PlayerCtrl.Instance.PlayerWallet == null) return;

        int money = PlayerCtrl.Instance.PlayerWallet.Money;

        if (money == this._Shown) return;

        // Lần hiện đầu tiên thì không nảy
        if (this._Shown != int.MinValue) this.transform.localScale = Vector3.one * this._PunchScale;

        this._Shown = money;
        this.SetText(Format(money));
    }

    protected virtual void RelaxPunch()
    {
        if (this.transform.localScale.x <= 1f) return;

        float scale = Mathf.MoveTowards(
            this.transform.localScale.x,
            1f,
            Mathf.Max(.4f, this.transform.localScale.x - 1f) * this._PunchSpeed * Time.unscaledDeltaTime
        );

        this.transform.localScale = Vector3.one * scale;
    }

    /// <summary>12500 → 12.500</summary>
    public static string Format(long money)
    {
        return money.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.');
    }
}
