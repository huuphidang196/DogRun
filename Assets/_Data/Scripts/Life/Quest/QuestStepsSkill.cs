using System.Collections.Generic;
using UnityEngine;

/// <summary>Ném dép trúng đủ Count mục tiêu treo ở các điểm Points. Points là chỗ hình của món đồ hiện trên màn hình.</summary>
public class HitStep : QuestStepRunner
{
    private readonly List<ThrowTarget> _Targets = new List<ThrowTarget>();
    private int _Hit;

    public override float MarkerHeight => 1.2f;
    public override string Progress => this._Hit + "/" + this.Step.Count + (this.HasTimeLimit ? "   " + FormatTime(this.TimeLeft) : "");

    public override void Enter()
    {
        List<Vector2> points = new List<Vector2>(this.Step.Points);
        while (points.Count > this.Step.Count) points.RemoveAt(Random.Range(0, points.Count));

        foreach (Vector2 point in points)
        {
            // Nằm trên cao nên vẽ đè lên mái nhà, cành cây
            GameObject root = new GameObject("Muc_Tieu_Nem");
            root.transform.position = new Vector3(point.x, point.y, -4f);
            SpriteRenderer renderer = WorldProp.AddSprite(root.transform, "Hinh", this.Step.Sprite, WorldProp.UPRIGHT_LAYER, WorldProp.UPRIGHT_ORDER + 1);
            renderer.transform.localScale = Vector3.one * (this.Step.Height / Mathf.Max(.01f, this.Step.Sprite.bounds.size.y));

            ThrowTarget target = root.AddComponent<ThrowTarget>();
            target.SetUp(1f, Vector2.zero, true, 12f);
            target.OnHit += direction => this.HandleHit(target, direction);

            this._Targets.Add(target);
            this.Keep(root);
        }
    }

    protected virtual void HandleHit(ThrowTarget target, Vector2 direction)
    {
        if (!this._Targets.Remove(target)) return;

        this._Hit++;
        PuffFx.Play(target.Point);
        AudioManager.Play(SoundId.STAR);
        FallingItem.Drop(target.gameObject, WorldProp.PlayerFoot);
        Objective.Notify();
    }

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);

        // Hết dép giữa chừng thì cho thêm, không để kẹt
        PlayerInventory inventory = PlayerCtrl.Instance.PlayerInventory;
        if (inventory.GetAmount(ItemType.Slipper) <= 0 && !PlayerCtrl.Instance.PlayerModel.IsThrowing)
        {
            inventory.AddItem(ItemType.Slipper, 2);
            UIToast.ShowKey("quest.slipper");
        }

        if (this._Hit >= this.Step.Count || this._Targets.Count == 0) this.IsDone = true;
        else this.CheckTimeOut("quest.fail.late");
    }

    public override bool TryGetTarget(out Vector2 position)
    {
        position = this.Step.Position;
        if (!IsNear(this.Step.Position, 8f) || this._Targets.Count == 0) return true;

        float best = float.MaxValue;
        foreach (ThrowTarget target in this._Targets)
        {
            float distance = (target.Point - Player).sqrMagnitude;
            if (distance >= best) continue;

            best = distance;
            position = target.Point;
        }

        return true;
    }
}

/// <summary>
/// Giữ một chỗ trong Time giây: chim sẻ sà xuống ăn thóc, chồn rình chuồng gà. Tới gần hoặc ném dép thì chúng bỏ đi.
/// </summary>
public class GuardStep : QuestStepRunner
{
    protected class Thief
    {
        public ActorView View;
        public PathWalker Walker;
        public Vector2 Goal;
        public Vector2 Out;
        public bool IsFlying;
        public bool IsLeaving;
        public float FlyTime;
        public Vector2 From;
    }

    private const float EAT_BIRD = .028f;
    private const float EAT_WEASEL = .10f;

    private readonly List<Thief> _Thieves = new List<Thief>();
    private float _Food = 1f;
    private float _SpawnTimer = 1.5f;
    private bool _IsStarted;

    private bool IsBird => this.Step.Actor == "se";

