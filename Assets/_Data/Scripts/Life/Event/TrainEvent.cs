using UnityEngine;

/// <summary>Tàu sắp chạy qua: ra ga vẫy tay kịp lúc, hành khách thả xuống một món quà.</summary>
public class TrainEvent : SurpriseEvent
{
    [SerializeField] protected TrainController _Train;
    [SerializeField] protected Vector2 _Point = new Vector2(-104f, 5f);
    [SerializeField] protected float _WaveRadius = 5f;

    public override bool CanStart() => this._Train != null && Vector2.Distance(this._Point, WorldProp.PlayerPosition) < 70f;

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);
        if (Vector2.Distance(this._Point, WorldProp.PlayerPosition) > this._WaveRadius) return;
        if (this._Train.State == TrainState.Waiting) return;

        SpeechBubble.Say(PlayerCtrl.Instance.transform, 1.8f, LanguageManager.Get("event.tau.wave"), 2.4f);
        PlayerInventory inventory = PlayerCtrl.Instance.PlayerInventory;
        inventory.AddItem(ItemType.Banana, 1);
        PuffFx.Play(WorldProp.PlayerFoot + Vector2.up * 1.6f, "ic_qua", .5f);
        this.Win();
    }

    public override bool TryGetTarget(out Vector2 position)
    {
        position = this._Point;
        return true;
    }
}
