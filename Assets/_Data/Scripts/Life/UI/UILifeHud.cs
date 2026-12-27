using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Các nút nhỏ ở góc trên: sổ kỷ niệm, sổ mùa. Có gì mới thì hiện chấm đỏ.
/// Ở ruộng thì có thêm nút xem quảng cáo cho cây chín ngay.
/// </summary>
public class UILifeHud : StandMonoBehaviour
{
    [SerializeField] protected Button _ButtonBook;
    [SerializeField] protected GameObject _BookMark;
    [SerializeField] protected Button _ButtonSeason;
    [SerializeField] protected GameObject _SeasonMark;
    [SerializeField] protected UIBookPanel _Book;
    [SerializeField] protected UISeasonPanel _Season;
    [SerializeField] protected Button _ButtonGrow;
    [SerializeField] protected GameObject _BoostRoot;
    [SerializeField] protected TMP_Text _TextBoost;

    private bool _HasNewMemory;
    private float _Timer;

    protected override void Start()
    {
        base.Start();
        this._ButtonBook.onClick.AddListener(() => { this._HasNewMemory = false; this._Book.Show(); });
        this._ButtonSeason.onClick.AddListener(() => this._Season.Show());
        this._ButtonGrow.onClick.AddListener(this.ClickGrow);
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        MemoryBook.OnAdded += this.HandleAdded;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        MemoryBook.OnAdded -= this.HandleAdded;
    }

    protected virtual void HandleAdded(MemorySO memory, bool isShown) => this._HasNewMemory = true;

    protected virtual void ClickGrow()
    {
        AdsManager.ShowRewarded(AdPlace.FastGrow, () =>
        {
            FarmingPlantManager.Instance.RipenAll();
            UIToast.ShowKey("farm.ripe");
        });
    }

    protected virtual void Update()
    {
        // Đang ăn kem chạy nhanh: hiện còn bao nhiêu giây
        float boost = PlayerBuff.BoostLeft;
        if (this._BoostRoot.activeSelf != boost > 0f) this._BoostRoot.SetActive(boost > 0f);
        if (boost > 0f) this._TextBoost.text = Mathf.CeilToInt(boost).ToString();

        this._Timer -= Time.unscaledDeltaTime;
        if (this._Timer > 0f) return;
        this._Timer = .4f;

        this._BookMark.SetActive(this._HasNewMemory);
        this._SeasonMark.SetActive(SeasonPass.HasGiftWaiting);

        FarmingPlantManager farm = FarmingPlantManager.Instance;
        bool isGrow = farm != null && PlayerCtrl.Instance != null && farm.CheckPlayerInPlot() && farm.HasGrowingPlot() && AdsManager.CanShowRewarded(AdPlace.FastGrow);
        this._ButtonGrow.gameObject.SetActive(isGrow);
    }
}
