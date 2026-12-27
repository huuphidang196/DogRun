using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Một người dân trò chuyện được: bấm nút là nói một câu, đổi theo giờ, theo mùa lễ và theo chuyện vừa xảy ra.
/// Giúp họ ba lần thì thành thân: được tặng quà và nghe một mẩu chuyện của làng.
/// </summary>
public class VillagerTalk : StandMonoBehaviour
{
    private const int FRIEND_HELPS = 3;
    private const float TALK_TIME = 3.6f;

    [Tooltip("Key tên người này. Người trong cốt truyện thì trùng với key ở nhiệm vụ (npc.tam, npc.nam...)")]
    [SerializeField] protected string _NameKey;
    [SerializeField] protected Interactable _Interactable;
    [Tooltip("Bong bóng thoại cao hơn chân bao nhiêu")]
    [SerializeField] protected float _BubbleHeight = 2.5f;

    [Header("Câu nói (Key)")]
    [SerializeField] protected List<string> _Lines = new List<string>();
    [Tooltip("Mẩu chuyện của làng, chỉ kể khi đã thân")]
    [SerializeField] protected string _SecretKey;
    [SerializeField] protected int _GiftMoney = 60;
    [Tooltip("Trẻ con thì không lì xì cho Tí")]
    [SerializeField] protected bool _IsKid;

    private const string LUCKY_HOLIDAY = "mung";
    private static readonly int[] _LuckyMoney = { 10, 10, 10, 20, 20, 50 };      // 10 xu là tờ năm trăm, 20 xu là tờ một nghìn
    private static readonly List<VillagerTalk> _All = new List<VillagerTalk>();
    private int _Index;

    public string NameKey => this._NameKey;

    /// <summary>Người có tên này, kể cả đang tạm ẩn.</summary>
    public static VillagerTalk Find(string nameKey) => _All.Find(x => x != null && x._NameKey == nameKey);

    protected override void Awake()
    {
        base.Awake();
        _All.RemoveAll(x => x == null);
        _All.Add(this);
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        this._Interactable.OnUsed += this.Talk;
        this._Interactable.Condition = () => DogPack.ChaserCount == 0 && !Chaser.IsAnyHunting(this.transform.position, 14f);
        this._Index = UnityEngine.Random.Range(0, 100);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        this._Interactable.OnUsed -= this.Talk;
    }

    protected virtual void Talk()
    {
        if (this.GiveLuckyMoney()) return;

        FriendRecord friend = Friendship.Get(this._NameKey);

        if (friend != null && friend.Helps >= FRIEND_HELPS && !friend.HasGift)
        {
            friend.HasGift = true;
            this.Say("friend.gift");
            PlayerCtrl.Instance.PlayerWallet.AddMoney(this._GiftMoney);
            PlayerCtrl.Instance.PlayerInventory.AddItem(ItemType.Bone, 2);
            PuffFx.Play((Vector2)this.transform.position + Vector2.up * 1.6f, "ui_tim", .5f);
            Life.Save();
            return;
        }

        this.Say(this.PickLine(friend));
    }

    // Mùng 1 tới mùng 3: chào ai người đó lì xì, mỗi người một lần mỗi năm
    protected virtual bool GiveLuckyMoney()
    {
        string id = "lixi_" + this._NameKey;
        if (this._IsKid || string.IsNullOrEmpty(this._NameKey) || !HolidayCalendar.IsOn(LUCKY_HOLIDAY) || HolidayCalendar.IsDoneThisYear(id)) return false;

        HolidayCalendar.MarkDone(id);
        int money = _LuckyMoney[UnityEngine.Random.Range(0, _LuckyMoney.Length)];
        int line = UnityEngine.Random.Range(2, 5);
        if (UnityEngine.Random.value < .5f && money <= 20) line = money == 10 ? 1 : 5;      // câu nhắc tới tờ tiền phải đúng số tiền
        this.Say("lixi." + line);
        PlayerCtrl.Instance.PlayerWallet.AddMoney(money);
        UIToast.Show(string.Format(LanguageManager.Get("lixi.got"), money));
        PuffFx.Play((Vector2)this.transform.position + Vector2.up * 1.8f, "kn_li_xi", .7f);
        AudioManager.Play(SoundId.COIN);
        Life.Save();
        return true;
    }

