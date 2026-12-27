using System.Collections.Generic;
using UnityEngine;

/// <summary>Bắt đủ Count con đang chạy lung tung quanh Position. IsSpill = con nhát tiếng động, phải rón rén (dế).</summary>
public class CatchStep : QuestStepRunner
{
    private readonly List<RunawayAnimal> _Animals = new List<RunawayAnimal>();
    private int _Got;

    public override float MarkerHeight => 1.8f;
    public override string Progress => this._Got + "/" + this.Step.Count + (this.HasTimeLimit ? "   " + FormatTime(this.TimeLeft) : "");

    public override void Enter()
    {
        ActorSO actor = LifeArt.Actor(this.Step.Actor);

        for (int i = 0; i < this.Step.Count; i++)
        {
            Vector2 want = Foot(this.Step.Position) + (Vector2)(Quaternion.Euler(0f, 0f, i * 360f / this.Step.Count) * Vector2.right) * this.Step.Radius * .6f;
            if (!PathWalker.TryGetWalkable(want, 4f, out Vector2 foot)) foot = Foot(this.Step.Position);

            RunawayAnimal animal = RunawayAnimal.Create(actor, foot, this.Step.IsSpill ? 5f : 6.2f, this.Step.Radius, this.Step.IsSpill);
            this._Animals.Add(animal);
            this.Keep(animal.gameObject);
        }
    }

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);

        for (int i = this._Animals.Count - 1; i >= 0; i--)
        {
            RunawayAnimal animal = this._Animals[i];
            if ((animal.Foot - WorldProp.PlayerFoot).sqrMagnitude > 1f) continue;

            this._Animals.RemoveAt(i);
            this._Got++;

            PuffFx.Play(animal.Foot);
            AudioManager.Play(SoundId.POP);
            Object.Destroy(animal.gameObject);
            Objective.Notify();
        }

        if (this._Animals.Count == 0) this.IsDone = true;
        else this.CheckTimeOut("quest.fail.late");
    }

    public override bool TryGetTarget(out Vector2 position)
    {
        position = this.Step.Position;
        float best = float.MaxValue;

        foreach (RunawayAnimal animal in this._Animals)
        {
            float distance = (animal.Foot - WorldProp.PlayerFoot).sqrMagnitude;
            if (distance >= best) continue;

            best = distance;
            position = animal.Foot;
        }

        return true;
    }
}

/// <summary>Lùa cả đàn từ Points[0] về Position: tới gần con nào thì con đó đi ra xa Tí.</summary>
public class HerdStep : QuestStepRunner
{
    private const float PUSH_DISTANCE = 3.4f;
    private const float SPEED = 3.6f;

    private readonly List<ActorView> _Animals = new List<ActorView>();
    private readonly List<PathWalker> _Walkers = new List<PathWalker>();
    private readonly List<bool> _IsHome = new List<bool>();
    private int _Home;

    public override string Progress => this._Home + "/" + this.Step.Count + (this.HasTimeLimit ? "   " + FormatTime(this.TimeLeft) : "");

