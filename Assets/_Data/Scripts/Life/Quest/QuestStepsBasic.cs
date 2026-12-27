using System.Collections.Generic;
using UnityEngine;

/// <summary>Tới gặp ai đó. Lời thoại nằm trong Step.Lines, QuestManager mở khi bước xong.</summary>
public class TalkStep : QuestStepRunner
{
    public override Sprite Icon => this.Step.Sprite != null ? this.Step.Sprite : this.Run.Quest.GiverPortrait != null ? this.Run.Quest.GiverPortrait : base.Icon;
    public override float MarkerHeight => 2.9f;

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);
        if (IsNear(this.Step.Position, this.Step.Radius)) this.IsDone = true;
    }
}

/// <summary>Tới một chỗ, có thể phải kịp giờ.</summary>
public class ReachStep : QuestStepRunner
{
    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);
        if (IsNear(this.Step.Position, this.Step.Radius)) this.IsDone = true;
        else this.CheckTimeOut("quest.fail.late");
    }
}

/// <summary>Nhặt món đồ rồi ôm theo. Có con vật canh thì nhặt lên là chúng nổi giận.</summary>
public class PickStep : QuestStepRunner
{
    private const float PICK_RADIUS = 1.3f;
    private WorldItem _Item;

    public override float MarkerHeight => 1.9f;

    public override void Enter()
    {
        this._Item = WorldItem.Create(this.Step.Sprite, Foot(this.Step.Position), this.Step.Height);
        this.Keep(this._Item.gameObject);

        foreach (QuestGuard guard in this.Step.Guards)
            ChaserSpawner.Spawn(guard, this.Run.Chasers);
    }

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);

        if (!IsNear(this.Step.Position, PICK_RADIUS))
        {
            this.CheckTimeOut("quest.fail.late");
            return;
        }

        this._Item.Take();
        QuestManager.Instance.PlayerCarry.Carry(this.Step.Sprite, this.Step.Height, this.Step.IsHeavy ? .7f : 0f);
        AudioManager.Play(SoundId.JINGLE_PICK);

        if (this.Run.Chasers.Count > 0)
        {
            foreach (Chaser chaser in this.Run.Chasers) chaser.Alert();
            UIToast.ShowKey("quest.run");
        }

        this.IsDone = true;
    }
}

/// <summary>
/// Đem món đang ôm tới chỗ nhận. IsHot: hết giờ thì nguội. IsSpill: chạy là sánh nước.
/// IsSmell: chó ngửi thấy mùi thơm thì chạy theo, bị đuổi kịp là mất món.
/// </summary>
public class DeliverStep : QuestStepRunner
{
    private const float SPILL_RUN = .085f;      // chạy: mỗi giây mất chừng này phần nước
    private const float SPILL_TURN = .10f;      // đổi hướng gắt mất thêm

    private float _Water = 1f;
    private Vector2 _LastDirection;

    public override float MarkerHeight => 2.9f;

    public override Sprite Icon => this.Step.IsHot ? LifeArt.Sprite("ui_nong") : base.Icon;

    public override string Progress =>
        this.Step.IsSpill ? Mathf.RoundToInt(this._Water * 100f) + "%" : base.Progress;

    public override float Bar => this.Step.IsSpill ? this._Water : base.Bar;

