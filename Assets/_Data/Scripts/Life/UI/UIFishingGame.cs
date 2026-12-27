using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Các nút và thanh lúc câu cá bản mới: nút Giật to thế chỗ nút ném, nút Thu cần nhỏ bên cạnh, ô mồi,
/// và hai thanh khi giằng co với cá to (kéo cá vào bờ, dây căng).
/// </summary>
public class UIFishingGame : StandMonoBehaviour
{
    [SerializeField] protected GameObject _PullRoot;
    [SerializeField] protected Button _ButtonPull;
    [SerializeField] protected UIHoldArea _HoldPull;
    [SerializeField] protected TMP_Text _TextPull;
    [SerializeField] protected Image _PullLight;
    [SerializeField] protected GameObject _StopRoot;
    [SerializeField] protected Button _ButtonStop;

    [Tooltip("Ngôi sao trên nút Câu cá khi đã có Cần câu siêu cấp")]
    [SerializeField] protected GameObject _RodMark;
    [Tooltip("Viền vàng nằm sau nút Câu cá")]
    [SerializeField] protected GameObject _RodRing;

    [Header("Mồi")]
    [SerializeField] protected GameObject _BaitRoot;
    [SerializeField] protected Button _ButtonBait;
    [SerializeField] protected TMP_Text _TextBait;
    [SerializeField] protected Image _BaitLight;
    [SerializeField] protected Button _ButtonFreeBait;

    [Header("Giằng co")]
    [SerializeField] protected CanvasGroup _TugGroup;
    [SerializeField] protected RectTransform _HaulFill;
    [SerializeField] protected RectTransform _HaulFish;
    [SerializeField] protected RectTransform _StrainFill;
    [SerializeField] protected Image _StrainImage;
    [SerializeField] protected Gradient _StrainColor = new Gradient();
    [SerializeField] protected TMP_Text _TextTug;
    [SerializeField] protected float _BarWidth = 460f;

    private bool _WasHeld;

    private LakeFishingManager Lake => AreaManager.Instance != null ? AreaManager.Instance.LakeFishingManager : null;

    protected override void Start()
    {
        base.Start();
        this._ButtonPull.onClick.AddListener(() => { if (this.Lake != null && this.Lake.Phase != FishPhase.Tug) this.Lake.Pull(); });
        this._ButtonStop.onClick.AddListener(() => { if (this.Lake != null && this.Lake.IsAutoFishing) this.Lake.SetAutoFishing(); });
        this._ButtonBait.onClick.AddListener(this.ClickBait);
        this._ButtonFreeBait.onClick.AddListener(this.ClickFreeBait);
        this._TugGroup.alpha = 0f;
    }

    protected virtual void ClickBait()
    {
        if (this.Lake.HookBait())
        {
            AudioManager.Play(SoundId.PLACE);
            UIToast.ShowKey("fish.bait.on");
        }
        else if (Life.Data.BaitCasts <= 0) UIToast.ShowKey("fish.bait.none");
    }

    protected virtual void ClickFreeBait()
    {
        AdsManager.ShowRewarded(AdPlace.FreeBait, () =>
        {
            PlayerCtrl.Instance.PlayerInventory.AddItem(ItemType.SuperFishingBait, 1);
            UIToast.ShowKey("fish.bait.got");
        });
    }

    protected virtual void Update()
    {
        LakeFishingManager lake = this.Lake;
        bool isHere = lake != null && lake.IsGame && lake.CheckPlayerInPlotFishingArea();
        bool isFishing = isHere && lake.IsAutoFishing;
        bool isBusy = isFishing && lake.Phase == FishPhase.Celebrate;

        SetActive(this._PullRoot, isFishing && !isBusy);
        bool isRodShown = isHere && !isFishing && LakeFishingManager.HasSuperRod;
        SetActive(this._RodMark, isRodShown);
        SetActive(this._RodRing, isRodShown);
        SetActive(this._StopRoot, isFishing && !isBusy && lake.Phase != FishPhase.Tug);
        SetActive(this._BaitRoot, isHere && !isBusy && (!isFishing || lake.Phase != FishPhase.Tug));

        bool isTug = isFishing && lake.Phase == FishPhase.Tug;
        this._TugGroup.alpha = Mathf.MoveTowards(this._TugGroup.alpha, isTug ? 1f : 0f, Time.unscaledDeltaTime * 7f);
        if (!isHere) return;

        this.ShowBait();
        if (!isFishing) return;

        // Lúc giằng co: giữ nút là kéo, thả ra là chùng dây
        lake.IsHolding = isTug && this._HoldPull.IsHeld;
        if (isTug && this._HoldPull.IsHeld != this._WasHeld && this._HoldPull.IsHeld) AudioManager.Play(SoundId.REEL);
        this._WasHeld = this._HoldPull.IsHeld;

        bool isBite = lake.Phase == FishPhase.Bite;
        string label = LanguageManager.Get(isTug ? "fish.hold" : "fish.pull");
        if (this._TextPull.text != label) this._TextPull.text = label;
        this._PullLight.enabled = isBite || isTug && !lake.IsStruggling;
        this._PullRoot.transform.localScale = Vector3.one * (isBite ? 1f + .1f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 12f)) : 1f);

        if (isTug) this.ShowTug(lake);
    }

    protected virtual void ShowBait()
    {
        int casts = Life.Data.BaitCasts;
        int packs = PlayerCtrl.Instance.PlayerInventory.GetAmount(ItemType.SuperFishingBait);
        string text = casts > 0 ? string.Format(LanguageManager.Get("fish.bait.casts"), casts) : "x" + packs;
        if (this._TextBait.text != text) this._TextBait.text = text;

        this._BaitLight.enabled = casts > 0;
        SetActive(this._ButtonFreeBait.gameObject, casts <= 0 && packs <= 0 && AdsManager.CanShowRewarded(AdPlace.FreeBait));
    }

    protected virtual void ShowTug(LakeFishingManager lake)
    {
        this._HaulFill.sizeDelta = new Vector2(this._BarWidth * lake.Haul, this._HaulFill.sizeDelta.y);
        this._HaulFish.anchoredPosition = new Vector2(this._BarWidth * lake.Haul, this._HaulFish.anchoredPosition.y);
        this._HaulFish.localRotation = Quaternion.Euler(0f, 0f, lake.IsStruggling ? Mathf.Sin(Time.unscaledTime * 38f) * 18f : Mathf.Sin(Time.unscaledTime * 5f) * 4f);
        if (lake.CurrentFish != null) this._HaulFish.GetComponent<Image>().sprite = lake.CurrentFish.Icon;

        this._StrainFill.sizeDelta = new Vector2(this._BarWidth * lake.Strain, this._StrainFill.sizeDelta.y);
        this._StrainImage.color = this._StrainColor.Evaluate(lake.Strain);

        string text = LanguageManager.Get(lake.IsStruggling ? "fish.tug.let" : "fish.tug.pull");
        if (this._TextTug.text != text) this._TextTug.text = text;
    }

    private static void SetActive(GameObject target, bool isShow)
    {
        if (target != null && target.activeSelf != isShow) target.SetActive(isShow);
    }
}
