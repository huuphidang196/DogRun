using UnityEngine;

/// <summary>
/// Cú cắn của chó. DogAttackState gọi Interact khi vồ trúng, PlayerReceiver bên player nhận và xử lý.
/// </summary>
public class DogBiteInteraction : ObjInteraction
{
    public DogObjCtrl DogObjCtrl => this._ObjCtrl as DogObjCtrl;

    public override void Interact(GameObject target)
    {
        if (target == null || !this.IsTarget(target)) return;

        PlayerReceiver receiver = target.GetComponentInChildren<PlayerReceiver>();
        if (receiver == null) return;

        receiver.Receive(this);
    }
}