    public override void Enter()
    {
        ActorSO actor = LifeArt.Actor(this.Step.Actor);
        Vector2 start = Foot(this.Step.Points.Count > 0 ? this.Step.Points[0] : this.Step.Position);

        for (int i = 0; i < this.Step.Count; i++)
        {
            Vector2 want = start + Random.insideUnitCircle * 2.2f;
            if (!PathWalker.TryGetWalkable(want, 3f, out Vector2 foot)) foot = start;

            ActorView view = ActorView.Create(actor, foot);
            PathWalker walker = view.gameObject.AddComponent<PathWalker>();
            walker.MoveSpeed = SPEED;

            this._Animals.Add(view);
            this._Walkers.Add(walker);
            this._IsHome.Add(false);
            this.Keep(view.gameObject);
        }
    }

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);

        Vector2 player = WorldProp.PlayerFoot;
        Vector2 goal = Foot(this.Step.Position);

        for (int i = 0; i < this._Animals.Count; i++)
        {
            if (this._IsHome[i]) continue;
            Vector2 foot = this._Animals[i].transform.position;

            // Gần chuồng thì tự chui vào
            if ((foot - goal).sqrMagnitude < this.Step.Radius * this.Step.Radius)
            {
                this._IsHome[i] = true;
                this._Home++;
                this._Walkers[i].GoTo(goal + Random.insideUnitCircle * .9f);
                AudioManager.PlayAt(SoundId.DUCK, foot, 6f, 22f);
                Objective.Notify();
                continue;
            }

            Vector2 away = foot - player;
            float distance = away.magnitude;
            if (distance > PUSH_DISTANCE)
            {
                if (this._Walkers[i].IsArrived && Random.value < deltaTime * .5f && PathWalker.TryGetWalkable(foot + Random.insideUnitCircle * 1.2f, 1f, out Vector2 near)) this._Walkers[i].GoTo(near);
                continue;
            }

            // Bị dồn thì đi ra xa, hơi ngả về phía chuồng cho đỡ khó
            Vector2 direction = (away / Mathf.Max(.1f, distance) + (goal - foot).normalized * .55f).normalized;
            this._Walkers[i].MoveSpeed = Mathf.Lerp(SPEED * 1.5f, SPEED, distance / PUSH_DISTANCE);
            if (PathWalker.TryGetWalkable(foot + direction * 2.4f, 1.6f, out Vector2 point)) this._Walkers[i].GoTo(point);
        }

        if (this._Home >= this.Step.Count) this.IsDone = true;
        else this.CheckTimeOut("quest.fail.late");
    }

    // Mũi tên chỉ con còn lạc xa Tí nhất trong đàn, gom đủ rồi thì chỉ về chuồng
    public override bool TryGetTarget(out Vector2 position)
    {
        position = this.Step.Position;
        float best = 6f;

        for (int i = 0; i < this._Animals.Count; i++)
        {
            if (this._IsHome[i]) continue;
            float distance = Vector2.Distance(this._Animals[i].transform.position, WorldProp.PlayerFoot);
            if (distance <= best) continue;

            best = distance;
            position = this._Animals[i].transform.position;
        }

        return true;
    }
}

/// <summary>Dẫn một người hoặc một con vật từ Points[0] tới Position.</summary>
public class EscortStep : QuestStepRunner
{
    private FollowerNpc _Npc;
    private bool _IsMet;
    private float _SayTimer;

    public override float MarkerHeight => 2.6f;

    public override void Enter()
    {
        // Không ghi điểm bắt đầu thì đi từ chỗ vừa tìm ra nó (bước Listen)
        Vector2 start = this.Step.Points.Count > 0 ? Foot(this.Step.Points[0]) : this.Run.FoundFoot ?? Foot(this.Step.Position);
        this._Npc = FollowerNpc.Create(LifeArt.Actor(this.Step.Actor), start, 5f);
        this._Npc.enabled = false;
        this.Keep(this._Npc.gameObject);

        foreach (QuestGuard guard in this.Step.Guards)
            ChaserSpawner.Spawn(guard, this.Run.Chasers);
    }

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);
        this._SayTimer -= deltaTime;

        if (!this._IsMet)
        {
            if ((this._Npc.Foot - WorldProp.PlayerFoot).sqrMagnitude > 5f) return;
            this._IsMet = true;
            this._Npc.enabled = true;
            Objective.Notify();
        }

        if (this._SayTimer <= 0f && (this._Npc.IsScared || this._Npc.IsLost))
        {
            this._SayTimer = 4f;
            SpeechBubble.Say(this._Npc.transform, 2.3f, LanguageManager.Get(this._Npc.IsScared ? "say.scared" : "say.wait"), 2.4f);
        }

        if ((this._Npc.Foot - Foot(this.Step.Position)).sqrMagnitude <= this.Step.Radius * this.Step.Radius)
        {
            this.Run.ClearChasers();
            this.IsDone = true;
        }
        else this.CheckTimeOut("quest.fail.late");
    }

    public override bool TryGetTarget(out Vector2 position)
    {
        position = this._IsMet && !this._Npc.IsLost ? this.Step.Position : this._Npc.Foot + Vector2.up * WorldProp.PLAYER_FEET;
        return true;
    }
}

/// <summary>Đi theo một người (hoặc con chó) đi qua các điểm Points, đừng để cách xa quá.</summary>
public class FollowStep : QuestStepRunner
{
    private const float LOSE_DISTANCE = 10f;
    private const float LOSE_TIME = 4f;
    private const float WAIT_DISTANCE = 7f;

    private ActorView _Leader;
    private PathWalker _Walker;
    private int _Index;
    private float _LostTimer;

    /// <summary>IsSpill: con đi trước hay ngoái lại, tới sát quá là lộ (đi theo Sleeper ban đêm).</summary>
    private bool IsSecret => this.Step.IsSpill;

    public override float Bar => 1f - Mathf.Clamp01(this._LostTimer / LOSE_TIME);