    public override void Enter()
    {
        PlayerCarry carry = QuestManager.Instance.PlayerCarry;
        if (this.Step.Sprite != null) carry.Carry(this.Step.Sprite, this.Step.Height, this.Step.IsHeavy ? .7f : 0f);

        if (this.Step.IsSmell) DogHunger.Begin(this.HandleStolen);

        foreach (QuestGuard guard in this.Step.Guards)
            ChaserSpawner.Spawn(guard, this.Run.Chasers);
    }

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);
        if (this.Step.IsSpill) this.TickSpill(deltaTime);

        if (IsNear(this.Step.Position, this.Step.Radius))
        {
            QuestManager.Instance.PlayerCarry.Drop();
            this.Run.ClearChasers();
            this.IsDone = true;
            return;
        }

        this.CheckTimeOut(this.Step.IsHot ? "quest.fail.cold" : "quest.fail.late");
    }

    protected virtual void TickSpill(float deltaTime)
    {
        float noise = PlayerNoise.Level;
        if (noise >= 1f) this._Water -= SPILL_RUN * deltaTime;

        Vector2 direction = GameDataManager.Instance.Player_Direction;
        if (direction.sqrMagnitude > .25f)
        {
            if (this._LastDirection != Vector2.zero && Vector2.Angle(direction, this._LastDirection) > 70f) this._Water -= SPILL_TURN;
            this._LastDirection = direction;
        }

        if (this._Water > .15f) return;

        this._Water = 0f;
        this.FailKey = "quest.fail.spill";
    }

    protected virtual void HandleStolen() => QuestManager.Instance.HandleCaught("quest.fail.stolen");

    public override void Exit()
    {
        base.Exit();
        if (this.Step.IsSmell) DogHunger.End();
    }
}

/// <summary>Gom đủ Count món nằm rải ở các điểm. Nhiều điểm hơn Count thì mỗi lần chơi nằm một chỗ khác.</summary>
public class CollectStep : QuestStepRunner
{
    private readonly List<WorldItem> _Items = new List<WorldItem>();
    private readonly List<Vector2> _Stands = new List<Vector2>();    // đứng ở đây là với tới món đồ
    private int _Got;

    // Trốn tìm: món phải tìm là đứa bạn đang nấp, tìm ra thì nó cười rồi chạy đi
    private bool IsKid => this.Step.Actor == "tre";

    public override float MarkerHeight => 1.7f;
    public override string Progress => this._Got + "/" + this.Step.Count + (this.HasTimeLimit ? "   " + FormatTime(this.TimeLeft) : "");

    public override void Enter()
    {
        List<int> order = new List<int>();
        for (int i = 0; i < this.Step.Points.Count; i++) order.Add(i);
        while (order.Count > this.Step.Count) order.RemoveAt(Random.Range(0, order.Count));

        for (int i = 0; i < order.Count; i++)
        {
            Sprite sprite = this.Step.Sprites.Count > 0 ? this.Step.Sprites[i % this.Step.Sprites.Count] : this.Step.Sprite;
            WorldItem item = WorldItem.Create(sprite, this.GetItemFoot(order[i]), this.Step.Height, !this.IsKid);
            this._Items.Add(item);
            this._Stands.Add(this.Step.Points[order[i]]);
            this.Keep(item.gameObject);
        }

        foreach (QuestGuard guard in this.Step.Guards)
            ChaserSpawner.Spawn(guard, this.Run.Chasers);
    }

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);

        for (int i = this._Items.Count - 1; i >= 0; i--)
        {
            WorldItem item = this._Items[i];
            if (!IsNear(this._Stands[i], 1.35f)) continue;

            if (this.IsKid)
            {
                SpeechBubble.Say(item.transform, 2.4f, LanguageManager.Get("say.found" + Random.Range(1, 4)), 1.3f);
                AudioManager.Play(SoundId.POP);
                Object.Destroy(item.gameObject, 1.35f);
            }
            else item.Take();

            this._Items.RemoveAt(i);
            this._Stands.RemoveAt(i);
            this._Got++;
            Objective.Notify();
        }

        if (this._Got >= this.Step.Count || this._Items.Count == 0) this.IsDone = true;
        else this.CheckTimeOut("quest.fail.late");
    }

    public override bool TryGetTarget(out Vector2 position)
    {
        position = Vector2.zero;
        float best = float.MaxValue;

        foreach (Vector2 point in this._Stands)
        {
            float distance = (point - Player).sqrMagnitude;
            if (distance >= best) continue;

            best = distance;
            position = point;
        }

        return best < float.MaxValue;
    }
}