    public override string Progress => this._IsStarted ? FormatTime(this.TimeLeft) : null;
    public override float Bar => this._IsStarted ? this._Food : -1f;

    public override void Tick(float deltaTime)
    {
        if (!this._IsStarted)
        {
            if (!IsNear(this.Step.Position, this.Step.Radius)) return;
            this._IsStarted = true;
            Objective.Notify();
        }

        base.Tick(deltaTime);

        this._SpawnTimer -= deltaTime;
        if (this._SpawnTimer <= 0f && this._Thieves.Count < this.Step.Count)
        {
            this.Spawn();
            this._SpawnTimer = Mathf.Lerp(2.6f, 1.1f, this._Timer / this.Step.Time);
        }

        for (int i = this._Thieves.Count - 1; i >= 0; i--) this.TickThief(this._Thieves[i], deltaTime);

        if (this._Food <= 0f) this.FailKey = this.IsBird ? "quest.fail.birds" : "quest.fail.weasel";
        else if (this.TimeLeft <= 0f) this.IsDone = true;
    }

    protected virtual void Spawn()
    {
        Vector2 center = Foot(this.Step.Position);
        Vector2 side = Random.insideUnitCircle.normalized;
        if (side == Vector2.zero) side = Vector2.right;

        Thief thief = new Thief { Goal = center + Random.insideUnitCircle * this.Step.Radius * .75f, IsFlying = this.IsBird };
        thief.Out = center + new Vector2(side.x * 13f, Mathf.Abs(side.y) * 6f + 5f);
        thief.From = thief.Out;

        if (!this.IsBird)
        {
            Vector2 want = center + side * 9f;
            thief.Out = PathWalker.TryGetWalkable(want, 6f, out Vector2 point) ? point : center + Vector2.left * 5f;
            thief.From = thief.Out;
        }

        thief.View = ActorView.Create(LifeArt.Actor(this.Step.Actor), thief.From);
        ThrowTarget target = thief.View.gameObject.AddComponent<ThrowTarget>();
        target.SetUp(1.1f, Vector2.up * .3f, this.IsBird, 10f);
        target.Condition = () => !thief.IsLeaving;
        target.OnHit += direction => this.Scare(thief);

        if (!this.IsBird)
        {
            thief.Walker = thief.View.gameObject.AddComponent<PathWalker>();
            thief.Walker.MoveSpeed = 4.4f;
            thief.Walker.GoTo(PathWalker.TryGetWalkable(center, 3f, out Vector2 goal) ? goal : center);
        }

        this._Thieves.Add(thief);
        this.Keep(thief.View.gameObject);
    }

    protected virtual void Scare(Thief thief)
    {
        if (thief.IsLeaving) return;

        thief.IsLeaving = true;
        thief.FlyTime = 0f;
        thief.From = thief.View.transform.position;
        thief.IsFlying = this.IsBird;
        AudioManager.PlayAt(this.IsBird ? SoundId.BIRD : SoundId.WEASEL, thief.From, 6f, 22f);

        if (!this.IsBird)
        {
            thief.Walker.MoveSpeed = 7f;
            thief.Walker.GoTo(thief.Out);
        }
    }

    protected virtual void TickThief(Thief thief, float deltaTime)
    {
        Vector2 foot = thief.View.transform.position;
        if (!thief.IsLeaving && (foot - WorldProp.PlayerFoot).sqrMagnitude < 2.9f && thief.View.Lift < .6f) this.Scare(thief);

        if (this.IsBird)
        {
            if (thief.IsFlying)
            {
                Vector2 to = thief.IsLeaving ? thief.Out : thief.Goal;
                thief.FlyTime += deltaTime / 1.35f;
                float progress = Mathf.Clamp01(thief.FlyTime);
                Vector2 position = Vector2.Lerp(thief.From, to, progress);
                thief.View.transform.position = new Vector3(position.x, position.y, WorldProp.FOOT);
                thief.View.Lift = thief.IsLeaving ? progress * 5f : (1f - progress) * 5f;

                if (progress >= 1f)
                {
                    thief.IsFlying = false;
                    if (thief.IsLeaving) this.Remove(thief);
                }

                return;
            }

            thief.View.PlaySpecial(.3f);
            this._Food -= EAT_BIRD * deltaTime;
            return;
        }

        if (thief.IsLeaving)
        {
            if (thief.Walker.IsArrived) this.Remove(thief);
            return;
        }

        if (!thief.Walker.IsArrived) return;
        thief.View.PlaySpecial(.4f);
        this._Food -= EAT_WEASEL * deltaTime;
    }

