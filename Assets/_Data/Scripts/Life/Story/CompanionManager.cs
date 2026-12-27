using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Con chó đi cùng Tí. Mỗi con giúp một kiểu:
/// Leader doạ thú dữ, Listener nghe ra đồ ở gần, Tracker chạy trước dẫn đường, Alarm sủa báo trước,
/// Patrol chặn kẻ đuổi, Clever nhặt lại dép, Sleeper đỡ cho một lần bị bắt.
/// </summary>
public class CompanionManager : Singleton<CompanionManager>
{
    [Tooltip("Bao nhiêu giây thì giúp được một lần")]
    [SerializeField] protected float _HelpTime = 22f;
    [SerializeField] protected float _HelpRange = 5f;
    [SerializeField] protected float _RunSpeed = 8.6f;

    private FollowerNpc _Dog;
    private DogObjCtrl _RealDog;
    private string _Kind = "";
    private float _ReadyAt;
    private float _WarnTimer;
    private readonly List<Vector2> _Slippers = new List<Vector2>();

    public static bool IsCompanion(string kind) => Instance != null && Instance._Kind == kind;
    /// <summary>Con chó thật đang vắng mặt ở sân vì đi cùng Tí.</summary>
    public static DogObjCtrl CurrentDog => Instance != null ? Instance._RealDog : null;
    public string Kind => this._Kind;
    public FollowerNpc Dog => this._Dog;

    protected override void OnEnable()
    {
        base.OnEnable();
        ItemThrowableDespawn.OnEnded += this.HandleThrowEnded;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        ItemThrowableDespawn.OnEnded -= this.HandleThrowEnded;
    }

    public virtual void Toggle(string kind)
    {
        bool isLeaving = this._Kind == kind;
        this.SendHome();
        if (isLeaving) { UIToast.ShowKey("dog.bye"); return; }

        this.Call(kind);
        UIToast.ShowKey("dog.help." + kind);
        AudioManager.Play(SoundId.DOG_BARK);
    }

    protected virtual void Call(string kind)
    {
        ActorSO actor = LifeArt.Actor("cho_" + kind);
        if (actor == null || PlayerCtrl.Instance == null) return;

        this._Kind = kind;
        this._RealDog = DogYard.Instance != null ? DogYard.Instance.Dogs.Find(x => x.DogConfig.DogType.ToString() == kind) : null;
        Vector2 foot = this._RealDog != null && Vector2.Distance(this._RealDog.transform.position, WorldProp.PlayerFoot) < 12f
            ? (Vector2)this._RealDog.transform.position + Vector2.down * .8f
            : WorldProp.PlayerFoot + Vector2.left * 1.6f;

        if (this._RealDog != null) this._RealDog.gameObject.SetActive(false);

        this._Dog = FollowerNpc.Create(actor, foot, this._RunSpeed, "Cho_Di_Cung");
        this._Dog.IsLoyal = true;
        this._ReadyAt = Time.time + 2f;

        Life.Data.Companion = kind;
        Life.Changed();
    }

    public virtual void SendHome()
    {
        if (this._Dog != null) Destroy(this._Dog.gameObject);
        if (this._RealDog != null) this._RealDog.gameObject.SetActive(true);

        this._Dog = null;
        this._RealDog = null;
        this._Kind = "";
        Life.Data.Companion = "";
        Life.Changed();
    }

    protected virtual void Update()
    {
        bool isCalm = MissionManager.Instance != null && MissionManager.Instance.IsRunning && MissionManager.Instance.Phase == MissionPhase.Done;

        // Vào lại game: gọi lại con chó đang đi cùng lần trước
        if (this._Dog == null)
        {
            if (isCalm && !string.IsNullOrEmpty(Life.Data.Companion) && !UILoadingScreen.IsLoading) this.Call(Life.Data.Companion);
            return;
        }

        if (GamePause.IsPaused) return;
        if (this._RealDog != null && this._RealDog.gameObject.activeSelf) this._RealDog.gameObject.SetActive(false);

        switch (this._Kind)
        {
            case "Leader": this.TickScare(); break;
            case "Patrol": this.TickBlock(); break;
            case "Alarm": this.TickWarn(); break;
            case "Tracker": this.TickLead(); break;
            case "Clever": this.TickFetch(); break;
            case "Listener": this.TickListen(); break;
        }
    }

    // =========================================================
    // MỖI CON MỘT TÀI
    // =========================================================

    // Doạ một con thú đang đuổi phải bỏ chạy
    protected virtual void TickScare()
    {
        if (Time.time < this._ReadyAt) return;

        Chaser enemy = Chaser.FindHunting(this._Dog.Foot, this._HelpRange);
        if (enemy == null) return;

        enemy.Scare(6f);
        this.Help("dog.did.Leader");
    }

