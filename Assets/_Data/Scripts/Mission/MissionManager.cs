using System;
using System.Collections.Generic;
using UnityEngine;

public enum MissionPhase
{
    Talk = 0,       // đi gặp người bị mất đồ
    Steal = 1,      // vào sân ông Bảy lấy món đồ
    Return = 2,     // ôm đồ đem trả
    Finale = 3,     // trả hết đồ rồi, tới gặp ông Bảy
    Done = 4        // hết cốt truyện, chơi tự do
}

/// <summary>
/// Dẫn dắt cốt truyện: gặp chủ món đồ -> lẻn vào sân lấy -> đem trả -> sang người kế tiếp.
/// Nội dung từng nhiệm vụ nằm trong các MissionSO (Resources/SO/Mission).
/// </summary>
public class MissionManager : Singleton<MissionManager>, IObjectiveSource
{
    private const string MISSION_PATH = "SO/Mission";

    [Header("Nhiệm vụ (để trống thì lấy hết trong Resources/SO/Mission)")]
    [SerializeField] protected List<MissionSO> _Missions = new List<MissionSO>();

    [Header("Đoạn kết")]
    [SerializeField] protected Vector2 _FinalePosition = new Vector2(28f, 30.5f);
    [SerializeField] protected float _FinaleRadius = 3.5f;
    [SerializeField] protected List<MissionLine> _FinaleLines = new List<MissionLine>();
    [SerializeField] protected Sprite _FinaleIcon;

    [Header("References")]
    [SerializeField] protected MissionItem _Item;
    [SerializeField] protected PlayerCarry _PlayerCarry;
    [SerializeField] protected UIDialogPanel _DialogPanel;
    [SerializeField] protected UIMissionCompletePanel _CompletePanel;
    [SerializeField] protected UIEndingPanel _EndingPanel;

    [Tooltip("Lại gần món đồ chừng này thì nhặt")]
    [SerializeField] protected float _PickRadius = 1.25f;

    [Header("Đỡ nản: bị cắn nhiều lần trong cùng một nhiệm vụ thì bầy chó chậm đi một chút")]
    [Tooltip("Mỗi lần bị cắn giảm chừng này phần tốc độ. 0 = không giảm")]
    [SerializeField, Range(0f, 0.1f)] protected float _HelpPerBite = 0.03f;
    [SerializeField] protected int _HelpMaxBites = 4;

    [Header("Chơi giỏi quá: liền mấy nhiệm vụ đủ ba sao thì bầy chó nhanh hơn, thêm một con được vồ")]
    [SerializeField] protected int _HardAfterWins = 3;
    [SerializeField, Range(0f, 0.1f)] protected float _HardSpeed = 0.03f;

    [Header("Xen việc làng: giúp bà con đủ chừng này việc thì người kế tiếp mới nhờ")]
    [Tooltip("0 = không cần, các nhiệm vụ nối liền nhau như bản trước")]
    [SerializeField] protected int _JobsBetween = 0;
    [SerializeField] protected Vector2 _BoardPosition;
    [SerializeField] protected Sprite _BoardIcon;

    private const string TRUST = "trust";

    private int _BiteCount;

    /// <summary>Đổi nhiệm vụ hoặc đổi bước: thanh mục tiêu, mũi tên chỉ đường nghe sự kiện này.</summary>
    public static event Action OnChanged;
    public static event Action OnPicked;

    public int Index { get; private set; }
    public MissionPhase Phase { get; private set; } = MissionPhase.Talk;
    public bool IsRunning { get; private set; }
    public int Count => this._Missions.Count;

    public MissionSO Current =>
        this.Index >= 0 && this.Index < this._Missions.Count ? this._Missions[this.Index] : null;

    protected override void Awake()
    {
        base.Awake();
        this.LoadMissions();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        QuestManager.OnFinished += this.HandleJobDone;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        QuestManager.OnFinished -= this.HandleJobDone;
    }

    // =========================================================
    // XEN VIỆC LÀNG
    // =========================================================

