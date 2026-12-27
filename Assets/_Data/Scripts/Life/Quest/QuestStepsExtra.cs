using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bưng nhiều chuyến: lấy một món ở Points[0], đem tới một chỗ còn trống rồi quay lại lấy món kế, đủ Count thì xong.
/// IsSmell: chó hóng mùi chạy theo, bị đuổi kịp thì mất món đang bưng và mất sao, việc vẫn làm tiếp.
/// </summary>
public class ShuttleStep : QuestStepRunner
{
    private const float PICK_RADIUS = 1.5f;
    private const float PUT_RADIUS = 1.7f;

    private readonly List<Vector2> _Left = new List<Vector2>();
    private readonly List<GameObject> _Rings = new List<GameObject>();
    private WorldItem _Stock;
    private bool _IsHolding;
    private int _Placed;

    private Vector2 Source => this.Step.Points[0];
    private int Goal => Mathf.Min(this.Step.Count, this.Step.Points.Count - 1);

    public override float MarkerHeight => 1.9f;
    public override string Progress => this._Placed + "/" + this.Goal + (this.HasTimeLimit ? "   " + FormatTime(this.TimeLeft) : "");

    public override void Enter()
    {
        for (int i = 1; i < this.Step.Points.Count; i++)
        {
            this._Left.Add(this.Step.Points[i]);
            Sprite ring = LifeArt.Asset != null ? LifeArt.Asset.Ring : null;
            this._Rings.Add(this.Keep(WorldProp.Flat("Cho_Dat", ring, Foot(this.Step.Points[i]), 1.7f).transform.parent.gameObject));
        }

        this.ShowStock();
        if (this.Step.IsSmell) DogHunger.Begin(this.HandleStolen);
    }

    protected virtual void ShowStock()
    {
        if (this._Placed + (this._IsHolding ? 1 : 0) >= this.Goal) return;
        this._Stock = WorldItem.Create(this.Step.Sprite, Foot(this.Source), this.Step.Height);
        this.Keep(this._Stock.gameObject);
    }

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);

        if (!this._IsHolding)
        {
            if (IsNear(this.Source, PICK_RADIUS)) this.Take();
        }
        else
        {
            for (int i = 0; i < this._Left.Count; i++)
            {
                if (!IsNear(this._Left[i], PUT_RADIUS)) continue;
                this.Put(i);
                break;
            }
        }

        if (this._Placed >= this.Goal) this.IsDone = true;
        else this.CheckTimeOut("quest.fail.late");
    }

    protected virtual void Take()
    {
        this._IsHolding = true;
        if (this._Stock != null) this._Stock.Take();
        QuestManager.Instance.PlayerCarry.Carry(this.Step.Sprite, this.Step.Height, this.Step.IsHeavy ? .7f : .92f);
        this.ShowStock();
        Objective.Notify();
    }

    protected virtual void Put(int index)
    {
        SpriteRenderer placed = WorldProp.Upright("Da_Dat", this.Step.Sprite, Foot(this._Left[index]) + Vector2.up * .25f, this.Step.Height);
        this.Run.Props.Add(placed.transform.parent.gameObject);

        Object.Destroy(this._Rings[index]);
        this._Rings.RemoveAt(index);
        this._Left.RemoveAt(index);
        this._IsHolding = false;
        this._Placed++;

        QuestManager.Instance.PlayerCarry.Drop();
        PuffFx.Play(placed.transform.position, "ui_sao", .3f);
        AudioManager.Play(SoundId.PLACE);
        Objective.Notify();
    }

    protected virtual void HandleStolen()
    {
        if (this._IsHolding)
        {
            this._IsHolding = false;
            this.Run.Fails++;
            QuestManager.Instance.PlayerCarry.Drop();
            UIToast.ShowKey("quest.tray");
            this.ShowStock();
            Objective.Notify();
        }

        DogHunger.Begin(this.HandleStolen);
    }

    public override void Exit()
    {
        base.Exit();
        if (this.Step.IsSmell) DogHunger.End();
        if (this._IsHolding) QuestManager.Instance.PlayerCarry.Drop();
    }

    public override bool TryGetTarget(out Vector2 position)
    {
        position = this.Source;
        if (!this._IsHolding) return true;

        float best = float.MaxValue;
        foreach (Vector2 point in this._Left)
        {
            float distance = (point - Player).sqrMagnitude;
            if (distance >= best) continue;
            best = distance;
            position = point;
        }

        return true;
    }
}

/// <summary>
/// Tìm Count con vật đang kêu trong các chỗ Points. Mũi tên chỉ loé lên theo tiếng kêu, tới gần thì hiện hẳn.
/// </summary>
public class ListenStep : QuestStepRunner
{
    private const float CALL_TIME = 4f;
    private const float SHOW_TIME = 1.6f;
    private const float SEE_DISTANCE = 7f;

