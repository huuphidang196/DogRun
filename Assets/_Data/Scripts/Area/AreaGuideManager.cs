using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Một trang hướng dẫn: hình minh hoạ và vài dòng chữ.</summary>
[Serializable]
public class GuidePage
{
    public string TitleKey;
    public Sprite Picture;
    public List<string> TextKeys = new List<string>();
}

/// <summary>Một khu cần chỉ dẫn: ruộng, bến câu cá, chợ, sân chó.</summary>
[Serializable]
public class GuideArea
{
    public string Id;

    [Header("Bảng chỉ dẫn (lần nào tới gần cũng hiện)")]
    public string CardKey;
    public Sprite CardIcon;
    [Tooltip("Mũi tên trên bảng chỉ về điểm này")]
    public Vector2 Point;
    [Tooltip("Tới gần chừng này thì hiện bảng")]
    public float CardRadius = 14f;
    [Tooltip("Đã đứng trong ô này thì thôi hiện bảng")]
    public Rect Inside;

    [Header("Panel hướng dẫn (chỉ hiện lần đầu)")]
    [Tooltip("Lần đầu tới gần chừng này thì mở panel")]
    public float PanelRadius = 6f;
    public List<GuidePage> Pages = new List<GuidePage>();

    [Tooltip("Khu có chó dữ: xong cốt truyện, chó đã hiền thì thôi nhắc")]
    public bool IsDanger;
}

/// <summary>
/// Chỉ dẫn theo khu vực. Lần đầu tới một khu thì mở panel có hình và chữ giải thích,
/// những lần sau chỉ hiện bảng chỉ dẫn nhỏ. Đã xem hay chưa được nhớ trên máy.
/// Bật lại "Hiện hướng dẫn" trong Cài đặt thì các panel được xem lại từ đầu.
/// </summary>
public class AreaGuideManager : Singleton<AreaGuideManager>
{
    private const string SEEN_PREFIX = "Guide_Seen_";
    private const string START_ID = "start";

    [SerializeField] protected UIGuidePanel _Panel;
    [SerializeField] protected UIAreaCard _Card;
    [Tooltip("Hướng dẫn hiện ngay khi vào game lần đầu")]
    [SerializeField] protected List<GuidePage> _StartPages = new List<GuidePage>();
    [SerializeField] protected List<GuideArea> _Areas = new List<GuideArea>();

    private bool _IsStarted;
    private bool _WasShowTutorial;

    protected override void OnEnable()
    {
        base.OnEnable();

        this._WasShowTutorial = GameSettings.ShowTutorial;
        GameSettings.OnChanged += this.HandleSettingChanged;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        GameSettings.OnChanged -= this.HandleSettingChanged;
    }

    // Người chơi vừa bật lại "Hiện hướng dẫn": quên hết đã xem
    protected virtual void HandleSettingChanged()
    {
        bool isShow = GameSettings.ShowTutorial;
        if (isShow == this._WasShowTutorial) return;

        this._WasShowTutorial = isShow;
        if (isShow) this.ClearSeen();
    }

    /// <summary>GameFlowManager gọi khi vừa vào game. Đã xem rồi thì không hiện gì.</summary>
    public virtual void ShowStartGuide()
    {
        this._IsStarted = true;

        if (!this.CanShowPanel(START_ID)) return;

        this.MarkSeen(START_ID);
        this._Panel.Show(this._StartPages);
    }

    protected virtual void Update()
    {
        if (!this._IsStarted || GamePause.IsPaused || PlayerCtrl.Instance == null) return;

        Vector2 player = PlayerCtrl.Instance.transform.position;

        foreach (GuideArea area in this._Areas)
        {
            if (this.IsNeeded(area) && this.TryOpenPanel(area, player)) return;
        }

        this._Card.SetArea(this.GetNearArea(player));
    }

    protected virtual bool IsNeeded(GuideArea area) =>
        !area.IsDanger || AreaManager.Instance == null || !AreaManager.Instance.IsPeaceful;

    protected virtual bool TryOpenPanel(GuideArea area, Vector2 player)
    {
        // Vào bằng lối khác (ví dụ cổng phía tây của sân chó) thì bước vào trong khu là mở
        bool isNear = (area.Point - player).sqrMagnitude <= area.PanelRadius * area.PanelRadius;
        if (!isNear && !area.Inside.Contains(player)) return false;
        if (!this.CanShowPanel(area.Id)) return false;

        // Đang bị chó đuổi thì đừng chen ngang
        if (DogPack.ChaserCount > 0) return false;

        this.MarkSeen(area.Id);
        this._Panel.Show(area.Pages);
        return true;
    }

    // Khu gần nhất đang trong tầm chỉ dẫn mà player chưa bước vào
    protected virtual GuideArea GetNearArea(Vector2 player)
    {
        GuideArea best = null;
        float bestDistance = float.MaxValue;

        foreach (GuideArea area in this._Areas)
        {
            if (!this.IsNeeded(area) || area.Inside.Contains(player)) continue;

            float distance = (area.Point - player).magnitude;
            if (distance > area.CardRadius || distance >= bestDistance) continue;

            bestDistance = distance;
            best = area;
        }

        return best;
    }

    // =========================================================
    // ĐÃ XEM HAY CHƯA
    // =========================================================

    protected virtual bool CanShowPanel(string id) =>
        GameSettings.ShowTutorial && PlayerPrefs.GetInt(SEEN_PREFIX + id, 0) == 0;

    protected virtual void MarkSeen(string id)
    {
        PlayerPrefs.SetInt(SEEN_PREFIX + id, 1);
        PlayerPrefs.Save();
    }

    public virtual void ClearSeen()
    {
        PlayerPrefs.DeleteKey(SEEN_PREFIX + START_ID);
        foreach (GuideArea area in this._Areas) PlayerPrefs.DeleteKey(SEEN_PREFIX + area.Id);
    }

    // Chọn object trong Scene: vòng xanh là chỗ hiện bảng, vòng cam là chỗ mở panel lần đầu
    protected virtual void OnDrawGizmosSelected()
    {
        foreach (GuideArea area in this._Areas)
        {
            Gizmos.color = new Color(.3f, .8f, 1f);
            Gizmos.DrawWireSphere(area.Point, area.CardRadius);
            Gizmos.color = new Color(1f, .6f, .1f);
            Gizmos.DrawWireSphere(area.Point, area.PanelRadius);
            Gizmos.DrawWireCube(area.Inside.center, area.Inside.size);
        }
    }
}