    /// <summary>Còn phải giúp mấy việc nữa thì người kế tiếp mới nhờ. Nhiệm vụ đầu tiên không cần.</summary>
    public virtual int JobsLeft =>
        QuestManager.Instance == null || this.Phase != MissionPhase.Talk || this.Index < 1
            ? 0
            : Mathf.Max(0, this._JobsBetween - Life.GetCount(Life.Data.Records, TRUST));

    protected virtual void HandleJobDone(QuestRun run, int stars)
    {
        if (run.Quest.Group == QuestGroup.Chapter) return;

        Life.AddCount(Life.Data.Records, TRUST, 1);
        OnChanged?.Invoke();
    }

    protected virtual void LoadMissions()
    {
        if (this._Missions.Count > 0) return;

        this._Missions.AddRange(Resources.LoadAll<MissionSO>(MISSION_PATH));
        this._Missions.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
    }

    // =========================================================
    // BẮT ĐẦU
    // =========================================================

    /// <summary>
    /// GameFlowManager gọi khi màn hình loading đã mở ra.
    /// </summary>
    public virtual void Begin(int index, MissionPhase phase)
    {
        this.Index = Mathf.Clamp(index, 0, this._Missions.Count);
        this.IsRunning = true;

        if (this.Current == null && phase < MissionPhase.Finale) phase = MissionPhase.Finale;

        // Ôm đồ dở dang thì món đồ đã về lại sân
        if (phase == MissionPhase.Return) phase = MissionPhase.Steal;

        this.FillOldMemories();
        this.EnterPhase(phase);

        if (phase == MissionPhase.Talk && this.Current != null && this.Current.IsAutoIntro)
            this.StartIntro();
    }

    // File lưu từ bản trước chưa có sổ kỷ niệm: những món đã trả rồi thì dán bù vào sổ
    protected virtual void FillOldMemories()
    {
        if (QuestManager.Instance == null) return;

        for (int i = 0; i < this.Index && i < this._Missions.Count; i++)
            if (!MemoryBook.Has("mem_" + this._Missions[i].Id)) MemoryBook.Add("mem_" + this._Missions[i].Id, false);
    }

    /// <summary>Đang ôm đồ mà thoát game thì lần sau vào lại phải lấy lại từ sân.</summary>
    public virtual MissionPhase GetPhaseToSave() =>
        this.Phase == MissionPhase.Return ? MissionPhase.Steal : this.Phase;

    protected virtual void EnterPhase(MissionPhase phase)
    {
        this.Phase = phase;
        MissionSO mission = this.Current;

        switch (phase)
        {
            case MissionPhase.Talk:
                this._Item.Hide();
                this._PlayerCarry.Drop();
                this.SetGuards(mission);
                break;

            case MissionPhase.Steal:
                this._PlayerCarry.Drop();
                this._Item.Show(mission.ItemSprite, mission.ItemHeight, mission.ItemPosition);
                this.SetGuards(mission);
                break;

            case MissionPhase.Return:
                this._Item.Hide();
                this._PlayerCarry.Carry(mission.ItemSprite, mission.ItemHeight);
                break;

            case MissionPhase.Finale:
            case MissionPhase.Done:
                this._Item.Hide();
                this._PlayerCarry.Drop();
                this.SetPeaceful();
                break;
        }

        OnChanged?.Invoke();
    }

    protected virtual void SetGuards(MissionSO mission)
    {
        if (AreaManager.Instance != null) AreaManager.Instance.IsPeaceful = false;
        if (DogYard.Instance == null || mission == null) return;

        this.ApplyDifficulty(mission);
        DogYard.Instance.SetGuards(mission.Guards);
    }

    protected virtual void ApplyDifficulty(MissionSO mission)
    {
        float help = 1f - this._HelpPerBite * Mathf.Min(this._BiteCount, this._HelpMaxBites);

        // Chưa bị cắn lần nào mà mấy nhiệm vụ liền đều đủ ba sao: khó thêm một chút
        int easy = this._BiteCount == 0 ? this.CountEasyWins() - this._HardAfterWins + 1 : 0;
        float hard = easy > 0 ? 1f + this._HardSpeed * Mathf.Min(easy, 3) : 1f;

        DogYard.Instance.SetDifficulty(
            mission.DogSpeedScale * help * hard, mission.LeashScale, mission.TheftAlertRange, mission.MaxAttackers + (easy > 0 ? 1 : 0), mission.AttackInterval);
    }