    private readonly List<ActorView> _Views = new List<ActorView>();
    private float _CallTimer = 1.2f;
    private float _ShowTimer;
    private int _Got;

    public override float MarkerHeight => 1.6f;
    public override string Progress => this._Got + "/" + this.Step.Count + (this.HasTimeLimit ? "   " + FormatTime(this.TimeLeft) : "");

    public override void Enter()
    {
        List<Vector2> points = new List<Vector2>(this.Step.Points);
        while (points.Count > this.Step.Count) points.RemoveAt(Random.Range(0, points.Count));

        foreach (Vector2 point in points)
        {
            ActorView view = ActorView.Create(LifeArt.Actor(this.Step.Actor), Foot(point));
            this._Views.Add(view);
            this.Keep(view.gameObject);
        }
    }

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);
        this._ShowTimer -= deltaTime;
        this._CallTimer -= deltaTime;

        ActorView nearest = this.GetNearest(out float distance);
        if (nearest == null) { this.IsDone = true; return; }

        if (this._CallTimer <= 0f)
        {
            this._CallTimer = CALL_TIME;
            this._ShowTimer = SHOW_TIME;
            AudioManager.PlayAt(string.IsNullOrEmpty(this.Step.Sound) ? SoundId.PUPPY : this.Step.Sound, nearest.transform.position, 9f, 70f);
            SpeechBubble.Say(nearest.transform, nearest.Actor.Height + .3f, LanguageManager.Get("say.cry." + this.Step.Actor), 1.4f);
        }

        if (distance < 1.35f) this.Find(nearest);
        else this.CheckTimeOut("quest.fail.late");
    }

    protected virtual void Find(ActorView view)
    {
        this.Run.FoundFoot = view.transform.position;
        this._Views.Remove(view);
        this._Got++;
        this._CallTimer = .8f;

        PuffFx.Play((Vector2)view.transform.position + Vector2.up * .5f, "ui_tim", .4f);
        AudioManager.Play(SoundId.POP);
        Object.Destroy(view.gameObject);
        Objective.Notify();
        if (this._Views.Count == 0) this.IsDone = true;
    }

    protected virtual ActorView GetNearest(out float distance)
    {
        ActorView best = null;
        distance = float.MaxValue;

        foreach (ActorView view in this._Views)
        {
            float now = Vector2.Distance(view.transform.position, WorldProp.PlayerFoot);
            if (now >= distance) continue;
            distance = now;
            best = view;
        }

        return best;
    }

    public override bool TryGetTarget(out Vector2 position)
    {
        ActorView nearest = this.GetNearest(out float distance);
        position = nearest != null ? (Vector2)nearest.transform.position + Vector2.up * WorldProp.PLAYER_FEET : this.Step.Position;
        return nearest != null && (this._ShowTimer > 0f || distance < SEE_DISTANCE);
    }
}

/// <summary>Đào ở các chỗ đất ẩm Points: đứng yên chừng một giây là xong một chỗ.</summary>
public class DigStep : QuestStepRunner
{
    private const float DIG_TIME = 1.3f;
    private const float DIG_RADIUS = 1.3f;
    private const float HIT_TIME = .43f;

    private readonly List<SpriteRenderer> _Spots = new List<SpriteRenderer>();
    private readonly List<Vector2> _Left = new List<Vector2>();
    private float _Dug;
    private float _HitTimer;
    private int _Got;

    public override float MarkerHeight => 1.5f;
    public override string Progress => this._Got + "/" + this.Step.Points.Count + (this.HasTimeLimit ? "   " + FormatTime(this.TimeLeft) : "");
    public override float Bar => this._Dug > 0f ? this._Dug : base.Bar;

