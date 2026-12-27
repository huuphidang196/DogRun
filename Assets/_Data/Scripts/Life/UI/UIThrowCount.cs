using TMPro;
using UnityEngine;

/// <summary>Con số nhỏ ở góc nút ném: còn bao nhiêu món đang chọn (dép, chuối, xương, trống bỏi).</summary>
public class UIThrowCount : StandMonoBehaviour
{
    [SerializeField] protected GameObject _Badge;
    [SerializeField] protected TMP_Text _Text;

    private int _Shown = -1;

    protected virtual void Update()
    {
        if (PlayerCtrl.Instance == null || PlayerWeaponSpawner.Instance == null) return;

        ItemType item = PlayerWeaponSpawner.Instance.CurrentThrowItem;
        int amount = item != ItemType.None ? PlayerCtrl.Instance.PlayerInventory.GetAmount(item) : 0;
        if (amount == this._Shown) return;

        this._Shown = amount;
        this._Text.text = "x" + amount;
        this._Badge.SetActive(item != ItemType.None);
    }
}
