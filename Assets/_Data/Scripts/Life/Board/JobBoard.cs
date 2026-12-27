using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bảng tin gốc đa: lúc nào cũng có vài việc để chọn, làm xong việc nào thì có việc khác dán vào.
/// Việc lấy từ các QuestSO (việc nghịch, việc giúp, thi thố, lễ hội) xen với việc sinh tự động, nên không bao giờ hết.
/// Sang ngày mới trong làng thì đổi cả bảng.
/// </summary>
public class JobBoard : Singleton<JobBoard>
{
    [SerializeField] protected int _JobCount = 3;
    [Tooltip("Xong nhiệm vụ chính thứ mấy thì bảng tin mở")]
    [SerializeField] protected int _OpenAfterMission = 1;
    [SerializeField] protected Interactable _Interactable;
    [SerializeField] protected UIBoardPanel _Panel;
    [Tooltip("Dấu chấm than trên bảng tin khi có việc mới")]
    [SerializeField] protected GameObject _NewMark;

    [Tooltip("Ngày lễ thì trên bảng có nhiều nhất mấy việc của ngày đó cùng lúc")]
    [SerializeField] protected int _HolidayJobs = 2;

    private readonly List<QuestSO> _Jobs = new List<QuestSO>();
    private bool _IsSeen;
    private System.DateTime _Day;

    public static event Action OnChanged;
    public List<QuestSO> Jobs => this._Jobs;

    public bool IsOpen =>
        MissionManager.Instance == null || !MissionManager.Instance.IsRunning ||
        MissionManager.Instance.Index >= this._OpenAfterMission || MissionManager.Instance.Phase >= MissionPhase.Finale;

    protected override void OnEnable()
    {
        base.OnEnable();
        QuestManager.OnFinished += this.HandleFinished;
        LanguageManager.OnLanguageChanged += this.LoadJobs;
        if (this._Interactable == null) return;

        this._Interactable.OnUsed += this.OpenPanel;
        this._Interactable.Condition = () => this.IsOpen;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        QuestManager.OnFinished -= this.HandleFinished;
        LanguageManager.OnLanguageChanged -= this.LoadJobs;
        if (this._Interactable != null) this._Interactable.OnUsed -= this.OpenPanel;
    }

    protected override void Start()
    {
        base.Start();
        this.LoadJobs();
    }

    protected virtual void Update()
    {
        if (GameClock.Instance != null && GameClock.Instance.Day != Life.Data.BoardDay && !QuestManager.IsWorking) this.Refresh();
        if (this._Day != SeasonCalendar.Today && !QuestManager.IsWorking) this.LoadJobs();     // ngoài đời vừa sang ngày mới
        if (this._NewMark != null) this._NewMark.SetActive(this.IsOpen && !this._IsSeen && !QuestManager.IsWorking);
    }

    protected virtual void OpenPanel()
    {
        this._IsSeen = true;
        this._Panel.Show();
    }

    // =========================================================
    // CHỌN VIỆC
    // =========================================================

    protected virtual void LoadJobs()
    {
        this._Day = SeasonCalendar.Today;
        this._Jobs.Clear();

        foreach (string id in Life.Data.BoardIds)
        {
            QuestSO quest = QuestGenerator.IsGenerated(id) ? QuestGenerator.Create(id) : QuestManager.Instance.Find(id);
            // Hết mùa, hết lễ thì gỡ tờ giấy đó xuống
            if (quest != null && (string.IsNullOrEmpty(quest.Season) || SeasonCalendar.IsNow(quest.Season))) this._Jobs.Add(quest);
        }

        this.MakeRoom();
        this.Fill();
    }

    /// <summary>Đổi cả bảng: sang ngày mới, hoặc xem quảng cáo để đổi việc.</summary>
    public virtual void Refresh()
    {
        this._Jobs.Clear();
        this._IsSeen = false;
        Life.Data.BoardDay = GameClock.Instance != null ? GameClock.Instance.Day : 1;
        this.Fill();
    }

