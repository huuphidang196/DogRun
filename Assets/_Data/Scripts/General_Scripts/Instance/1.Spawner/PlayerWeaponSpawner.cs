using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerWeaponSpawner : Spawner<PlayerWeaponSpawner>
{
    [SerializeField] protected ItemType _CurrentThrowItem;
    public ItemType CurrentThrowItem => this._CurrentThrowItem;

    public virtual Transform GetObjectSpawnThrow()
    {
        if (this._CurrentThrowItem == ItemType.None) return null;

        string itemName = this._CurrentThrowItem.ToString();
        Transform obj = this.GetObjectSpawn(itemName);

        // SpawnObject nối thêm "_số" mỗi lần dùng lại, không trả về tên gốc thì tên cứ dài mãi
        if (obj != null) obj.name = itemName;

        return obj;
    }

    // Vật ném cần biết trả về đâu ngay khi vừa bật lên (đồng hồ tự tắt chạy từ OnEnable)
    public override void SpawnObject(Transform obj, Vector2 pos)
    {
        ObjCtrl objCtrl = obj != null ? obj.GetComponent<ObjCtrl>() : null;

        if (objCtrl != null && objCtrl.ObjDespawnAbstract != null)
            objCtrl.ObjDespawnAbstract.SetSpawner(this);

        base.SpawnObject(obj, pos);
    }

    public void SelectThrowItem(ItemType type)
    {
        _CurrentThrowItem = type;
    }

}
public interface IDespawnable
{
    void DespawnObject(Transform obj);
}