    protected virtual void Remove(Thief thief)
    {
        this._Thieves.Remove(thief);
        Object.Destroy(thief.View.gameObject);
    }

    public override bool TryGetTarget(out Vector2 position)
    {
        position = this.Step.Position;
        if (!this._IsStarted) return true;

        float best = float.MaxValue;
        foreach (Thief thief in this._Thieves)
        {
            if (thief.IsLeaving) continue;
            float distance = Vector2.Distance(thief.View.transform.position, WorldProp.PlayerFoot);
            if (distance >= best) continue;

            best = distance;
            position = thief.View.transform.position;
        }

        return true;
    }
}

/// <summary>Đi rón rén qua chỗ có người đang ngủ (Points[0]). Chạy ở gần thì thanh ồn đầy dần, đầy là hỏng.</summary>
public class SneakStep : QuestStepRunner
{
    private const float FILL = .75f;
    private const float COOL = .35f;

    private float _Noise;

    private Vector2 Sleeper => this.Step.Points.Count > 0 ? this.Step.Points[0] : this.Step.Position;

    public override float Bar => 1f - this._Noise;
    public override Sprite Icon => base.Icon;

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);

        float distance = Vector2.Distance(Player, this.Sleeper);
        float near = Mathf.Clamp01(1.25f - distance / 9f);

        if (PlayerNoise.Level >= 1f && near > 0f) this._Noise += FILL * near * deltaTime;
        else this._Noise = Mathf.Max(0f, this._Noise - COOL * deltaTime);

        if (this._Noise >= 1f) this.FailKey = "quest.fail.noise";
        else if (IsNear(this.Step.Position, this.Step.Radius)) this.IsDone = true;
        else this.CheckTimeOut("quest.fail.late");
    }
}

/// <summary>
/// Tới Position mà không để người đang đi lại qua các điểm Points nhìn thấy.
/// Vùng nhìn vẽ thành vệt vàng nhạt trên mặt đất.
/// </summary>
public class AvoidStep : QuestStepRunner
{
    private const float SEE_DISTANCE = 6.5f;
    private const float SEE_ANGLE = 74f;
    private const float SEE_TIME = .45f;

    private ActorView _Watcher;
    private PathWalker _Walker;
    private ViewCone _Cone;
    private Vector2 _Look = Vector2.right;
    private int _Index;
    private float _Seen;

    public override float Bar => 1f - Mathf.Clamp01(this._Seen / SEE_TIME);

    public override void Enter()
    {
        this._Watcher = ActorView.Create(LifeArt.Actor(this.Step.Actor), Foot(this.Step.Points[0]));
        this._Walker = this._Watcher.gameObject.AddComponent<PathWalker>();
        this._Walker.MoveSpeed = 2f;
        this._Cone = ViewCone.Create(this._Watcher.transform, SEE_DISTANCE, SEE_ANGLE);
        this.Keep(this._Watcher.gameObject);
    }

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);

        if (this._Walker.IsArrived)
        {
            this._Index = (this._Index + 1) % this.Step.Points.Count;
            this._Walker.GoTo(Foot(this.Step.Points[this._Index]));
        }

        if (this._Walker.Velocity.sqrMagnitude > .1f) this._Look = Vector2.Lerp(this._Look, this._Walker.Velocity.normalized, 1f - Mathf.Exp(-6f * deltaTime)).normalized;
        this._Cone.SetDirection(this._Look);

        Vector2 toPlayer = WorldProp.PlayerFoot - (Vector2)this._Watcher.transform.position;
        bool isSeen = toPlayer.magnitude < SEE_DISTANCE && Vector2.Angle(this._Look, toPlayer) < SEE_ANGLE * .5f && !this.IsBlocked(toPlayer) && !HideSpot.IsHidden;

        this._Seen = isSeen ? this._Seen + deltaTime : Mathf.Max(0f, this._Seen - deltaTime);
        this._Cone.SetAlert(this._Seen / SEE_TIME);

        if (this._Seen >= SEE_TIME)
        {
            SpeechBubble.Say(this._Watcher.transform, 2.6f, LanguageManager.Get("say.caught"), 2f);
            this.FailKey = "quest.fail.seen";
            return;
        }

        if (IsNear(this.Step.Position, this.Step.Radius)) this.IsDone = true;
    }

    protected virtual bool IsBlocked(Vector2 toPlayer)
    {
        RaycastHit2D hit = Physics2D.Raycast(this._Watcher.transform.position + Vector3.up * .5f, toPlayer.normalized, toPlayer.magnitude - .5f, LayerMask.GetMask("Obstacle"));
        return hit.collider != null && !hit.collider.CompareTag("Grass") && hit.collider.GetComponentInParent<LowCover>() == null;
    }
}