    protected virtual void Fill()
    {
        int guard = 0;

        while (this._Jobs.Count < this._JobCount && guard++ < 40)
        {
            // Hai việc viết sẵn thì một việc sinh tự động, hết việc viết sẵn chưa làm thì sinh nhiều hơn
            QuestSO quest = this._Jobs.Count % 3 == 2 && this.CountGenerated() == 0 ? null : this.PickAuthored();
            if (quest == null) quest = QuestGenerator.CreateNew(this._Jobs);
            if (quest != null && !this._Jobs.Exists(x => x.Id == quest.Id)) this._Jobs.Add(quest);
        }

        Life.Data.BoardIds.Clear();
        foreach (QuestSO job in this._Jobs) Life.Data.BoardIds.Add(job.Id);
        OnChanged?.Invoke();
    }

    protected virtual int CountGenerated() => this._Jobs.FindAll(x => x.Group == QuestGroup.Random).Count;

    protected virtual QuestSO PickAuthored()
    {
        // Ngày lễ trước, rồi tới mùa, rồi mới tới việc quanh năm
        List<QuestSO> season = this.FindSeasonJobs(out bool isHoliday);
        if (season.Count > 0 && this.CountSeasonJobs(isHoliday) < (isHoliday ? this._HolidayJobs : 1)) return season[isHoliday ? 0 : UnityEngine.Random.Range(0, season.Count)];

        List<QuestSO> fresh = new List<QuestSO>();
        List<QuestSO> again = new List<QuestSO>();

        foreach (QuestSO quest in QuestManager.Instance.Quests)
        {
            if (quest.Group < QuestGroup.Mischief || quest.Group > QuestGroup.Festival) continue;
            if (!quest.IsOpenNow || this._Jobs.Contains(quest)) continue;
            if (!string.IsNullOrEmpty(quest.Season) || Life.IsQuestDone(quest.Id)) again.Add(quest);
            else fresh.Add(quest);
        }

        if (fresh.Count > 0) return fresh[UnityEngine.Random.Range(0, Mathf.Min(4, fresh.Count))];
        return again.Count > 0 && UnityEngine.Random.value < .5f ? again[UnityEngine.Random.Range(0, again.Count)] : null;
    }

    // Việc của hôm nay chưa làm trong năm. Có ngày lễ thì chỉ lấy việc ngày lễ, theo đúng thứ tự trong SO
    protected virtual List<QuestSO> FindSeasonJobs(out bool isHoliday)
    {
        List<QuestSO> holiday = new List<QuestSO>();
        List<QuestSO> nature = new List<QuestSO>();

        foreach (QuestSO quest in QuestManager.Instance.Quests)
        {
            if (string.IsNullOrEmpty(quest.Season) || !quest.IsOpenNow || this._Jobs.Contains(quest) || HolidayCalendar.IsDoneThisYear(quest.Id)) continue;
            (quest.Season == SeasonCalendar.Nature ? nature : holiday).Add(quest);
        }

        isHoliday = holiday.Count > 0;
        return isHoliday ? holiday : nature;
    }

    protected virtual int CountSeasonJobs(bool isHoliday) =>
        this._Jobs.FindAll(x => !string.IsNullOrEmpty(x.Season) && x.Season == SeasonCalendar.Nature != isHoliday).Count;

    // Tới ngày lễ mà bảng đã kín thì gỡ bớt việc thường để dán việc của ngày lễ
    protected virtual void MakeRoom()
    {
        int need = Mathf.Min(this.FindSeasonJobs(out bool isHoliday).Count, (isHoliday ? this._HolidayJobs : 1) - this.CountSeasonJobs(isHoliday));

        for (int i = this._Jobs.Count - 1; i >= 0 && this._JobCount - this._Jobs.Count < need; i--)
            if (string.IsNullOrEmpty(this._Jobs[i].Season)) this._Jobs.RemoveAt(i);
    }

    // =========================================================
    // NHẬN VIỆC, XONG VIỆC
    // =========================================================

    public virtual bool Accept(QuestSO quest)
    {
        // Việc chính đang chờ thì tạm gác, làm xong việc này ChapterManager nhắc lại
        ChapterManager.Suspend();
        if (QuestManager.Instance.Begin(quest)) return true;

        UIToast.ShowKey("board.busy");
        return false;
    }

    protected virtual void HandleFinished(QuestRun run, int stars)
    {
        int index = this._Jobs.FindIndex(x => x.Id == run.Quest.Id);
        if (index < 0) return;

        Life.Data.JobCount++;
        this._Jobs.RemoveAt(index);
        this._IsSeen = false;
        this.Fill();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => OnChanged = null;
}
