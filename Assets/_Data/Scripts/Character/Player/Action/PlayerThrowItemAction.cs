using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerThrowItemAction : PlayerActionManagerAbstract, IPlayerAction
{
    public PlayerActionType PlayerActionType => PlayerActionType.Throw;

    [SerializeField] protected Transform _Point_Throw;

    [SerializeField] protected float _Speed_Throw = 15f;
    [SerializeField] protected bool isThrown = false;

    [Header("Banana")]
    [Tooltip("Chuối rơi cách người chừng này unit")]
    [SerializeField] protected float _Banana_Distance = 2.3f;
    [Tooltip("Có chó trong khoảng này thì thả chuối về phía nó, không thì thả ra trước mặt")]
    [SerializeField] protected float _Banana_AimDistance = 10f;
    [SerializeField] protected float _Banana_Speed = 6.5f;

    protected override void OnEnable()
    {
        base.OnEnable();

        if (this._PlayerActionManager.PlayerCtrl.PlayerModel != null)
        {
            this._PlayerActionManager.PlayerCtrl.PlayerModel.OnThrowStart += this.HandleThrowStart;
            this._PlayerActionManager.PlayerCtrl.PlayerModel.OnThrowRelease += this.HandleThrowRelease;
            this._PlayerActionManager.PlayerCtrl.PlayerModel.OnThrowAnimationEnd += this.OnThrowAnimationJustFinished;
        }
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        if (this._PlayerActionManager.PlayerCtrl.PlayerModel != null)
        {
            this._PlayerActionManager.PlayerCtrl.PlayerModel.OnThrowStart -= this.HandleThrowStart;
            this._PlayerActionManager.PlayerCtrl.PlayerModel.OnThrowRelease -= this.HandleThrowRelease;
            this._PlayerActionManager.PlayerCtrl.PlayerModel.OnThrowAnimationEnd -= this.OnThrowAnimationJustFinished;
        }
    }

    protected override void LoadComponents()
    {
        base.LoadComponents();

        this.LoadPointThrow();
    }

    protected virtual void LoadPointThrow()
    {
        if (this._Point_Throw != null) return;

        this._Point_Throw = transform.Find("Point_Throw");
    }

    protected virtual void HandleThrowStart()
    {
        ThrowTarget aim = this.FindAim();

        if (aim != null)
        {
            this._PlayerActionManager.PlayerCtrl.PlayerModel.FaceTarget(aim.Point);
            return;
        }

        Transform nearestDog = DogSpawner.Instance.GetDogNearestPlayer();
        if (nearestDog != null)
        {
            this._PlayerActionManager.PlayerCtrl.PlayerModel.FaceTarget(nearestDog.position); // 👉 dùng hàm mới, nhất quán với cơ chế flip gốc
        }
    }

    public bool CanExecute()
    {
        return !this.isThrown;
    }

    // Bấm nút: chỉ ghi nhận. Vật rời tay ở HandleThrowRelease, khi tay đã vung tới trước
    public void Execute()
    {
        if (this.isThrown) return;

        this.isThrown = true;
    }

    protected virtual void HandleThrowRelease()
    {
        if (!this.isThrown) return;

        this.Throw();
    }

    protected virtual void Throw()
    {
        ItemType item = PlayerWeaponSpawner.Instance.CurrentThrowItem;

        Transform objThrown = PlayerWeaponSpawner.Instance.GetObjectSpawnThrow();

        if (objThrown == null) return;

        ItemThrowableCtrl throwableCtrl = objThrown.GetComponent<ItemThrowableCtrl>();

        if (throwableCtrl == null) return;

        // Object gốc xuất phát ngang thân người, hình được nâng lên đúng độ cao bàn tay
        Vector2 body = this.PlayerCtrl.transform.position;
        Vector2 hand = this._Point_Throw.position;
        Vector2 start = new Vector2(hand.x, body.y);

        PlayerWeaponSpawner.Instance.SpawnObject(objThrown, start);

        bool isBanana = item == ItemType.Banana || item == ItemType.Bone;

        throwableCtrl.ItemThrowableInputMovement.SetSpeedThrowOverall(
            isBanana ? this._Banana_Speed : this._Speed_Throw);

        Transform follow = null;
        Vector2 target = isBanana
            ? this.GetBananaTarget(body)
            : this.GetSlipperTarget(start, throwableCtrl.ItemThrowableInputMovement.MaxDistance, out follow);

        if (item == ItemType.RattleDrum)
        {
            follow = null;
            target = this.GetDrumTarget(body);
        }

        // Có quả cầu trên mái, chim sẻ, gà chọi... ở gần hơn chó thì nhắm vào đó
        ThrowTarget aim = item == ItemType.Slipper ? this.FindAim() : null;

        if (aim != null)
        {
            target = aim.Point;
            follow = aim.IsHigh ? null : aim.transform;
        }

        throwableCtrl.Launch(target, follow, hand.y - body.y);
        if (throwableCtrl.ItemThrowableInteraction != null) throwableCtrl.ItemThrowableInteraction.Aim = aim;
    }

    // =========================================================
    // ĐÍCH NÉM
    // =========================================================

    // Mục tiêu không phải chó đang ở gần. Có con chó ở gần hơn thì ưu tiên con chó
    protected virtual ThrowTarget FindAim()
    {
        if (PlayerWeaponSpawner.Instance.CurrentThrowItem != ItemType.Slipper) return null;

        Vector2 body = this.PlayerCtrl.transform.position;
        ThrowTarget target = ThrowTarget.FindNearest(body, 12f);
        if (target == null) return null;

        bool isDogDangerous = AreaManager.Instance == null || !AreaManager.Instance.IsPeaceful || DogHunger.IsActive;
        Transform dog = isDogDangerous ? DogSpawner.Instance.GetDogNearestPlayer() : null;
        return dog != null && Vector2.Distance(dog.position, body) < Vector2.Distance(target.Point, body) ? null : target;
    }

    // Trống bỏi: ném thật xa về phía sau lưng con chó gần nhất, để nó quay lại tìm
    protected virtual Vector2 GetDrumTarget(Vector2 body)
    {
        Transform dog = DogSpawner.Instance.GetDogNearestPlayer();
        Vector2 direction = dog != null && Vector2.Distance(dog.position, body) < 14f
            ? ((Vector2)dog.position - body).normalized
            : this.GetFacingDirection();

        return body + direction * 11f;
    }

    // Dép: nhắm con chó gần nhất. Chó ở xa hoặc ngoài màn hình thì vẫn ném về phía nó nhưng không đuổi theo,
    // dép rơi giữa đường hoặc bay khỏi màn hình rồi biến mất
    protected virtual Vector2 GetSlipperTarget(Vector2 start, float maxDistance, out Transform follow)
    {
        follow = null;

        Transform dog = DogSpawner.Instance.GetDogNearestPlayer();

        if (dog == null) return start + this.GetFacingDirection() * maxDistance * .6f;

        Vector2 position = dog.position;

        if (this.IsOnScreen(position) && Vector2.Distance(start, position) <= maxDistance)
            follow = dog;

        return position;
    }

    // Chuối: thả xuống ngay gần chân, về phía con chó đang tới để nó giẫm phải
    protected virtual Vector2 GetBananaTarget(Vector2 body)
    {
        Vector2 direction = this.GetFacingDirection();
        float distance = this._Banana_Distance;

        Transform dog = DogSpawner.Instance.GetDogNearestPlayer();

        if (dog != null)
        {
            Vector2 toDog = (Vector2)dog.position - body;
            float dogDistance = toDog.magnitude;

            if (dogDistance > .1f && dogDistance <= this._Banana_AimDistance)
            {
                direction = toDog / dogDistance;
                distance = Mathf.Clamp(dogDistance, .8f, this._Banana_Distance);
            }
        }

        return body + direction * distance;
    }

    protected virtual Vector2 GetFacingDirection() =>
        this.PlayerCtrl.PlayerModel.transform.localScale.x < 0f ? Vector2.left : Vector2.right;

    protected virtual bool IsOnScreen(Vector2 position)
    {
        Camera view = Camera.main;

        if (view == null) return true;

        Vector3 point = view.WorldToViewportPoint(position);

        return point.x >= 0f && point.x <= 1f && point.y >= 0f && point.y <= 1f;
    }

    // Gọi hàm này khi animation throw kết thúc (qua Animation Event)
    // hoặc dùng Invoke/coroutine nếu không có animation event
    public void OnThrowAnimationJustFinished()
    {
        this.isThrown = false;
    }

}