    // Đứng chặn đường: kẻ đuổi khựng lại vài giây
    protected virtual void TickBlock()
    {
        if (Time.time < this._ReadyAt) return;

        Chaser enemy = Chaser.FindHunting(this._Dog.Foot, this._HelpRange * .8f);
        if (enemy == null) return;

        enemy.Hold(3.5f);
        this.Help("dog.did.Patrol");
    }

    // Có con nào sắp lao tới thì sủa báo và chỉ hướng
    protected virtual void TickWarn()
    {
        this._WarnTimer -= Time.deltaTime;
        if (this._WarnTimer > 0f) return;

        Chaser enemy = Chaser.FindHunting(this._Dog.Foot, 16f);
        if (enemy == null) return;

        this._WarnTimer = 4f;
        this._Dog.View.Face(enemy.Foot.x - this._Dog.Foot.x);
        AudioManager.PlayFollow(SoundId.DOG_BARK, this._Dog.transform, 8f, 26f);
        SpeechBubble.Say(this._Dog.transform, 1.5f, LanguageManager.Get("dog.warn"), 1.6f);
    }

    // Chạy trước một đoạn về phía mục tiêu
    protected virtual void TickLead()
    {
        IObjectiveSource source = Objective.Current;
        if (source == null || !source.TryGetTarget(out Vector2 target)) { this._Dog.enabled = true; return; }

        Vector2 player = WorldProp.PlayerFoot;
        Vector2 toTarget = target - player;
        bool isLead = toTarget.magnitude > 7f;
        this._Dog.enabled = !isLead;
        if (!isLead) return;

        this._Dog.Walker.MoveSpeed = this._RunSpeed;
        if (Vector2.Distance(this._Dog.Foot, player) < 5.5f) this._Dog.Walker.GoTo(target + Vector2.down * WorldProp.PLAYER_FEET);
        else if (Vector2.Dot(this._Dog.Foot - player, toTarget) < 0f) this._Dog.Walker.GoTo(player);
        else this._Dog.Walker.Stop();
    }

    // Nhặt lại dép ném hụt
    protected virtual void HandleThrowEnded(ItemThrowableCtrl item, ThrowEndReason reason)
    {
        if (this._Kind != "Clever" || item == null || reason == ThrowEndReason.Splash || reason == ThrowEndReason.OutOfView) return;
        if (item.ItemThrowableInteraction == null || item.ItemThrowableInteraction.ItemType != ThrowableItemType.Slipper) return;
        this._Slippers.Add((Vector2)item.transform.position);
    }

    protected virtual void TickFetch()
    {
        if (this._Slippers.Count == 0) { this._Dog.enabled = true; return; }

        this._Dog.enabled = false;
        this._Dog.Walker.MoveSpeed = this._RunSpeed;
        Vector2 goal = PathWalker.TryGetWalkable(this._Slippers[0], 4f, out Vector2 point) ? point : this._Dog.Foot;
        this._Dog.Walker.GoTo(goal);
        if (Vector2.Distance(this._Dog.Foot, goal) > .8f) return;

        this._Slippers.RemoveAt(0);
        PlayerCtrl.Instance.PlayerInventory.AddItem(ItemType.Slipper, 1);
        PuffFx.Play(this._Dog.Foot + Vector2.up * .5f, "ui_tim", .36f);
        AudioManager.Play(SoundId.POP);
    }

    // Lâu lâu nghe ra ít xu rơi ở gần rồi tha về
    protected virtual void TickListen()
    {
        if (Time.time < this._ReadyAt) return;

        this._ReadyAt = Time.time + this._HelpTime * 2f;
        int money = Random.Range(8, 21);
        PlayerCtrl.Instance.PlayerWallet.AddMoney(money);
        SpeechBubble.Say(this._Dog.transform, 1.5f, "+" + money, 1.8f);
        PuffFx.Play(this._Dog.Foot + Vector2.up * .5f, "ui_sao", .34f);
    }

    /// <summary>Sleeper đỡ cho một lần bị mổ, bị húc. Trả về true nếu đã đỡ.</summary>
    public static bool TryShield()
    {
        CompanionManager self = Instance;
        if (self == null || self._Dog == null || self._Kind != "Sleeper" || Time.time < self._ReadyAt) return false;

        self.Help("dog.did.Sleeper");
        self._ReadyAt = Time.time + self._HelpTime * 2f;
        return true;
    }

    protected virtual void Help(string key)
    {
        this._ReadyAt = Time.time + this._HelpTime;
        UIToast.ShowKey(key);
        AudioManager.PlayFollow(SoundId.DOG_GROWL, this._Dog.transform, 8f, 26f);
        PuffFx.Play(this._Dog.Foot + Vector2.up * .7f);
    }
}