    public override void Enter()
    {
        this._Left.AddRange(this.Step.Points);
        foreach (Vector2 point in this._Left)
        {
            SpriteRenderer view = WorldProp.Flat("Dat_Am", LifeArt.Sprite("dat_am"), Foot(point), 1.9f);
            this._Spots.Add(view);
            this.Keep(view.transform.parent.gameObject);
        }
    }

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);

        int index = this._Left.FindIndex(x => IsNear(x, DIG_RADIUS));
        if (index < 0 || PlayerNoise.Level > .05f) this._Dug = Mathf.Max(0f, this._Dug - deltaTime * 2f);
        else this.Dig(index, deltaTime);

        if (this._Left.Count == 0) this.IsDone = true;
        else this.CheckTimeOut("quest.fail.late");
    }

    protected virtual void Dig(int index, float deltaTime)
    {
        this._Dug += deltaTime / DIG_TIME;
        this._HitTimer -= deltaTime;

        if (this._HitTimer <= 0f)
        {
            this._HitTimer = HIT_TIME;
            AudioManager.Play(SoundId.DIG);
            PuffFx.Play(Foot(this._Left[index]) + Vector2.up * .3f, "lon_bui", .3f);
        }

        if (this._Dug < 1f) return;

        this._Dug = 0f;
        this._Spots[index].sprite = LifeArt.Sprite("dat_am_giun");
        this._Spots.RemoveAt(index);
        this._Left.RemoveAt(index);
        this._Got++;
        AudioManager.Play(SoundId.POP);
        Objective.Notify();
    }

    public override bool TryGetTarget(out Vector2 position)
    {
        position = this.Step.Position;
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

/// <summary>Chọi dế: hai con húc nhau trên mặt đất, bấm nút thật nhanh để khều con của mình đẩy lui con kia.</summary>
public class DuelStep : QuestStepRunner
{
    private const float POKE = .062f;
    private const float RIVAL_FORCE = .19f;
    private const float RIVAL_MORE = .012f;     // càng lâu con kia càng hăng

    private ActorView _Mine;
    private ActorView _Rival;
    private Interactable _Button;
    private float _Push = .5f;
    private float _Shake;
    private bool _IsStarted;

    public override float MarkerHeight => 1.7f;
    public override float Bar => this._IsStarted ? this._Push : -1f;
    public override string Progress => null;

    public override void Enter()
    {
        this._Mine = this.AddCricket("de", 1f);
        this._Rival = this.AddCricket("de_dich", -1f);

        GameObject root = this.Keep(new GameObject("Nut_Khieu_De"));
        root.transform.position = this.Step.Position;
        this._Button = root.AddComponent<Interactable>();
        this._Button.SetUp("act.poke", this.Step.Sprite, 3.4f, Vector2.zero, 60);
        this._Button.IsRepeat = true;
        this._Button.Condition = () => this._IsStarted && !this.IsDone;
        this._Button.OnUsed += this.Poke;
        this.Move();
    }

    protected virtual ActorView AddCricket(string id, float face)
    {
        ActorView view = ActorView.Create(LifeArt.Actor(id), Foot(this.Step.Position));
        view.Face(face);
        this.Keep(view.gameObject);
        return view;
    }

    protected virtual void Poke()
    {
        this._Push += POKE;
        this._Shake = .16f;
        AudioManager.Play(SoundId.STICK);
        if (Random.value < .4f) PuffFx.Play((Vector2)this._Rival.transform.position + Vector2.up * .4f, "lon_bui", .22f);
    }

    public override void Tick(float deltaTime)
    {
        if (!this._IsStarted)
        {
            if (!IsNear(this.Step.Position, this.Step.Radius)) return;
            this._IsStarted = true;
            UIToast.ShowKey("quest.duel");
            Objective.Notify();
        }

        base.Tick(deltaTime);
        this._Shake = Mathf.Max(0f, this._Shake - deltaTime);
        this._Push -= (RIVAL_FORCE + RIVAL_MORE * this._Timer) * deltaTime;
        this.Move();

        if (this._Push >= 1f) this.IsDone = true;
        else if (this._Push <= 0f) this.FailKey = "quest.fail.duel";
    }

    protected virtual void Move()
    {
        Vector2 center = Foot(this.Step.Position) + Vector2.right * (this._Push - .5f) * 2.4f;
        float jitter = Mathf.Sin(Time.time * 34f) * (.02f + this._Shake * .3f);
        this._Mine.transform.position = new Vector3(center.x - .62f + jitter, center.y, WorldProp.FOOT);
        this._Rival.transform.position = new Vector3(center.x + .62f + jitter, center.y, WorldProp.FOOT);

        // Khung 0: xông tới, khung 1: mệt lử
        this._Mine.ShowSpecial(this._Push <= 0f ? 1 : 0, 2f);
        this._Rival.ShowSpecial(this._Push >= 1f ? 1 : 0, 2f);
    }
}

/// <summary>Chạy tới một chỗ, những ai có tên trong Actor cùng chạy theo sau: cả làng ra ga đón bố.</summary>
public class CrowdStep : ReachStep
{
    private const float SPEED = 8.4f;

    public override void Enter()
    {
        string[] ids = this.Step.Actor.Split(',');
        Vector2 player = WorldProp.PlayerFoot;

        for (int i = 0; i < ids.Length; i++)
        {
            string id = ids[i];
            if (id.StartsWith("cho_") && CompanionManager.IsCompanion(id.Substring(4))) continue;

            // Từ ngoài khung hình ùa vào
            Vector2 want = player + (Vector2)(Quaternion.Euler(0f, 0f, i * 137f) * Vector2.right) * (12f + i * .8f);
            Vector2 foot = PathWalker.TryGetWalkable(want, 9f, out Vector2 point) ? point : player;

            FollowerNpc npc = FollowerNpc.Create(LifeArt.Actor(id), foot, SPEED);
            npc.IsLoyal = true;
            npc.KeepDistance = 1.7f + i * .62f;
            this.Keep(npc.gameObject);
        }
    }
}
