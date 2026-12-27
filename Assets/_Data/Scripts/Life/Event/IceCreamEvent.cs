using System.Collections.Generic;
using UnityEngine;

/// <summary>Xe kem chạy qua làng: đuổi kịp thì đổi một chiếc dép cũ lấy que kem, ăn xong chạy nhanh một phút.</summary>
public class IceCreamEvent : SurpriseEvent
{
    [SerializeField] protected float _BikeSpeed = 5.6f;
    [SerializeField] protected float _BoostFactor = 1.22f;
    [SerializeField] protected float _BoostTime = 60f;
    [Tooltip("Xe kem chạy qua các ngã đường này")]
    [SerializeField] protected List<Vector2> _Roads = new List<Vector2>();

    private ActorView _Bike;
    private PathWalker _Walker;
    private float _BellTimer;

    public override void Begin()
    {
        base.Begin();

        // Xuất hiện ở ngã đường cách Tí vừa phải để kịp thấy và đuổi theo
        Vector2 player = WorldProp.PlayerPosition;
        Vector2 start = this._Roads[0];
        float best = float.MaxValue;
        foreach (Vector2 road in this._Roads)
        {
            float score = Mathf.Abs(Vector2.Distance(road, player) - 14f);
            if (score >= best) continue;
            best = score;
            start = road;
        }

        this._Bike = ActorView.Create(LifeArt.Actor("xe_kem"), start + Vector2.down * WorldProp.PLAYER_FEET, null, "Xe_Kem_Chay");
        this._Walker = this._Bike.gameObject.AddComponent<PathWalker>();
        this._Walker.MoveSpeed = this._BikeSpeed;
        this._BellTimer = 0f;
        this.Keep(this._Bike.gameObject);
    }

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);

        this._BellTimer -= deltaTime;
        if (this._BellTimer <= 0f)
        {
            this._BellTimer = 2.6f;
            AudioManager.PlayFollow(SoundId.BELL_BIKE, this._Bike.transform, 8f, 34f);
        }

        Vector2 foot = this._Bike.transform.position;
        float distance = Vector2.Distance(foot, WorldProp.PlayerFoot);
        this._Walker.MoveSpeed = this._BikeSpeed * Mathf.Lerp(.72f, 1f, distance / 12f);

        if (this._Walker.IsArrived) this._Walker.GoTo(this._Roads[Random.Range(0, this._Roads.Count)] + Vector2.down * WorldProp.PLAYER_FEET);
        if (distance > 1.7f) return;

        PlayerInventory inventory = PlayerCtrl.Instance.PlayerInventory;
        if (inventory.GetAmount(ItemType.Slipper) > 0) inventory.RemoveItem(ItemType.Slipper, 1);

        PlayerBuff.Boost(this._BoostFactor, this._BoostTime);
        PuffFx.Play(foot + Vector2.up * 1.2f, "ic_kem", .6f);
        this.Win();
    }

    public override bool TryGetTarget(out Vector2 position)
    {
        position = this._Bike != null ? (Vector2)this._Bike.transform.position + Vector2.up * WorldProp.PLAYER_FEET : Vector2.zero;
        return this._Bike != null;
    }
}
