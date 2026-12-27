using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bảng báo ở giữa phía dưới màn hình lúc player đang câu: đang chờ cá, rồi cá cắn câu.
/// Bảng "Câu được" hiện lên thì bảng này nhường chỗ, câu lượt sau lại hiện.
/// </summary>
public class UIFishingStatus : StandMonoBehaviour
{
    protected enum Status { Hidden, Waiting, Nibble, Bite }

    [Header("Thành phần")]
    [SerializeField] protected RectTransform _Root;
    [SerializeField] protected CanvasGroup _Group;
    [SerializeField] protected Image _Plate;
    [SerializeField] protected Image _Icon;
    [SerializeField] protected RectTransform _Mark;
    [SerializeField] protected TMP_Text _Text;
    [Tooltip("Phần đang hiện của bảng Câu được")]
    [SerializeField] protected GameObject _CatchPanel;

    [Header("Hình")]
    [SerializeField] protected Sprite _PlateWait;
    [SerializeField] protected Sprite _PlateBite;
    [SerializeField] protected Sprite _IconWait;
    [SerializeField] protected Sprite _IconBite;

    [Header("Chữ")]
    [Tooltip("Câu đầu tiên hiện trước, chờ lâu thì đổi qua các câu sau")]
    [SerializeField] protected string[] _WaitKeys = { "fish.wait1", "fish.wait2", "fish.wait3" };
    [SerializeField] protected string _BiteKey = "fish.bite";
    [Tooltip("Bản mới: phao nhấp giả, chưa được giật")]
    [SerializeField] protected string _NibbleKey = "fish.nibble";
    [Tooltip("Bản mới: phao chìm, giật ngay")]
    [SerializeField] protected string _PullKey = "fish.bite.now";
    [SerializeField] protected float _KeyTime = 5f;
    [SerializeField] protected float _DotTime = 0.45f;

    [Header("Chuyển động")]
    [SerializeField] protected float _FadeSpeed = 6f;
    [SerializeField] protected float _SlideDistance = 60f;

    private const int DOT_COUNT = 3;

    private Status _Status = Status.Hidden;
    private float _Timer;
    private Vector2 _Home;
    private Vector2 _IconHome;
    private string _Key;
    private int _TextLength;

    protected override void Awake()
    {
        base.Awake();
        this._Home = this._Root.anchoredPosition;
        this._IconHome = this._Icon.rectTransform.anchoredPosition;
        this._Group.alpha = 0f;
    }

    protected virtual void Update()
    {
        Status status = this.GetStatus();
        if (status != this._Status) this.ChangeStatus(status);

        this._Timer += Time.deltaTime;

        float goal = this._Status == Status.Hidden ? 0f : 1f;
        this._Group.alpha = Mathf.MoveTowards(this._Group.alpha, goal, this._FadeSpeed * Time.unscaledDeltaTime);
        if (this._Group.alpha <= 0f) return;

        float slide = 1f - this._Group.alpha;
        this._Root.anchoredPosition = this._Home + Vector2.down * (this._SlideDistance * slide * slide);

        if (this._Status == Status.Waiting || this._Status == Status.Nibble) this.PlayWaiting();
        if (this._Status == Status.Bite) this.PlayBite();
    }

    protected virtual Status GetStatus()
    {
        // Đang mở Cài đặt hay cửa hàng thì thôi
        if (Time.timeScale == 0f || AreaManager.Instance == null) return Status.Hidden;

        LakeFishingManager lake = AreaManager.Instance.LakeFishingManager;
        if (lake == null || !lake.IsAutoFishing || !lake.CheckPlayerInPlotFishingArea()) return Status.Hidden;

        if (lake.IsGame)
        {
            switch (lake.Phase)
            {
                case FishPhase.Nibble: return Status.Nibble;
                case FishPhase.Bite: return Status.Bite;
                case FishPhase.Tug: return Status.Hidden;
                case FishPhase.Celebrate: return Status.Hidden;
                default: return Status.Waiting;
            }
        }

        if (!lake.IsCatching) return Status.Waiting;
        return this._CatchPanel != null && this._CatchPanel.activeInHierarchy ? Status.Hidden : Status.Bite;
    }

    protected virtual void ChangeStatus(Status status)
    {
        this._Status = status;
        this._Timer = 0f;
        this._Root.localRotation = Quaternion.identity;
        this._Root.localScale = Vector3.one;

        if (status == Status.Hidden) return;

        bool isBite = status == Status.Bite;
        this._Plate.sprite = isBite ? this._PlateBite : this._PlateWait;
        this._Icon.sprite = isBite ? this._IconBite : this._IconWait;
        this._Mark.gameObject.SetActive(isBite);
        bool isGame = AreaManager.Instance != null && AreaManager.Instance.LakeFishingManager.IsGame;

        if (status == Status.Nibble) this.SetText(this._NibbleKey, false);
        else this.SetText(isBite ? isGame ? this._PullKey : this._BiteKey : this._WaitKeys[0], !isBite);
    }

    // =========================================================
    // CHỜ CÁ: phao nhấp nhô, ba chấm chạy
    // =========================================================

    protected virtual void PlayWaiting()
    {
        bool isNibble = this._Status == Status.Nibble;

        if (!isNibble)
        {
            int index = Mathf.FloorToInt(this._Timer / this._KeyTime) % this._WaitKeys.Length;
            if (this._WaitKeys[index] != this._Key) this.SetText(this._WaitKeys[index], true);

            int dots = Mathf.FloorToInt(this._Timer / this._DotTime) % (DOT_COUNT + 1);
            this._Text.maxVisibleCharacters = this._TextLength + dots;
        }

        RectTransform icon = this._Icon.rectTransform;
        // Nhấp giả thì phao giật nhẹ một cái chứ chưa chìm
        float dip = isNibble ? -13f * Mathf.Abs(Mathf.Sin(this._Timer * 9f)) * Mathf.Clamp01(1f - this._Timer / .5f) : 5f * Mathf.Sin(this._Timer * 2.6f);
        icon.anchoredPosition = this._IconHome + Vector2.up * dip;
        icon.localRotation = Quaternion.Euler(0f, 0f, 5f * Mathf.Sin(this._Timer * 1.7f));
    }

    // =========================================================
    // CÁ CẮN CÂU: bảng nảy lên, phao giật
    // =========================================================

    protected virtual void PlayBite()
    {
        float pop = Mathf.Clamp01(this._Timer / 0.35f);
        this._Root.localScale = Vector3.one * (1f + 0.16f * Mathf.Sin(pop * Mathf.PI));
        this._Root.localRotation = Quaternion.Euler(0f, 0f, 2.2f * Mathf.Sin(this._Timer * 26f) * Mathf.Clamp01(1f - this._Timer / 0.7f));

        RectTransform icon = this._Icon.rectTransform;
        icon.anchoredPosition = this._IconHome + new Vector2(3f * Mathf.Sin(this._Timer * 31f), 4f * Mathf.Sin(this._Timer * 24f));
        icon.localRotation = Quaternion.Euler(0f, 0f, 7f * Mathf.Sin(this._Timer * 19f));

        this._Mark.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(this._Timer * 11f));
    }

    // Viết sẵn ba chấm rồi cho hiện dần, để chữ không bị xô qua xô lại
    protected virtual void SetText(string key, bool hasDots)
    {
        string text = LanguageManager.Get(key);

        this._Key = key;
        this._TextLength = text.Length;
        this._Text.text = hasDots ? text + new string('.', DOT_COUNT) : text;
        this._Text.maxVisibleCharacters = hasDots ? this._TextLength : int.MaxValue;
    }
}
