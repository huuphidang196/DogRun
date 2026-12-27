using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Đi qua lần lượt các điểm Points, những ai có tên trong Actor nối đuôi theo sau thành một hàng,
/// Tí cầm Sprite, những người theo sau cầm Sprites[0] (để trống thì cầm giống Tí): rước đèn ông sao, múa lân.
/// Có Sound thì vừa đi vừa vang tiếng đó.
/// </summary>
public class ParadeStep : QuestStepRunner
{
    private const float SPEED = 10f;          // nhanh hơn Tí một chút để kịp vào hàng
    private const float REACH = 2.4f;
    private const float GAP = .55f;           // khoảng hở giữa hai người trong hàng
    private const float SOUND_GAP = 1.52f;
    private const string LION = "lan";
    private const float TRAIL_STEP = .25f;
    private const int TRAIL_COUNT = 80;

    private readonly List<ActorView> _Team = new List<ActorView>();
    private readonly List<float> _Behind = new List<float>();        // mỗi người cách Tí bao xa, tính theo đường đi
    private readonly List<Vector2> _Trail = new List<Vector2>();     // những chỗ Tí vừa đi qua, mới nhất ở cuối
    private int _Index;
    private float _SoundTimer;

    public override float MarkerHeight => 2.6f;
    public override string Progress => this._Index + "/" + this.Step.Points.Count + (this.HasTimeLimit ? "   " + FormatTime(this.TimeLeft) : "");

    public override void Enter()
    {
        QuestManager.Instance.PlayerCarry.Carry(this.Step.Sprite, this.Step.Height, .92f);
        string[] ids = this.Step.Actor.Split(',');
        Vector2 player = WorldProp.PlayerFoot;
        this._Trail.Add(player);

        // Đèn trên tay Tí cũng sáng
        Transform lamp = this.Step.IsLamp && DayLight.Instance != null && PlayerCtrl.Instance != null ? DayLight.Instance.AddLamp(PlayerCtrl.Instance.transform, HeldItem.LAMP_SIZE, HeldItem.LampColor) : null;
        if (lamp != null) this.Keep(lamp.gameObject);

        float behind = .6f;
        Sprite held = this.Step.Sprites.Count > 0 ? this.Step.Sprites[0] : this.Step.Sprite;

        for (int i = 0; i < ids.Length; i++)
        {
            Vector2 want = player + (Vector2)(Quaternion.Euler(0f, 0f, 200f + i * 70f) * Vector2.right) * (2f + i * .4f);
            Vector2 foot = PathWalker.TryGetWalkable(want, 6f, out Vector2 point) ? point : player;

            ActorView view = ActorView.Create(LifeArt.Actor(ids[i]), foot);
            view.Face(player.x - foot.x);
            // Con lân dài gần bốn người nên chừa chỗ theo bề ngang của từng nhân vật
            float half = view.Actor != null ? view.Actor.Shadow.x * .5f : .6f;
            behind += half + GAP;
            this._Behind.Add(behind);
            behind += half;
            if (ids[i] != LION) HeldItem.Add(view, held, this.Step.Height * .85f, this.Step.IsLamp);
            this._Team.Add(view);
            this.Keep(view.gameObject);
        }
    }

    public override void Tick(float deltaTime)
    {
        base.Tick(deltaTime);
        this.Follow(deltaTime);
        this.TickSound(deltaTime);
        if (this._Index < this.Step.Points.Count && IsNear(this.Step.Points[this._Index], REACH)) this.Pass();

        if (this._Index >= this.Step.Points.Count) this.IsDone = true;
        else this.CheckTimeOut("quest.fail.late");
    }

    // =========================================================
    // NỐI ĐUÔI
    // =========================================================

    protected virtual void Follow(float deltaTime)
    {
        Vector2 player = WorldProp.PlayerFoot;

        if (Vector2.Distance(player, this._Trail[this._Trail.Count - 1]) >= TRAIL_STEP)
        {
            this._Trail.Add(player);
            if (this._Trail.Count > TRAIL_COUNT) this._Trail.RemoveAt(0);
        }

        for (int i = 0; i < this._Team.Count; i++)
        {
            // Tí chưa đi đủ xa thì đứng chờ tới lượt
            if (!this.TryGetTrail(this._Behind[i], out Vector2 target)) continue;

            Transform body = this._Team[i].transform;
            Vector2 next = Vector2.MoveTowards(body.position, target, SPEED * deltaTime);
            body.position = new Vector3(next.x, next.y, body.position.z);
        }
    }

    protected virtual void TickSound(float deltaTime)
    {
        if (string.IsNullOrEmpty(this.Step.Sound)) return;

        this._SoundTimer -= deltaTime;
        if (this._SoundTimer > 0f) return;
        this._SoundTimer = SOUND_GAP;
        AudioManager.Play(this.Step.Sound);
    }

    // Chỗ Tí đã đi qua, cách Tí behind unit tính theo đường đi
    protected virtual bool TryGetTrail(float behind, out Vector2 point)
    {
        point = WorldProp.PlayerFoot;

        for (int i = this._Trail.Count - 1; i >= 0; i--)
        {
            float length = Vector2.Distance(point, this._Trail[i]);
            if (length >= behind)
            {
                point = Vector2.Lerp(point, this._Trail[i], behind / Mathf.Max(.001f, length));
                return true;
            }

            behind -= length;
            point = this._Trail[i];
        }

        return false;
    }

    // Qua mỗi mốc thì một đứa reo lên
    protected virtual void Pass()
    {
        ActorView view = this._Team[this._Index % this._Team.Count];
        SpeechBubble.Say(view.transform, view.Actor.Height + .3f, LanguageManager.Get((this.Step.IsLamp ? "say.parade" : "say.lion") + (this._Index % 3 + 1)), 1.8f);
        PuffFx.Play((Vector2)view.transform.position + Vector2.up * 1.6f, "ui_sao", .34f);
        AudioManager.Play(SoundId.POP);

        this._Index++;
        Objective.Notify();
    }

    public override void Exit()
    {
        base.Exit();
        QuestManager.Instance.PlayerCarry.Drop();
    }

    public override bool TryGetTarget(out Vector2 position)
    {
        position = this.Step.Points[Mathf.Min(this._Index, this.Step.Points.Count - 1)];
        return this._Index < this.Step.Points.Count;
    }
}