    protected virtual void Say(string key)
    {
        Animator animator = this.GetComponentInChildren<Animator>();
        if (animator != null) foreach (AnimatorControllerParameter parameter in animator.parameters) if (parameter.name == "Greet") animator.SetTrigger("Greet");

        SpeechBubble.Say(this.transform, this._BubbleHeight - (this.transform.position.y - this.GetFootY()), LanguageManager.Get(key), TALK_TIME);
        AudioManager.Play(SoundId.UI_TYPE);
    }

    // Có object đặt theo chân, có object đặt theo tâm: đo bằng mép dưới của hình
    protected virtual float GetFootY()
    {
        SpriteRenderer renderer = this.GetComponentInChildren<SpriteRenderer>();
        return renderer != null ? renderer.bounds.min.y : this.transform.position.y;
    }

    protected virtual string PickLine(FriendRecord friend)
    {
        this._Index++;

        // Đã thân thì ba câu có một câu kể chuyện làng
        if (friend != null && friend.HasGift && !string.IsNullOrEmpty(this._SecretKey) && this._Index % 3 == 0)
        {
            VillageSecrets.Hear(this._SecretKey);
            return this._SecretKey;
        }

        if (this._Index % 2 == 0)
        {
            string news = VillageNews.PickNews();
            if (news != null) return news;
        }

        return this._Lines.Count > 0 ? this._Lines[this._Index % this._Lines.Count] : "talk.hello";
    }
}

/// <summary>Ai được giúp mấy lần. Xong một việc thì người nhờ được cộng một lần.</summary>
public static class Friendship
{
    public static FriendRecord Get(string id) => string.IsNullOrEmpty(id) ? null : Life.Data.Friends.Find(x => x.Id == id);

    public static void AddHelp(string id)
    {
        if (string.IsNullOrEmpty(id)) return;

        FriendRecord record = Get(id);
        if (record == null)
        {
            record = new FriendRecord { Id = id };
            Life.Data.Friends.Add(record);
        }

        record.Helps++;
    }
}

/// <summary>Các mẩu chuyện vì sao ông Bảy nuôi bảy con chó. Nghe đủ thì được một kỷ niệm.</summary>
public static class VillageSecrets
{
    private const int TOTAL = 6;

    public static void Hear(string key)
    {
        if (Life.Data.Heard.Contains(key)) return;

        Life.Data.Heard.Add(key);
        if (Life.Data.Heard.Count >= TOTAL) MemoryBook.Add("mem_secret", true);
        Life.Changed();
    }
}

/// <summary>Chọn câu nói theo giờ, theo mùa và theo chuyện vừa xảy ra.</summary>
public static class VillageNews
{
    private static string _LastEvent;
    private static float _LastTime;

    /// <summary>Ghi lại chuyện vừa xảy ra để dân làng bàn tán vài phút.</summary>
    public static void Report(string id)
    {
        _LastEvent = id;
        _LastTime = Time.time;
    }

    public static string PickNews()
    {
        // Đúng ngày lễ thì gặp ai cũng nhắc chuyện ngày lễ
        List<HolidaySO> holidays = HolidayCalendar.Active;
        if (holidays.Count > 0 && UnityEngine.Random.value < .65f)
        {
            string key = "news." + holidays[UnityEngine.Random.Range(0, holidays.Count)].Id;
            string more = key + UnityEngine.Random.Range(1, 4);
            return LanguageManager.Get(more) != more ? more : key + "1";
        }

        List<string> list = new List<string>();

        if (_LastEvent != null && Time.time - _LastTime < 240f) list.Add("news." + _LastEvent);
        if (!string.IsNullOrEmpty(SeasonCalendar.Current)) list.Add("news." + SeasonCalendar.Current);
        if (!string.IsNullOrEmpty(SeasonCalendar.Nature)) list.Add("news." + SeasonCalendar.Nature);
        list.Add("news." + DayPeriods.Name(DayPeriods.Now) + UnityEngine.Random.Range(1, 4));

        MissionManager mission = MissionManager.Instance;
        if (mission != null && mission.IsRunning) list.Add(mission.Phase == MissionPhase.Done ? "news.peace" : "news.dogs");

        return list[UnityEngine.Random.Range(0, list.Count)];
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _LastEvent = null;
    }

    // Đăng ký sau khi QuestManager đã xoá danh sách nghe của lần chạy trước
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Listen() => QuestManager.OnFinished += HandleFinished;

    private static void HandleFinished(QuestRun run, int stars)
    {
        Friendship.AddHelp(run.Quest.GiverKey);
        Report(run.Quest.Group == QuestGroup.Chapter ? "chapter" : run.Quest.Group == QuestGroup.Dog ? "dog" : "job");
    }
}
