using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Chạy các việc trong làng. Mỗi lúc chỉ một việc, việc đang làm được hiện trên thanh mục tiêu thay cho cốt truyện.
/// Hỏng một bước thì làm lại từ bước đó (mất sao "không bị bắt"), không bị phạt tiền.
/// </summary>
public class QuestManager : Singleton<QuestManager>, IObjectiveSource
{
    private const string QUEST_PATH = "SO/Quest";
    private const float RAIN_TIME = 900f;

    [Header("References")]
    [SerializeField] protected UIDialogPanel _DialogPanel;
    [SerializeField] protected UIQuestDonePanel _DonePanel;
    [SerializeField] protected UILetterPanel _LetterPanel;
    [SerializeField] protected PlayerCarry _PlayerCarry;
    [Tooltip("Mưa cho những việc có đánh dấu Is Rain")]
    [SerializeField] protected RainView _Rain;
    [SerializeField] protected UIStoryPicture _PicturePanel;

    [Tooltip("Mỗi sao từ sao thứ hai được thêm chừng này phần tiền thưởng")]
    [SerializeField] protected float _StarBonus = .2f;

    private readonly List<QuestSO> _Quests = new List<QuestSO>();
    private QuestStepRunner _Runner;
    private Action<QuestRun, bool> _OnEnd;
    private bool _IsBusy;
    private bool _IsRaining;

    public static event Action<QuestSO> OnStarted;
    public static event Action<QuestRun> OnStepChanged;
    public static event Action<QuestRun, int> OnFinished;
    public static event Action<QuestSO> OnCancelled;

    public QuestRun Run { get; private set; }
    public QuestStepRunner Runner => this._Runner;
    public List<QuestSO> Quests => this._Quests;
    public PlayerCarry PlayerCarry => this._PlayerCarry;
    public UIDialogPanel DialogPanel => this._DialogPanel;

    public static bool IsRunning => Instance != null && Instance.Run != null;

    /// <summary>Đang thật sự làm việc. Nhiệm vụ chương 2 mới chỉ đang nhắc (chưa tới gặp ai) thì chưa tính.</summary>
    public static bool IsWorking =>
        IsRunning && (Instance.Run.StepIndex > 0 || Instance.Run.Quest.Group != QuestGroup.Chapter);

    protected override void Awake()
    {
        base.Awake();
        this._Quests.AddRange(Resources.LoadAll<QuestSO>(QUEST_PATH));
        this._Quests.Sort((a, b) => a.Group != b.Group ? a.Group.CompareTo(b.Group) : a.Order.CompareTo(b.Order));
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        Objective.Push(this);
        LanguageManager.OnLanguageChanged += Objective.Notify;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        Objective.Remove(this);
        LanguageManager.OnLanguageChanged -= Objective.Notify;
        if (this.Run != null) this.Run.Clear();
    }

    public virtual QuestSO Find(string id) => this._Quests.Find(x => x.Id == id);

    /// <summary>Đang ôm đồ cốt truyện hay đang bị rượt thì chưa nhận việc khác được.</summary>
    public virtual bool CanStart =>
        this.Run == null && !this._PlayerCarry.IsCarrying &&
        (MissionManager.Instance == null || MissionManager.Instance.Phase != MissionPhase.Return);

    // =========================================================
    // NHẬN VIỆC, BỎ VIỆC
    // =========================================================

    public virtual bool Begin(QuestSO quest, Action<QuestRun, bool> onEnd = null)
    {
        if (quest == null || quest.Steps.Count == 0 || !this.CanStart) return false;

        this.Run = new QuestRun { Quest = quest };
        this._OnEnd = onEnd;
        this._IsBusy = false;

        OnStarted?.Invoke(quest);
        this.EnterStep(0);
        return true;
    }

    public virtual void Cancel()
    {
        if (this.Run == null) return;

        QuestRun run = this.Run;
        Action<QuestRun, bool> onEnd = this._OnEnd;

        this.CloseRun();
        OnCancelled?.Invoke(run.Quest);
        onEnd?.Invoke(run, false);
    }

    protected virtual void CloseRun()
    {
        this._Runner?.Exit();
        this._Runner = null;
        StandIn.ShowAll();
        this.Run?.Clear();
        this.Run = null;
        this._OnEnd = null;
        this._IsBusy = false;
        this.SetRain(false);

        if (this._PlayerCarry.IsCarrying && (MissionManager.Instance == null || MissionManager.Instance.Phase != MissionPhase.Return))
            this._PlayerCarry.Drop();

        Objective.Notify();
    }

    // =========================================================
    // CÁC BƯỚC
    // =========================================================

    protected virtual void EnterStep(int index)
    {
        this._Runner?.Exit();
        this.Run.StepIndex = index;

        QuestStep step = this.Run.Step;
        this._Runner = QuestStepFactory.Create(step.Type);
        this._Runner.SetUp(this.Run, step);

        if (step.GiveSlippers > 0)
        {
            PlayerInventory inventory = PlayerCtrl.Instance.PlayerInventory;
            int missing = step.GiveSlippers - inventory.GetAmount(ItemType.Slipper);
            if (missing > 0) inventory.AddItem(ItemType.Slipper, missing);
        }

        if (step.Hour > 0f && GameClock.Instance != null) GameClock.Instance.RunTo(step.Hour);
        if (step.IsRain) this.SetRain(true);
        if (step.IsFireworks && FireworkView.Instance != null) FireworkView.Instance.Play(step.Time + 6f);
        StandIn.Hide(step);

        this._Runner.SpawnProps();
        this._Runner.Enter();
        OnStepChanged?.Invoke(this.Run);
        Objective.Notify();
    }

