using UnityEngine;

/// <summary>
/// Tivi ở quán nước: xem một đoạn quảng cáo thì bà chủ quán cho dép và chuối.
/// Phần thưởng cố định và ghi rõ trên nút, đúng quy tắc quảng cáo có thưởng của Google.
/// </summary>
public class TeaTv : StandMonoBehaviour
{
    [SerializeField] protected Interactable _Interactable;
    [SerializeField] protected int _Slippers = 3;
    [SerializeField] protected int _Bananas = 2;

    protected override void OnEnable()
    {
        base.OnEnable();
        this._Interactable.Condition = () => AdsManager.CanShowRewarded(AdPlace.TeaTv) && !QuestManager.IsWorking && DogPack.ChaserCount == 0;
        this._Interactable.Label = () => string.Format(LanguageManager.Get("act.tv"), this._Slippers, this._Bananas);
        this._Interactable.OnUsed += this.Watch;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        this._Interactable.OnUsed -= this.Watch;
    }

    protected virtual void Watch() => AdsManager.ShowRewarded(AdPlace.TeaTv, this.Give);

    protected virtual void Give()
    {
        PlayerInventory inventory = PlayerCtrl.Instance.PlayerInventory;
        inventory.AddItem(ItemType.Slipper, this._Slippers);
        inventory.AddItem(ItemType.Banana, this._Bananas);

        PuffFx.Play(WorldProp.PlayerFoot + Vector2.up * 1.6f, "ic_qua", .5f);
        UIToast.Show(string.Format(LanguageManager.Get("tv.gift"), this._Slippers, this._Bananas));
        AudioManager.Play(SoundId.JINGLE_PICK);
        Life.Save();
    }
}
