using UnityEngine;

/// <summary>Bác bán đồ chơi dạo: lại gần thì mở cửa hàng.</summary>
public class ToySeller : StandMonoBehaviour
{
    [SerializeField] protected Interactable _Interactable;
    [SerializeField] protected UIShopPanel _Panel;

    protected override void OnEnable()
    {
        base.OnEnable();
        this._Interactable.OnUsed += this.Open;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        this._Interactable.OnUsed -= this.Open;
    }

    protected virtual void Open() => this._Panel.Show();
}