    protected virtual void Update()
    {
        if (this.Run == null || this._IsBusy || GamePause.IsPaused || PlayerCtrl.Instance == null) return;

        // Chương 2 mới chỉ đang nhắc thì chưa bấm giờ, người chơi còn dạo làng thoải mái
        if (IsWorking) this.Run.Time += Time.deltaTime;
        this._Runner.Tick(Time.deltaTime);

        if (this._Runner == null) return;
        if (!string.IsNullOrEmpty(this._Runner.FailKey)) this.FailStep(this._Runner.FailKey);
        else if (this._Runner.IsDone) this.FinishStep();
    }

    protected virtual void FinishStep()
    {
        this._IsBusy = true;
        List<MissionLine> lines = this.Run.Step.Lines;

        if (lines != null && lines.Count > 0) this._DialogPanel.Show(lines, this.NextStep);
        else this.NextStep();
    }

    protected virtual void NextStep()
    {
        if (this.Run == null) return;
        this._IsBusy = false;

        int next = this.Run.StepIndex + 1;
        if (next < this.Run.Quest.Steps.Count) this.EnterStep(next);
        else this.FinishQuest();
    }

    /// <summary>Hỏng: báo một câu rồi làm lại từ bước đã ghi trong RetryFrom.</summary>
    public virtual void FailStep(string messageKey)
    {
        if (this.Run == null) return;

        this.Run.Fails++;
        UIToast.ShowKey(messageKey);
        AudioManager.Play(SoundId.UI_ERROR);

        int retry = this.Run.Step.RetryFrom;
        int index = retry >= 0 && retry <= this.Run.StepIndex ? retry : this.Run.StepIndex;

        this._PlayerCarry.Drop();
        this.Run.ClearChasers();
        this.EnterStep(index);
    }

    protected virtual void SetRain(bool isRaining)
    {
        if (this._Rain == null || this._IsRaining == isRaining) return;

        this._IsRaining = isRaining;
        if (isRaining) this._Rain.Play(RAIN_TIME);
        else this._Rain.Stop();
    }

    /// <summary>Bị chó cắn, ngỗng mổ, trâu húc... trong lúc làm việc.</summary>
    public virtual void HandleCaught(string messageKey)
    {
        if (this.Run == null || this._IsBusy) return;
        this.FailStep(messageKey);
    }

    protected virtual void FinishQuest()
    {
        QuestRun run = this.Run;
        QuestSO quest = run.Quest;
        int stars = run.GetStars();
        bool isFirst = !Life.IsQuestDone(quest.Id);
        int money = Mathf.RoundToInt(quest.RewardMoney * (1f + this._StarBonus * (stars - 1)) / 5f) * 5;

        this._Runner.Exit();
        this._Runner = null;
        StandIn.ShowAll();
        this._IsBusy = true;
        run.Clear();
        this.SetRain(false);
        this._PlayerCarry.Drop();

        // Việc sinh ngẫu nhiên không cần nhớ, các việc còn lại đều ghi sổ
        if (quest.Group != QuestGroup.Random) Life.RecordQuest(quest.Id, stars);
        if (!string.IsNullOrEmpty(quest.Season)) HolidayCalendar.MarkDone(quest.Id);
        this.GiveReward(quest, money);
        if (!string.IsNullOrEmpty(quest.MemoryId) && !MemoryBook.Has(quest.MemoryId)) MemoryBook.Add(quest.MemoryId, false);

        void End()
        {
            Action<QuestRun, bool> onEnd = this._OnEnd;
            this.Run = null;
            this._OnEnd = null;
            this._IsBusy = false;

            Objective.Notify();
            OnFinished?.Invoke(run, stars);
            onEnd?.Invoke(run, true);
            Life.Save();
        }

        void ShowDone() => this._DonePanel.Show(quest, stars, money, isFirst, End);

        if (quest.Picture != null && this._PicturePanel != null)
        {
            this._PicturePanel.Show(quest.Picture, quest.PictureTitleKey, quest.PictureTextKey, ShowDone);
            return;
        }

        if (!string.IsNullOrEmpty(quest.LetterKey) && isFirst) this._LetterPanel.Show(quest.LetterKey, ShowDone);
        else ShowDone();
    }

    protected virtual void GiveReward(QuestSO quest, int money)
    {
        PlayerCtrl player = PlayerCtrl.Instance;

        player.PlayerWallet.AddMoney(money);
        if (quest.RewardSlipper > 0) player.PlayerInventory.AddItem(ItemType.Slipper, quest.RewardSlipper);
        if (quest.RewardBanana > 0) player.PlayerInventory.AddItem(ItemType.Banana, quest.RewardBanana);
        if (quest.RewardBait > 0) player.PlayerInventory.AddItem(ItemType.SuperFishingBait, quest.RewardBait);
        if (!string.IsNullOrEmpty(quest.RewardItemId) && !Life.Data.Owned.Contains(quest.RewardItemId)) Life.Data.Owned.Add(quest.RewardItemId);
    }

    // =========================================================
    // THANH MỤC TIÊU
    // =========================================================

    public bool IsObjectiveShown => this.Run != null && this._Runner != null;
    public string GetObjectiveText() => this.Run?.Step != null ? LanguageManager.Get(this.Run.Step.TextKey) : "";
    public Sprite GetObjectiveIcon() => this._Runner != null ? this._Runner.Icon : null;
    public float MarkerHeight => this._Runner != null ? this._Runner.MarkerHeight : 2.6f;

    public bool TryGetTarget(out Vector2 position)
    {
        position = Vector2.zero;
        return this._Runner != null && this._Runner.TryGetTarget(out position);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        OnStarted = null;
        OnStepChanged = null;
        OnFinished = null;
        OnCancelled = null;
    }
}
