using System.Collections.Generic;
using UnityEngine;

/// <summary>Một lượt làm việc đang diễn ra: đang ở bước nào, đã bao lâu, có bị bắt lần nào chưa.</summary>
public class QuestRun
{
    public QuestSO Quest;
    public int StepIndex;
    public float Time;
    public int Fails;

    /// <summary>Đồ vật, con vật tạo ra cho cả lượt, xong việc thì dọn hết.</summary>
    public readonly List<GameObject> Props = new List<GameObject>();
    public readonly List<Chaser> Chasers = new List<Chaser>();

    /// <summary>Chỗ vừa tìm ra con vật (bước Listen), bước dẫn về bắt đầu từ đây.</summary>
    public Vector2? FoundFoot;

    public QuestStep Step => this.StepIndex >= 0 && this.StepIndex < this.Quest.Steps.Count ? this.Quest.Steps[this.StepIndex] : null;

    public int GetStars()
    {
        int stars = 1;
        if (this.Fails == 0) stars++;
        if (this.Time <= this.Quest.StarTime) stars++;
        return stars;
    }

    public void ClearChasers()
    {
        foreach (Chaser chaser in this.Chasers)
            if (chaser != null) Object.Destroy(chaser.gameObject);

        this.Chasers.Clear();
    }

    public void Clear()
    {
        this.ClearChasers();

        foreach (GameObject prop in this.Props)
            if (prop != null) Object.Destroy(prop);

        this.Props.Clear();
    }
}

/// <summary>
/// Cách chơi của một bước. Mỗi loại bước là một lớp con, QuestManager gọi Enter, Tick, Exit.
/// </summary>
public abstract class QuestStepRunner
{
    public QuestRun Run { get; private set; }
    public QuestStep Step { get; private set; }

    public bool IsDone { get; protected set; }
    /// <summary>Khác rỗng là hỏng bước này, nội dung là key câu báo.</summary>
    public string FailKey { get; protected set; }

    protected readonly List<GameObject> _Props = new List<GameObject>();
    protected float _Timer;

    public void SetUp(QuestRun run, QuestStep step)
    {
        this.Run = run;
        this.Step = step;
    }

    public virtual void Enter() { }
    public virtual void Tick(float deltaTime) { this._Timer += deltaTime; }

    public virtual void Exit()
    {
        foreach (GameObject prop in this._Props)
            if (prop != null) Object.Destroy(prop);

        this._Props.Clear();
    }

    /// <summary>Bày thêm người và đồ vật của bước. QuestManager gọi trước Enter.</summary>
    public void SpawnProps()
    {
        foreach (QuestProp prop in this.Step.Props)
        {
            GameObject root;

            if (!string.IsNullOrEmpty(prop.Actor))
            {
                ActorView view = ActorView.Create(LifeArt.Actor(prop.Actor), prop.Foot);
                view.Face(prop.IsFlip ? -1f : 1f);
                if (prop.Pose >= 0) view.ShowSpecial(prop.Pose, 100000f);
                root = view.gameObject;
            }
            else
            {
                SpriteRenderer view = WorldProp.Upright("Do_Bay", prop.Sprite, prop.Foot, prop.Height, false);
                view.flipX = prop.IsFlip;
                root = view.transform.parent.gameObject;
            }

            if (prop.IsStay) this.Run.Props.Add(root);
            else this.Keep(root);
        }
    }

    // =========================================================
    // CHO THANH MỤC TIÊU
    // =========================================================

    public virtual bool TryGetTarget(out Vector2 position)
    {
        position = this.Step.Position;
        return true;
    }

    public virtual Sprite Icon => this.Step.Sprite != null ? this.Step.Sprite : this.Run.Quest.Icon;
    public virtual float MarkerHeight => 2.6f;

    /// <summary>Chữ nhỏ bên dưới: "3/5", "00:42". Null là không có.</summary>
    public virtual string Progress => this.HasTimeLimit ? FormatTime(this.TimeLeft) : null;

    /// <summary>Thanh đầy vơi 0..1. Âm là không có thanh.</summary>
    public virtual float Bar => this.HasTimeLimit ? Mathf.Clamp01(this.TimeLeft / this.Step.Time) : -1f;

    // =========================================================
    // DÙNG CHUNG
    // =========================================================

    protected bool HasTimeLimit => this.Step.Time > 0f;
    protected float TimeLeft => Mathf.Max(0f, this.Step.Time - this._Timer);

    protected static Vector2 Player => WorldProp.PlayerPosition;
    protected static bool IsNear(Vector2 position, float radius) => (Player - position).sqrMagnitude <= radius * radius;

    protected GameObject Keep(GameObject prop)
    {
        this._Props.Add(prop);
        return prop;
    }

    /// <summary>Toạ độ bước tính theo tâm Tí, vật đặt theo chân.</summary>
    protected static Vector2 Foot(Vector2 position) => position + Vector2.down * WorldProp.PLAYER_FEET;

    /// <summary>Món đồ của điểm thứ index nằm ở đâu: thường là dưới chân Tí, có khi ở dưới nước cạnh đó.</summary>
    protected Vector2 GetItemFoot(int index) =>
        index < this.Step.ItemFeet.Count ? this.Step.ItemFeet[index] : Foot(this.Step.Points[index]);

    protected bool CheckTimeOut(string key)
    {
        if (!this.HasTimeLimit || this.TimeLeft > 0f) return false;

        this.FailKey = key;
        return true;
    }

    public static string FormatTime(float seconds)
    {
        int whole = Mathf.CeilToInt(seconds);
        return (whole / 60).ToString("00") + ":" + (whole % 60).ToString("00");
    }
}