    public override void Enter()
    {
        // Actor ghi nhiều tên thì người đầu dẫn đường, những người sau nối đuôi (ông Bảy và con Patrol)
        string[] ids = this.Step.Actor.Split(',');
        this._Leader = ActorView.Create(LifeArt.Actor(ids[0]), Foot(this.Step.Points[0]));
        this._Walker = this._Leader.gameObject.AddComponent<PathWalker>();
        this._Walker.MoveSpeed = this.IsSecret ? 4f : 4.3f;
        this._Index = 1;
        this.Keep(this._Leader.gameObject);

        for (int i = 1; i < ids.Length; i++)
        {
            ActorView view = ActorView.Create(LifeArt.Actor(ids[i]), Foot(this.Step.Points[0]) + Vector2.left * 1.6f * i);
            this._Tail.Add(view.gameObject.AddComponent<PathWalker>());
            this.Keep(view.gameObject);
        }
    }

    private readonly List<PathWalker> _Tail = new List<PathWalker>();

    protected virtual void MoveTail()
    {
        Vector2 front = this._Leader.transform.position;
        foreach (PathWalker walker in this._Tail)
        {
            float gap = Vector2.Distance(walker.Position, front);
            walker.MoveSpeed = Mathf.Lerp(2f, 6.5f, (gap - 1.6f) / 3f);
            if (gap > 1.8f) walker.GoTo(front);
            else walker.Stop();
            front = walker.Position;
        }
    }

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);

        this.MoveTail();
        Vector2 leader = this._Leader.transform.position;
        float distance = Vector2.Distance(leader, WorldProp.PlayerFoot);

        if (this.IsSecret && distance < 2.1f && PlayerNoise.Level >= 1f)
        {
            this.FailKey = "quest.fail.seen";
            return;
        }

        this._LostTimer = distance > LOSE_DISTANCE ? this._LostTimer + deltaTime : Mathf.Max(0f, this._LostTimer - deltaTime * 2f);
        if (this._LostTimer >= LOSE_TIME)
        {
            this.FailKey = "quest.fail.lost";
            return;
        }

        if (!this._Walker.IsArrived) return;

        // Người dẫn đường lịch sự thì chờ, con chó đi đêm thì không
        if (!this.IsSecret && distance > WAIT_DISTANCE) return;

        if (this._Index < this.Step.Points.Count)
        {
            this._Walker.GoTo(Foot(this.Step.Points[this._Index++]));
            return;
        }

        if (distance <= 5f) this.IsDone = true;
    }

    public override bool TryGetTarget(out Vector2 position)
    {
        position = (Vector2)this._Leader.transform.position + Vector2.up * WorldProp.PLAYER_FEET;
        return true;
    }
}

/// <summary>Chạy đua qua các mốc Points, Count bạn cùng chạy. Về trước cả bọn thì thắng.</summary>
public class RaceStep : QuestStepRunner
{
    protected class Rival
    {
        public ActorView View;
        public PathWalker Walker;
        public int Index;
        public float Speed;
    }

    private readonly List<Rival> _Rivals = new List<Rival>();
    private int _Index;
    private float _CountDown = 3.2f;
    private bool _IsReady;
    private int _Shown = -1;

    // Đua lốp: Sprite là chiếc lốp, Sprites[0] là ổ gà nằm rải trên đường
    private readonly List<Vector2> _Holes = new List<Vector2>();
    private float _TripUntil;

    public override float MarkerHeight => 2.2f;
    public override string Progress => this._Index + "/" + this.Step.Points.Count + "   " + this.GetRank() + "/" + (this._Rivals.Count + 1);

    public override void Enter()
    {
        string[] actors = this.Step.Actor.Split(',');
        Vector2 start = Foot(this.Step.Position);

        for (int i = 0; i < this.Step.Count; i++)
        {
            Vector2 want = start + new Vector2(-1.4f + 1.2f * i, -.9f - .4f * (i % 2));
            if (!PathWalker.TryGetWalkable(want, 2.5f, out Vector2 foot)) foot = start;

            ActorView view = ActorView.Create(LifeArt.Actor(actors[i % actors.Length]), foot);
            this._Rivals.Add(new Rival { View = view, Walker = view.gameObject.AddComponent<PathWalker>(), Speed = 7.35f - .25f * i });
            this.Keep(view.gameObject);
        }

        if (this.Step.Sprites.Count > 0) this.AddHoles();
    }

