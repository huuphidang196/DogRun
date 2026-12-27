using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ItemThrowableCtrl : ObjCtrl
{
    public ItemThrowableInputMovement ItemThrowableInputMovement => this._ObjInputMovement as ItemThrowableInputMovement;

    // Object cũ chưa gắn ItemThrowableModel thì để trống: vẫn ném được, chỉ không có hiệu ứng
    public ItemThrowableModel ItemThrowableModel => this._ObjModel as ItemThrowableModel;

    [SerializeField] protected ItemData _ItemData;

    [SerializeField] protected ItemThrowableDespawn _ItemThrowableDespawn;
    public ItemThrowableDespawn ItemThrowableDespawn => this._ItemThrowableDespawn;
    [SerializeField]
    protected ItemThrowableInteraction _ItemThrowableInteraction;
    public ItemThrowableInteraction ItemThrowableInteraction => this._ItemThrowableInteraction;

    protected override void LoadComponents()
    {
        base.LoadComponents();

        this.LoadItemData();
        this.LoadItemThrowableDespawn();
        this.LoadItemThrowableInteraction();
    }

    protected virtual void LoadItemThrowableInteraction()
    {
        if (this._ItemThrowableInteraction != null) return;

        this._ItemThrowableInteraction = GetComponentInChildren<ItemThrowableInteraction>();
    }

    protected virtual void LoadItemData()
    {
        if (this._ItemData.Amount != 0) return;

        ItemDefinition definition = Resources.Load<ItemDefinition>("SO/Item/" + this.gameObject.name);
        this._ItemData = new ItemData(definition, 1);
    }

    protected virtual void LoadItemThrowableDespawn()
    {
        if (this._ItemThrowableDespawn != null) return;

        this._ItemThrowableDespawn = GetComponentInChildren<ItemThrowableDespawn>();
    }

    /// <summary>
    /// Ném từ vị trí hiện tại tới target. Có follow (con chó đang nhắm) thì vật bay bẻ dần theo nó.
    /// handHeight: bàn tay cao hơn object gốc bao nhiêu.
    /// </summary>
    public virtual void Launch(Vector2 target, Transform follow, float handHeight)
    {
        this.ItemThrowableInputMovement.Launch(target, follow, handHeight);

        if (this.ItemThrowableModel != null) this.ItemThrowableModel.PlayFly();
    }
}
