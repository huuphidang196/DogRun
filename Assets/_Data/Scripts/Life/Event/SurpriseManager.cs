using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Chuyện bất chợt: cứ vài phút có một chuyện xảy ra gần chỗ Tí, kéo dài nửa phút tới một phút.
/// Theo hay bỏ qua đều được, không bị phạt. Đang làm việc, đang bị đuổi, đang câu cá thì chờ.
/// </summary>
public class SurpriseManager : Singleton<SurpriseManager>, IObjectiveSource
{
    [Tooltip("Bao nhiêu giây thì có một chuyện")]
    [SerializeField] protected Vector2 _Interval = new Vector2(120f, 230f);
    [SerializeField] protected float _FirstDelay = 70f;
    [Tooltip("Các chuyện có thể xảy ra (con của object này)")]
    [SerializeField] protected List<SurpriseEvent> _Events = new List<SurpriseEvent>();

    private float _Timer;
    private SurpriseEvent _Last;

    public static event Action<SurpriseEvent, bool> OnEnded;
    public SurpriseEvent Current { get; private set; }

    protected override void OnEnable()
    {
        base.OnEnable();
        this._Timer = this._FirstDelay;
        Objective.Push(this);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        Objective.Remove(this);
    }

    private bool CanStart
    {
        get
        {
            // Nhiệm vụ chương 2 mới chỉ đang nhắc thì nhường được, việc đã nhận thì không chen vào
            QuestRun run = QuestManager.IsRunning ? QuestManager.Instance.Run : null;
            if (run != null && (run.StepIndex > 0 || run.Quest.Group != QuestGroup.Chapter) || DogPack.ChaserCount > 0) return false;
            if (MissionManager.Instance != null && (!MissionManager.Instance.IsRunning || MissionManager.Instance.Phase == MissionPhase.Return)) return false;
            if (DogYard.Instance != null && DogYard.Instance.IsPlayerInside && !AreaManager.Instance.IsPeaceful) return false;
            if (AreaManager.Instance.LakeFishingManager.IsAutoFishing || AreaManager.Instance.MarketAreaManager.IsPurchasing) return false;
            return !Chaser.IsAnyHunting(WorldProp.PlayerFoot, 20f);
        }
    }

    protected virtual void Update()
    {
        if (GamePause.IsPaused || PlayerCtrl.Instance == null || UILoadingScreen.IsLoading) return;

        if (this.Current != null)
        {
            this.Current.Tick(Time.deltaTime);
            if (this.Current.IsOver) this.Finish();
            return;
        }

        this._Timer -= Time.deltaTime;
        if (this._Timer > 0f || !this.CanStart) return;

        this._Timer = UnityEngine.Random.Range(this._Interval.x, this._Interval.y);
        this.StartRandom();
    }

    protected virtual void StartRandom()
    {
        List<SurpriseEvent> ready = this._Events.FindAll(x => x != null && x != this._Last && x.CanStart());
        if (ready.Count > 0) this.StartEvent(ready[UnityEngine.Random.Range(0, ready.Count)]);
    }

    /// <summary>Bắt đầu một chuyện (dùng cả khi kiểm thử).</summary>
    public virtual void StartEvent(SurpriseEvent surprise)
    {
        if (this.Current != null || surprise == null) return;

        ChapterManager.Suspend();
        this.Current = this._Last = surprise;
        surprise.Begin();
        UIToast.ShowKey(surprise.StartKey);
        VillageNews.Report(surprise.Id);
        Objective.Notify();
    }

    public virtual SurpriseEvent Find(string id) => this._Events.Find(x => x != null && x.Id == id);

    protected virtual void Finish()
    {
        SurpriseEvent surprise = this.Current;
        bool isWon = surprise.IsWon;

        surprise.End();
        this.Current = null;

        if (isWon)
        {
            if (surprise.RewardMoney > 0) PlayerCtrl.Instance.PlayerWallet.AddMoney(surprise.RewardMoney);
            if (!string.IsNullOrEmpty(surprise.MemoryId)) MemoryBook.Add(surprise.MemoryId, true);
            AudioManager.Play(SoundId.CHEER);
            SeasonPass.AddPoints(1);
        }

        UIToast.ShowKey(isWon ? surprise.WinKey : surprise.LoseKey);
        Objective.Notify();
        OnEnded?.Invoke(surprise, isWon);
        if (isWon) Life.Save();
    }

    public bool IsObjectiveShown => this.Current != null && !QuestManager.IsRunning;
    public string GetObjectiveText() => this.Current != null ? this.Current.GetText() : "";
    public Sprite GetObjectiveIcon() => this.Current != null ? this.Current.Icon : null;
    public float MarkerHeight => 2.2f;

    public bool TryGetTarget(out Vector2 position)
    {
        position = Vector2.zero;
        return this.Current != null && this.Current.TryGetTarget(out position);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => OnEnded = null;
}

/// <summary>Một chuyện bất chợt. Mỗi chuyện là một lớp con gắn dưới object Chuyen_Bat_Chot.</summary>
public abstract class SurpriseEvent : StandMonoBehaviour
{
    [SerializeField] protected string _Id;
    [SerializeField] protected Sprite _Icon;
    [SerializeField] protected float _Time = 45f;
    [SerializeField] protected int _RewardMoney = 60;
    [SerializeField] protected string _MemoryId;

    protected readonly List<GameObject> _Props = new List<GameObject>();
    protected float _Left;

    public string Id => this._Id;
    public Sprite Icon => this._Icon;
    public int RewardMoney => this._RewardMoney;
    public string MemoryId => this._MemoryId;
    public string StartKey => "event." + this._Id + ".start";
    public string WinKey => "event." + this._Id + ".win";
    public string LoseKey => "event." + this._Id + ".lose";
    public bool IsOver { get; protected set; }
    public bool IsWon { get; protected set; }

    public virtual bool CanStart() => true;
    public virtual string GetText() => LanguageManager.Get("event." + this._Id + ".do") + "  " + QuestStepRunner.FormatTime(this._Left);
    public abstract bool TryGetTarget(out Vector2 position);

    public virtual void Begin()
    {
        this._Left = this._Time;
        this.IsOver = this.IsWon = false;
    }

    public virtual void Tick(float deltaTime)
    {
        this._Left -= deltaTime;
        if (this._Left <= 0f) this.IsOver = true;
        else if (Mathf.FloorToInt(this._Left) != Mathf.FloorToInt(this._Left + deltaTime)) Objective.Notify();
    }

    public virtual void End()
    {
        foreach (GameObject prop in this._Props) if (prop != null) Destroy(prop);
        this._Props.Clear();
    }

    protected void Win()
    {
        this.IsWon = true;
        this.IsOver = true;
    }

    protected GameObject Keep(GameObject prop)
    {
        this._Props.Add(prop);
        return prop;
    }
}
