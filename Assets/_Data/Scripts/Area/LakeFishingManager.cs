using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class LakeFishingManager : StandMonoBehaviour
{
    [Header("References")]
    [SerializeField] protected PolygonCollider2D _Fishing_Area_Collider;
    [SerializeField] private FishingConfigSO _fishingConfigSO;

    [Header("Bool")]
    private bool _isFishing;
    [SerializeField] protected bool isAutoFishing = false;
    public bool IsAutoFishing => this.isAutoFishing;

    [Header("OutSide")]
    [SerializeField] protected Vector3 _Pos_Player_Fishing = new Vector3(74f, -30f, 0);
    [SerializeField] protected int _FishingFaceDir = 1;               // hướng mặt nước so với chỗ ngồi câu: 1 = bên phải, -1 = bên trái
    public int FishingFaceDir => this._FishingFaceDir >= 0 ? 1 : -1;

    [Header("Catch (ăn mừng trước khi hiện bảng Câu được)")]
    [SerializeField] protected int _BigCatchMinFish = 3;            // câu được từ chừng này con trở lên: đứng bật dậy giơ cá, ít hơn: ngồi ôm cá
    [SerializeField] protected float _CelebrateTime = 1.8f;         // từ lúc cá cắn câu tới lúc hiện bảng (ngồi ôm cá), khớp clip Player_04_Catch 1,3 giây + 0,5 giây ôm cá
    [SerializeField] protected float _CelebrateBigTime = 2.3f;      // như trên khi đứng dậy mừng
    [SerializeField] protected float _PanelWaitMax = 8f;            // bảng không báo đã tắt thì sau chừng này giây vẫn câu tiếp

    private bool _isCatching;
    private bool _isBigCatch;
    private bool _panelClosed;
    private Coroutine _catchRoutine;

    public bool IsCatching => this._isCatching;                     // từ lúc cá cắn câu tới khi bảng Câu được tắt
    public bool IsBigCatch => this._isBigCatch;

    protected override void LoadComponents()
    {
        base.LoadComponents();

        this.LoadFishingAreaCollider();
        this.LoadFishingConfigSO();
    }

    protected virtual void LoadFishingConfigSO()
    {
        if (this._fishingConfigSO != null) return;

        this._fishingConfigSO = Resources.Load<FishingConfigSO>("SO/Area/FishingConfigSO");
    }

    protected virtual void LoadFishingAreaCollider()
    {
        if (this._Fishing_Area_Collider != null) return;

        this._Fishing_Area_Collider = GetComponentInChildren<PolygonCollider2D>();
    }

    public virtual bool CheckPlayerInPlotFishingArea() => this._Fishing_Area_Collider.OverlapPoint(PlayerCtrl.Instance.transform.position);

    public virtual bool SetAutoFishing()
    {
        // Bản mới: đang ôm đồ thì hai tay bận, đem trả xong rồi mới câu
        if (this.IsGame && !this.isAutoFishing && QuestManager.Instance != null && QuestManager.Instance.PlayerCarry.IsCarrying)
        {
            UIToast.ShowKey("fish.busy");
            return false;
        }

        return this.isAutoFishing = !this.isAutoFishing;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        UICenterFishingAchivement.OnPanelClosed += this.HandlePanelClosed;
    }

    private void Update()
    {
        RefreshFishingState();
    }

    private void RefreshFishingState()
    {
        bool canFish = this.isAutoFishing && this.CheckPlayerInPlotFishingArea();

        // Bản mới: bị đưa đi chỗ khác giữa chừng thì cất cần, không ngồi câu giữa đường
        if (this.IsGame && this.isAutoFishing && !canFish) this.isAutoFishing = false;

        if (canFish && !_isFishing)
        {
            StartFishing();
        }
        else if (!canFish && _isFishing)
        {
            StopFishing();
        }
    }

    private void StartFishing()
    {
        _isFishing = true;

        if (this.IsGame) this.StartGame();
        else ScheduleNextCatch();
    }

    private void StopFishing()
    {
        _isFishing = false;

        if (this.IsGame) this.StopGame();

        // lượt đang ăn mừng (cá đã cắn câu) vẫn chạy hết để nhận cá, chỉ huỷ lượt chờ kế tiếp
        CancelInvoke(nameof(CatchFish));
    }

    private void ScheduleNextCatch()
    {
        if (!_isFishing) return;

        // đang ăn mừng thì lượt sau được hẹn khi bảng Câu được tắt
        if (_isCatching) return;

        //Set pos
        PlayerCtrl.Instance.transform.position = this._Pos_Player_Fishing;

        float waitTime = _fishingConfigSO.RandomWaitTime;
        CancelInvoke(nameof(CatchFish));
        Invoke(nameof(CatchFish), waitTime);
    }

    private void CatchFish()
    {
        if (!_isFishing ||
            !this.isAutoFishing ||
            !this.CheckPlayerInPlotFishingArea())
        {
            StopFishing();
            return;
        }

        if (_isCatching) return;

        _catchRoutine = StartCoroutine(this.CatchRoutine(_fishingConfigSO.RandomFishAmount));
    }

    // Cá cắn câu -> nhân vật giật cần, ăn mừng -> cộng cá (bảng Câu được hiện lúc này) -> chờ bảng tắt -> câu lượt sau
    private IEnumerator CatchRoutine(int fishAmount)
    {
        _isCatching = true;
        _isBigCatch = fishAmount >= this._BigCatchMinFish;
        _panelClosed = false;

        yield return new WaitForSeconds(_isBigCatch ? this._CelebrateBigTime : this._CelebrateTime);

        bool added = PlayerCtrl.Instance != null &&
                     PlayerCtrl.Instance.PlayerInventory != null &&
                     PlayerCtrl.Instance.PlayerInventory.AddItem(ItemType.Fish, fishAmount);

        // không cộng được cá thì không có bảng nào để chờ
        float waited = 0f;
        while (added && !_panelClosed && waited < this._PanelWaitMax)
        {
            waited += Time.deltaTime;
            yield return null;
        }

        _isCatching = false;
        _catchRoutine = null;

        // Lên lịch cho lượt câu tiếp theo (nếu người chơi vẫn đang câu).
        ScheduleNextCatch();
    }

    private void HandlePanelClosed()
    {
        _panelClosed = true;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        UICenterFishingAchivement.OnPanelClosed -= this.HandlePanelClosed;
        CancelInvoke(nameof(CatchFish));
        if (_catchRoutine != null) StopCoroutine(_catchRoutine);
        _catchRoutine = null;
        _isCatching = false;
        _isFishing = false;
    }
}