/// <summary>Đặt món đồ vào đủ các chỗ, đi theo thứ tự nào cũng được.</summary>
public class PlaceStep : QuestStepRunner
{
    private readonly List<Vector2> _Left = new List<Vector2>();
    private readonly List<int> _Indexes = new List<int>();     // mỗi chỗ còn lại là điểm thứ mấy trong Points
    private readonly List<GameObject> _Rings = new List<GameObject>();

    public override float MarkerHeight => 1.7f;
    public override string Progress =>
        (this.Step.Points.Count - this._Left.Count) + "/" + this.Step.Points.Count + (this.HasTimeLimit ? "   " + FormatTime(this.TimeLeft) : "");

    public override void Enter()
    {
        this._Left.AddRange(this.Step.Points);
        for (int i = 0; i < this._Left.Count; i++) this._Indexes.Add(i);

        foreach (Vector2 point in this._Left)
        {
            Sprite ring = LifeArt.Asset != null ? LifeArt.Asset.Ring : null;
            this._Rings.Add(this.Keep(WorldProp.Flat("Cho_Dat", ring, Foot(point), 1.7f).transform.parent.gameObject));
        }
    }

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);

        for (int i = this._Left.Count - 1; i >= 0; i--)
        {
            if (!IsNear(this._Left[i], 1.4f)) continue;

            // Đặt xong thì để lại đó tới hết việc (đèn vẫn sáng trước nhà, dép vẫn giữ chỗ)
            this.Run.Props.Add(this.Put(this._Indexes[i]));

            Object.Destroy(this._Rings[i]);
            this._Rings.RemoveAt(i);
            this._Left.RemoveAt(i);
            this._Indexes.RemoveAt(i);

            AudioManager.Play(SoundId.PLACE);
            Objective.Notify();
        }

        if (this._Left.Count == 0) this.IsDone = true;
        else this.CheckTimeOut("quest.fail.late");
    }

    protected virtual GameObject Put(int index)
    {
        // Thuyền giấy thả xuống suối thì không có bóng dưới chân, rồi trôi theo dòng
        bool isFloating = this.Step.Drift != Vector2.zero;
        Vector2 foot = this.GetItemFoot(index);
        if (this.Step.ItemFeet.Count == 0) foot += Vector2.up * .25f;

        SpriteRenderer placed = WorldProp.Upright("Da_Dat", this.Step.Sprite, foot, this.Step.Height, !isFloating);
        if (isFloating) FloatingProp.Add(placed, this.Step.Drift, this.Step.Sprites);
        return placed.transform.parent.gameObject;
    }

    public override bool TryGetTarget(out Vector2 position)
    {
        position = Vector2.zero;
        float best = float.MaxValue;

        foreach (Vector2 point in this._Left)
        {
            float distance = (point - Player).sqrMagnitude;
            if (distance >= best) continue;

            best = distance;
            position = point;
        }

        return best < float.MaxValue;
    }
}

/// <summary>Đem đủ nông sản hoặc cá trong túi tới cho. Chưa đủ thì nhắc còn thiếu bao nhiêu.</summary>
public class GiveStep : QuestStepRunner
{
    private const float WARN_TIME = 4f;
    private float _WarnTimer;

    private int Have => PlayerCtrl.Instance.PlayerInventory.GetAmount(this.Step.Item);