/// <summary>Lần theo dấu chân: đi tới đâu dấu kế tiếp hiện ra tới đó.</summary>
public class TrailStep : QuestStepRunner
{
    private const float PRINT_GAP = 1.1f;
    private const float SHOW_DISTANCE = 6f;

    private readonly List<SpriteRenderer> _Prints = new List<SpriteRenderer>();
    private int _Reached;

    public override float MarkerHeight => .9f;

    public override void Enter()
    {
        Sprite print = this.Step.Sprite != null ? this.Step.Sprite : LifeArt.Sprite("ui_dau_chan");
        List<Vector2> points = new List<Vector2>(this.Step.Points) { this.Step.Position };

        for (int i = 0; i + 1 < points.Count; i++)
        {
            Vector2 from = Foot(points[i]);
            Vector2 to = Foot(points[i + 1]);
            Vector2 direction = (to - from).normalized;
            Vector2 side = new Vector2(-direction.y, direction.x);
            int count = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(from, to) / PRINT_GAP));

            for (int k = 0; k < count; k++)
            {
                SpriteRenderer renderer = WorldProp.Flat("Dau_Chan", print, Vector2.Lerp(from, to, k / (float)count) + side * (k % 2 == 0 ? .16f : -.16f), .5f, 45);
                renderer.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
                renderer.color = new Color(1f, 1f, 1f, 0f);
                this._Prints.Add(renderer);
                this.Keep(renderer.transform.parent.gameObject);
            }
        }
    }

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);

        for (int i = this._Reached; i < this._Prints.Count; i++)
        {
            float distance = Vector2.Distance(this._Prints[i].transform.position, WorldProp.PlayerFoot);
            if (distance < 1.6f) this._Reached = i + 1;
            if (i > this._Reached + 9) break;

            Color color = this._Prints[i].color;
            color.a = Mathf.MoveTowards(color.a, distance < SHOW_DISTANCE ? .9f : 0f, deltaTime * 3f);
            this._Prints[i].color = color;
        }

        if (IsNear(this.Step.Position, this.Step.Radius)) this.IsDone = true;
    }

    // Chỉ chỉ tới dấu kế tiếp, không chỉ thẳng tới đích
    public override bool TryGetTarget(out Vector2 position)
    {
        int index = Mathf.Min(this._Reached + 3, this._Prints.Count - 1);
        position = index >= 0 ? (Vector2)this._Prints[index].transform.position : this.Step.Position;
        return true;
    }
}

/// <summary>Nấp chờ Time giây trong vòng Radius. Đi ra ngoài thì đồng hồ dừng.</summary>
public class WaitStep : QuestStepRunner
{
    public override float Bar => Mathf.Clamp01(this._Timer / Mathf.Max(.1f, this.Step.Time));
    public override string Progress => null;

    public override void Tick(float deltaTime)
    {
        if (!IsNear(this.Step.Position, this.Step.Radius) || PlayerNoise.Level >= 1f) return;

        base.Tick(deltaTime);
        if (this._Timer >= this.Step.Time) this.IsDone = true;
    }
}