    protected virtual int CountEasyWins()
    {
        if (QuestManager.Instance == null) return 0;

        int count = 0;
        for (int i = this.Index - 1; i >= 0; i--)
        {
            QuestRecord record = Life.GetQuest("story_" + this._Missions[i].Id);
            if (record == null || record.Stars < 3) break;
            count++;
        }

        return count;
    }

    // Cả bầy ra sân chơi, không đuổi ai
    protected virtual void SetPeaceful()
    {
        if (AreaManager.Instance != null) AreaManager.Instance.IsPeaceful = true;

        MissionSO last = this._Missions.Count > 0 ? this._Missions[this._Missions.Count - 1] : null;
        if (DogYard.Instance != null && last != null) DogYard.Instance.SetGuards(last.Guards);
    }

    // =========================================================
    // THEO DÕI PLAYER
    // =========================================================

    protected virtual void Update()
    {
        if (!this.IsRunning || GamePause.IsPaused || PlayerCtrl.Instance == null) return;

        // Đang làm việc vặt thì cốt truyện đứng chờ
        if (QuestManager.IsRunning) return;
        if (this.Phase == MissionPhase.Steal || this.Phase == MissionPhase.Return) this._MissionTime += Time.deltaTime;

        switch (this.Phase)
        {
            case MissionPhase.Talk:
                if (this.JobsLeft == 0 && this.IsPlayerNear(this.Current.OwnerPosition, this.Current.TalkRadius)) this.StartIntro();
                break;

            case MissionPhase.Steal:
                if (this.IsPlayerNear(this.Current.ItemPosition, this._PickRadius)) this.PickItem();
                break;

            case MissionPhase.Return:
                if (this.IsPlayerNear(this.Current.OwnerPosition, this.Current.TalkRadius)) this.StartOutro();
                break;

            case MissionPhase.Finale:
                if (this.IsPlayerNear(this._FinalePosition, this._FinaleRadius)) this.StartFinale();
                break;
        }
    }

    protected virtual bool IsPlayerNear(Vector2 position, float radius)
    {
        Vector2 player = PlayerCtrl.Instance.transform.position;
        return (player - position).sqrMagnitude <= radius * radius;
    }

    /// <summary>Chỗ cần tới ngay lúc này. Chơi tự do thì không có.</summary>
    public virtual bool TryGetTarget(out Vector2 position)
    {
        position = Vector2.zero;
        if (!this.IsRunning) return false;

        switch (this.Phase)
        {
            case MissionPhase.Talk:
            case MissionPhase.Return:
                position = this.JobsLeft > 0 ? this._BoardPosition : this.Current.OwnerPosition;
                return true;

            case MissionPhase.Steal:
                position = this.Current.ItemPosition;
                return true;

            case MissionPhase.Finale:
                position = this._FinalePosition;
                return true;

            default:
                return false;
        }
    }

    public virtual Sprite GetIcon() =>
        this.Current != null ? this.Current.ItemSprite : this._FinaleIcon;

    // Cho thanh mục tiêu, mũi tên và dấu trên mặt đất
    public bool IsObjectiveShown => this.IsRunning && this.Phase != MissionPhase.Done;
    public Sprite GetObjectiveIcon() => this.JobsLeft > 0 && this._BoardIcon != null ? this._BoardIcon : this.GetIcon();
    public float MarkerHeight => this.Phase == MissionPhase.Steal ? 1.9f : 2.9f;

