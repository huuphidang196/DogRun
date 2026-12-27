using UnityEngine;

/// <summary>
/// Lúc nào thì mời mua: sổ vừa đầy, cá to đứt dây lần thứ ba, quán hết chỗ ngồi, vừa xong một chương.
/// Mỗi lời mời một ngày hiện tối đa một lần, không bao giờ chen ngang lúc đang bị rượt.
/// </summary>
public class OfferManager : StandMonoBehaviour
{
    [SerializeField] protected UIBookPanel _Book;
    [SerializeField] protected int _BreakCount = 3;
    [Tooltip("Một lượt bưng bê có chừng này khách không còn chỗ ngồi thì nhắc mua thêm bàn")]
    [SerializeField] protected int _NoSeatCount = 2;
    [Tooltip("Xong chương truyện thì chờ chừng này giây rồi mới nhắc ghé cửa hàng")]
    [SerializeField] protected float _ChapterDelay = 6f;

    private bool _IsBookWaiting;
    private int _Breaks;
    private string _Waiting;
    private float _WaitTime;

    protected override void OnEnable()
    {
        base.OnEnable();
        MemoryBook.OnFull += this.HandleFull;
        LakeFishingManager.OnMissed += this.HandleMissed;
        EateryServe.OnRoundEnded += this.HandleServed;
        ChapterManager.OnChapterDone += this.HandleChapter;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        MemoryBook.OnFull -= this.HandleFull;
        LakeFishingManager.OnMissed -= this.HandleMissed;
        EateryServe.OnRoundEnded -= this.HandleServed;
        ChapterManager.OnChapterDone -= this.HandleChapter;
    }

    protected virtual void HandleFull() => this._IsBookWaiting = true;

    protected virtual void HandleMissed(FishMiss miss)
    {
        if (miss != FishMiss.LineBroke || LakeFishingManager.HasSuperRod || ++this._Breaks < this._BreakCount) return;

        this._Breaks = 0;
        if (this.CanOffer("rod")) UIToast.ShowKey("offer.rod");
    }

    protected virtual void HandleServed(int noSeat)
    {
        if (noSeat < this._NoSeatCount || ShopService.IsOwned("eat_table3") && ShopService.IsOwned("eat_table4")) return;
        this._Waiting = "table";
        this._WaitTime = 1.5f;
    }

    protected virtual void HandleChapter()
    {
        this._Waiting = "shop";
        this._WaitTime = this._ChapterDelay;
    }

    // Chờ bảng đang mở đóng lại rồi mới nhắc
    protected virtual void TickToast()
    {
        if (string.IsNullOrEmpty(this._Waiting) || GamePause.IsPaused) return;

        this._WaitTime -= Time.deltaTime;
        if (this._WaitTime > 0f) return;

        if (this.CanOffer(this._Waiting)) UIToast.ShowKey("offer." + this._Waiting);
        this._Waiting = null;
    }

    protected virtual void Update()
    {
        this.TickToast();
        if (!this._IsBookWaiting || GamePause.IsPaused || DogPack.ChaserCount > 0 || Chaser.IsAnyHunting(WorldProp.PlayerFoot, 20f)) return;

        this._IsBookWaiting = false;
        if (this.CanOffer("book")) this._Book.Show(true);
    }

    protected virtual bool CanOffer(string id)
    {
        if (Life.GetToday("offer_" + id) > 0) return false;
        Life.AddToday("offer_" + id);
        return true;
    }
}
