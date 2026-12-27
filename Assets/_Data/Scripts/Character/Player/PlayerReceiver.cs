using System;
using UnityEngine;

/// <summary>
/// Player nhận tương tác từ bên ngoài. Hiện có một loại: bị chó cắn.
/// Bị cắn thì chỉ báo ra ngoài, việc hiện panel End Game do GameFlowManager lo.
/// </summary>
public class PlayerReceiver : ObjReceiver
{
    public PlayerCtrl PlayerCtrl => this._ObjCtrl as PlayerCtrl;

    public static event Action<DogObjCtrl> OnBitten;

    [Tooltip("Vừa được tiêm xong thì trong chừng này giây chó cắn không tính")]
    [SerializeField] protected float _ProtectTime = 3f;

    private float _ProtectUntil;
    public bool IsProtected => Time.time < this._ProtectUntil || HideSpot.IsHidden;

    public virtual void StartProtect() => this._ProtectUntil = Time.time + this._ProtectTime;

    protected override void OnReceive(ObjInteraction sender)
    {
        DogBiteInteraction bite = sender as DogBiteInteraction;

        if (bite == null || this.IsProtected) return;

        OnBitten?.Invoke(bite.DogObjCtrl);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => OnBitten = null;
}