    /// <summary>Dòng chữ trên thanh mục tiêu.</summary>
    public virtual string GetObjectiveText()
    {
        MissionSO mission = this.Current;

        switch (this.Phase)
        {
            case MissionPhase.Talk:
                if (this.JobsLeft > 0) return string.Format(LanguageManager.Get("mission.help"), this._JobsBetween - this.JobsLeft, this._JobsBetween);
                return string.Format(LanguageManager.Get("mission.talk"), LanguageManager.Get(mission.OwnerNameKey));

            case MissionPhase.Steal:
                return string.Format(LanguageManager.Get("mission.steal"), LanguageManager.Get(mission.ItemNameKey));

            case MissionPhase.Return:
                return string.Format(
                    LanguageManager.Get("mission.return"),
                    LanguageManager.Get(mission.ItemNameKey),
                    LanguageManager.Get(mission.OwnerNameKey)
                );

            case MissionPhase.Finale:
                return LanguageManager.Get("mission.finale");

            default:
                return LanguageManager.Get("mission.free");
        }
    }

    // =========================================================
    // CÁC BƯỚC
    // =========================================================

    protected virtual void StartIntro()
    {
        this._DialogPanel.Show(this.Current.Intro, () =>
        {
            this.EnterPhase(MissionPhase.Steal);
            this.SaveGame();
        });
    }

    protected virtual void PickItem()
    {
        this.EnterPhase(MissionPhase.Return);

        if (DogYard.Instance != null) DogYard.Instance.RaiseTheft(PlayerCtrl.Instance.transform.position);

        UIToast.ShowKey("mission.run");
        OnPicked?.Invoke();
    }

    /// <summary>Bị cắn: món đồ rơi lại, bầy chó tha về chỗ cũ.</summary>
    public virtual void HandleBitten()
    {
        this._BiteCount++;
        if (DogYard.Instance != null && this.Current != null) this.ApplyDifficulty(this.Current);

        if (this.Phase != MissionPhase.Return) return;

        this.EnterPhase(MissionPhase.Steal);
    }

    protected virtual void StartOutro()
    {
        if (DogYard.Instance != null) DogYard.Instance.EndTheft();

        // Cốt truyện thì không chen quảng cáo vào, chỉ tính là đã xong thêm một việc
        this._DialogPanel.Show(this.Current.Outro, () => AdsManager.ShowInterstitial(() =>
            this._CompletePanel.Show(this.Current, this.Index, this.Count, this.FinishMission, this.GetStars()), false));
    }

    // Ba sao: trả được đồ, không bị cắn, từ lúc nhận tới lúc trả không quá _StarTime giây
    [Tooltip("Nhanh hơn chừng này giây thì được sao thứ ba")]
    [SerializeField] protected float _StarTime = 150f;
    private float _MissionTime;

    protected virtual int GetStars()
    {
        int stars = 1;
        if (this._BiteCount == 0) stars++;
        if (this._MissionTime <= this._StarTime) stars++;
        return stars;
    }

    protected virtual void FinishMission()
    {
        this.GiveReward(this.Current);
        Life.RecordQuest("story_" + this.Current.Id, this.GetStars());
        MemoryBook.Add("mem_" + this.Current.Id, true);
        SeasonPass.AddPoints(this.GetStars());
        this._MissionTime = 0f;
        Life.SetCount(Life.Data.Records, TRUST, 0);

        this.Index++;
        this._BiteCount = 0;
        this.EnterPhase(this.Current != null ? MissionPhase.Talk : MissionPhase.Finale);
        this.SaveGame();
    }

    protected virtual void GiveReward(MissionSO mission)
    {
        PlayerCtrl player = PlayerCtrl.Instance;

        player.PlayerWallet.AddMoney(mission.RewardMoney);
        if (mission.RewardSlipper > 0) player.PlayerInventory.AddItem(ItemType.Slipper, mission.RewardSlipper);
        if (mission.RewardBanana > 0) player.PlayerInventory.AddItem(ItemType.Banana, mission.RewardBanana);
    }

    protected virtual void StartFinale()
    {
        this._DialogPanel.Show(this._FinaleLines, () =>
        {
            this.EnterPhase(MissionPhase.Done);
            this.SaveGame();
            this._EndingPanel.Show();
        });
    }

    // Xong một bước quan trọng thì lưu, kể cả khi tắt Tự động lưu
    protected virtual void SaveGame()
    {
        if (GameSaver.Instance != null) GameSaver.Instance.SaveNow();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        OnChanged = null;
        OnPicked = null;
    }
}