    public override string Progress => Mathf.Min(this.Have, this.Step.Count) + "/" + this.Step.Count;
    public override float MarkerHeight => 2.9f;

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);
        this._WarnTimer -= deltaTime;
        if (!IsNear(this.Step.Position, this.Step.Radius)) return;

        if (this.Have < this.Step.Count)
        {
            if (this._WarnTimer <= 0f) UIToast.Show(string.Format(LanguageManager.Get("quest.need"), this.Step.Count - this.Have, LanguageManager.Get("bag." + this.Step.Item)));
            this._WarnTimer = WARN_TIME;
            return;
        }

        PlayerCtrl.Instance.PlayerInventory.RemoveItem(this.Step.Item, this.Step.Count);
        this.IsDone = true;
    }

    // Chưa đủ thì chỉ về nơi kiếm món đó: ruộng hoặc bến câu
    public override bool TryGetTarget(out Vector2 position)
    {
        position = this.Have >= this.Step.Count || this.Step.Points.Count == 0 ? this.Step.Position : this.Step.Points[0];
        return true;
    }
}

/// <summary>Câu đủ Count con. Actor = "to" thì chỉ tính cá to, Time > 0 là thi với chú Tư.</summary>
public class FishStep : QuestStepRunner
{
    private const float RIVAL_FIRST = 14f;
    private int _Got;
    private int _Rival;
    private float _RivalTimer = RIVAL_FIRST;

    public override string Progress =>
        this.HasTimeLimit ? this._Got + " - " + this._Rival + "   " + FormatTime(this.TimeLeft) : this._Got + "/" + this.Step.Count;

    public override void Enter() => LakeFishingManager.OnCaught += this.HandleCaught;

    public override void Exit()
    {
        base.Exit();
        LakeFishingManager.OnCaught -= this.HandleCaught;
    }

    protected virtual void HandleCaught(FishSO fish, int amount)
    {
        if (this.Step.Actor == "to" && fish.Group == FishGroup.Small) return;

        this._Got += amount;
        Objective.Notify();
        if (!this.HasTimeLimit && this._Got >= this.Step.Count) this.IsDone = true;
    }

    public override void Tick(float deltaTime)
    {
        // Thi câu: chưa ngồi xuống thì chưa tính giờ
        LakeFishingManager lake = AreaManager.Instance.LakeFishingManager;
        if (this.HasTimeLimit && this._Timer <= 0f && !lake.IsAutoFishing) return;

        base.Tick(deltaTime);
        if (!this.HasTimeLimit) return;

        this._RivalTimer -= deltaTime;
        if (this._RivalTimer <= 0f)
        {
            this._Rival += Random.value < .65f ? 1 : 2;
            this._RivalTimer = Random.Range(22f, 34f);
            Objective.Notify();
        }

        if (this.TimeLeft > 0f || lake.IsCatching) return;
        if (this._Got > this._Rival) this.IsDone = true;
        else this.FailKey = "quest.fail.fish";
    }
}

/// <summary>Chơi một trò (tạt lon, ô ăn quan...), đủ Count sao thì qua.</summary>
public class MiniGameStep : QuestStepRunner
{
    private bool _IsOpen;

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);
        if (this._IsOpen || !IsNear(this.Step.Position, this.Step.Radius)) return;

        this._IsOpen = true;
        MiniGameHub.Open(this.Step.Actor, stars =>
        {
            if (stars >= this.Step.Count) this.IsDone = true;
            else this.FailKey = "quest.fail.game";
        });
    }
}

/// <summary>Một lượt bưng bê ở quán của mẹ.</summary>
public class ServeStep : QuestStepRunner
{
    private bool _IsStarted;

    public override string Progress => this._IsStarted ? null : base.Progress;

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);
        if (this._IsStarted || !IsNear(this.Step.Position, this.Step.Radius)) return;

        this._IsStarted = true;
        EateryServe.Instance.Begin(this.Step.Count, isGood =>
        {
            if (isGood) this.IsDone = true;
            else this.FailKey = "quest.fail.serve";
        });
    }

    public override bool TryGetTarget(out Vector2 position)
    {
        if (this._IsStarted && EateryServe.Instance.TryGetTarget(out position)) return true;
        return base.TryGetTarget(out position);
    }

    public override void Exit()
    {
        base.Exit();
        if (this._IsStarted && !this.IsDone) EateryServe.Instance.Cancel();
    }
}
