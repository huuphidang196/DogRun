
using UnityEngine;

public class DogSpawner : Spawner<DogSpawner>
{
    [Header("Spawn Config")]
    public int Max_Dog_Spawned = 5;

    [SerializeField] private float _MaxNearestDistance = 1.5f;
    [SerializeField] private int _MaxSpawnAttempts = 30;

    protected override void Start()
    {
        base.Start();

     //   InvokeRepeating(nameof(SpawnDog), 0f, 10f);
    }

    // =========================================================
    // SPAWN DOG
    // =========================================================

    private void SpawnDog()
    {
        // Kiểm tra số lượng chó hiện tại trong Holder
        if (this._Holder.childCount >= this.Max_Dog_Spawned)
            return;

        string nameDog = "Dog_Clever";

        // Thử tìm vị trí sinh hợp lệ
        for (int i = 0; i < this._MaxSpawnAttempts; i++)
        {
            // 1. Lấy vị trí ngẫu nhiên trong PatrolArea
            if (!InputManagerInstance.Instance.TryGetRandomPointInPatrolArea(
                out Vector2 candidate))
            {
                continue;
            }

            // 2. Tìm Walkable Node gần nhất
            if (!DogPathValidator.TryGetWalkablePoint(
                candidate,
                this._MaxNearestDistance,
                out Vector2 spawnPosition))
            {
                continue;
            }

            // 3. Kiểm tra vị trí sau khi hiệu chỉnh vẫn nằm trong PatrolArea
            if (!InputManagerInstance.Instance.CheckInsidePatrolArea(spawnPosition))
                continue;

            // 4. Sinh chó bằng SpawnObject của Spawner
            Transform dog = this.SpawnObject(nameDog, spawnPosition);

            if (dog == null)
                return;

            // 5. Lấy DogObjCtrl
            DogObjCtrl dogObjCtrl = dog.GetComponent<DogObjCtrl>();

            if (dogObjCtrl == null)
                return;

            // Sorting Order giữ như trong prefab: chó phải cùng order với cây, nhà, người
            // thì đi ra sau mới bị che. Mỗi con một order riêng là nó đè lên mọi thứ.

            return;
        }

        Debug.LogWarning(
            $"[{nameof(DogSpawner)}] Cannot find valid spawn position after {this._MaxSpawnAttempts} attempts.",
            this
        );
    }

    // =========================================================
    // GET NEAREST DOG
    // =========================================================

    public Transform GetDogNearestPlayer()
    {
        if (this._Holder == null || this._Holder.childCount == 0)
            return null;

        Vector2 playerPosition = PlayerCtrl.Instance.transform.position;

        Transform nearestDog = null;
        float minDistanceSqr = float.MaxValue;

        // Duyệt toàn bộ chó đang được quản lý bởi Holder
        for (int i = 0; i < this._Holder.childCount; i++)
        {
            Transform dog = this._Holder.GetChild(i);

            // Bỏ qua chó không hoạt động
            if (!dog.gameObject.activeInHierarchy)
                continue;

            float distanceSqr =
                ((Vector2)dog.position - playerPosition).sqrMagnitude;

            if (distanceSqr >= minDistanceSqr)
                continue;

            minDistanceSqr = distanceSqr;
            nearestDog = dog;
        }

        return nearestDog;
    }
}
