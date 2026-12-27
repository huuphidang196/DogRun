
using UnityEngine;

public class DogReceiver : ObjReceiver
{
    public DogObjCtrl DogCtrl => this._ObjCtrl as DogObjCtrl;

    [SerializeField]
    protected bool isStun = false;

    public bool IsStun => this.isStun;

    /// <summary>Đang gặm xương: đứng yên như lúc choáng nhưng vẻ mặt vui vẻ, lâu ChewTime giây.</summary>
    public bool IsChewing { get; private set; }
    public float ChewTime { get; private set; }

    public virtual void StartChew(float time)
    {
        this.IsChewing = true;
        this.ChewTime = time;
    }

    protected override void OnReceive(ObjInteraction sender)
    {
        if (this.isStun) return;

        DogJumpingAbility jumpingAbility = this.DogCtrl.DogAbilityBase as DogJumpingAbility;

        if (jumpingAbility != null &&
            jumpingAbility.ShouldIgnoreStun(sender))
        {
            return;
        }

        this.IsItemThrowable(sender);
    }

    private bool IsItemThrowable(ObjInteraction sender)
    {
        ItemThrowableInteraction item =
            sender as ItemThrowableInteraction;

        if (item == null) return false;

        this.isStun = true;

       // Debug.Log("Stun");

        return true;
    }

    public virtual void ExitStunState()
    {
        this.isStun = false;
        this.IsChewing = false;
    }
}