    protected virtual void AddHoles()
    {
        Vector2 from = this.Step.Position;
        for (int i = 0; i < this.Step.Points.Count; i++)
        {
            Vector2 to = this.Step.Points[i];
            Vector2 side = Vector2.Perpendicular((to - from).normalized);

            for (float t = .35f; t < .9f; t += .35f)
            {
                Vector2 want = Foot(Vector2.Lerp(from, to, t)) + side * Random.Range(-1.3f, 1.3f);
                if (Vector2.Distance(from, to) < 12f || !PathWalker.TryGetWalkable(want, 1.5f, out Vector2 foot)) continue;
                this._Holes.Add(foot);
                this.Keep(WorldProp.Flat("O_Ga", this.Step.Sprites[0], foot, 1.7f).transform.parent.gameObject);
            }

            from = to;
        }
    }

    protected virtual void TickHoles()
    {
        if (Time.time < this._TripUntil || !this._Holes.Exists(x => (x - WorldProp.PlayerFoot).sqrMagnitude < .55f)) return;

        this._TripUntil = Time.time + 1.6f;
        PlayerBuff.Slow(.42f, .9f);
        PuffFx.Play(WorldProp.PlayerFoot, "ic_toe_nuoc", .4f);
        SpeechBubble.Say(PlayerCtrl.Instance.transform, 1.75f, LanguageManager.Get("say.hole"), 1f);
        AudioManager.Play(SoundId.SPLASH);
    }

    public override void Exit()
    {
        base.Exit();
        PlayerBuff.Unlock();
    }

    public override void Tick(float deltaTime)
    {
        if (!this._IsReady)
        {
            if (!IsNear(this.Step.Position, this.Step.Radius)) return;

            this._IsReady = true;
            PlayerBuff.Lock(this._CountDown);
            if (this.Step.Sprite != null) this.Keep(RollingTyre.Create(this.Step.Sprite, this.Step.Height).gameObject);
        }

        if (this._CountDown > 0f)
        {
            this._CountDown -= deltaTime;
            int shown = Mathf.CeilToInt(this._CountDown);
            if (shown == this._Shown) return;

            this._Shown = shown;
            UIToast.Show(shown > 0 ? shown + "..." : LanguageManager.Get("race.go"));
            AudioManager.Play(shown > 0 ? SoundId.UI_CLICK : SoundId.WHISTLE);
            return;
        }

        base.Tick(deltaTime);
        if (this._Holes.Count > 0) this.TickHoles();

        if (this._Index < this.Step.Points.Count && IsNear(this.Step.Points[this._Index], 3.2f))
        {
            this._Index++;
            AudioManager.Play(SoundId.POP);
            Objective.Notify();
        }

        if (this._Index >= this.Step.Points.Count)
        {
            this.IsDone = true;
            return;
        }

        foreach (Rival rival in this._Rivals) this.TickRival(rival);
    }

    protected virtual void TickRival(Rival rival)
    {
        // Bỏ xa Tí quá thì chạy từ từ, tụt lại xa thì cố đuổi theo: cuộc đua lúc nào cũng sát nút
        float lead = this.GetLeft(this._Index, WorldProp.PlayerFoot) - this.GetLeft(rival.Index, rival.View.transform.position);
        rival.Walker.MoveSpeed = rival.Speed * Mathf.Clamp(1f - lead * .012f, .84f, 1.12f);

        if (!rival.Walker.IsArrived) return;

        if (rival.Index >= this.Step.Points.Count)
        {
            this.FailKey = "quest.fail.race";
            return;
        }

        Vector2 next = Foot(this.Step.Points[rival.Index]) + Random.insideUnitCircle * .8f;
        rival.Index++;
        rival.Walker.GoTo(PathWalker.TryGetWalkable(next, 2f, out Vector2 point) ? point : next);
    }

    protected virtual float GetLeft(int index, Vector2 from)
    {
        float left = 0f;
        for (int i = index; i < this.Step.Points.Count; i++)
        {
            left += Vector2.Distance(from, this.Step.Points[i]);
            from = this.Step.Points[i];
        }

        return left;
    }

    protected virtual int GetRank()
    {
        int rank = 1;
        float mine = this.GetLeft(this._Index, WorldProp.PlayerFoot);
        foreach (Rival rival in this._Rivals)
            if (this.GetLeft(Mathf.Max(0, rival.Index - 1), rival.View.transform.position) < mine) rank++;

        return rank;
    }

    public override bool TryGetTarget(out Vector2 position)
    {
        position = this._IsReady && this._Index < this.Step.Points.Count ? this.Step.Points[this._Index] : this.Step.Position;
        return true;
    }
}
