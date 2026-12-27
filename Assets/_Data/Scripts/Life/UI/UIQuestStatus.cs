using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Dòng nhỏ dưới thanh mục tiêu khi đang làm việc làng: còn bao nhiêu giây, được mấy món, thanh nóng, thanh nước, thanh ồn.
/// Nút X để bỏ việc, bấm hai lần mới bỏ cho khỏi lỡ tay.
/// </summary>
public class UIQuestStatus : StandMonoBehaviour
{
    [SerializeField] protected CanvasGroup _Group;
    [SerializeField] protected RectTransform _Plate;
    [SerializeField] protected TMP_Text _Text;
    [SerializeField] protected GameObject _BarRoot;
    [SerializeField] protected RectTransform _BarFill;
    [SerializeField] protected Image _BarImage;
    [SerializeField] protected float _BarWidth = 220f;
    [Tooltip("Bề ngang khi có cả chữ và thanh, và khi chỉ có một trong hai")]
    [SerializeField] protected Vector2 _PlateWidth = new Vector2(520f, 284f);
    [SerializeField] protected Gradient _BarColor = new Gradient();
    [SerializeField] protected Button _ButtonCancel;
    [SerializeField] protected float _ConfirmTime = 3f;

    private float _ConfirmTimer;

    protected override void Start()
    {
        base.Start();
        this._ButtonCancel.onClick.AddListener(this.ClickCancel);
    }

    protected virtual void Update()
    {
        QuestManager quests = QuestManager.Instance;
        QuestStepRunner runner = quests != null && quests.Run != null ? quests.Runner : null;

        this._Group.alpha = Mathf.MoveTowards(this._Group.alpha, runner != null ? 1f : 0f, Time.unscaledDeltaTime * 6f);
        this._Group.blocksRaycasts = this._Group.interactable = runner != null;
        if (this._ConfirmTimer > 0f) this._ConfirmTimer -= Time.unscaledDeltaTime;
        if (runner == null) return;

        string progress = runner.Progress;
        float bar = runner.Bar;

        this._Plate.gameObject.SetActive(!string.IsNullOrEmpty(progress) || bar >= 0f);
        this._Text.gameObject.SetActive(!string.IsNullOrEmpty(progress));
        if (this._Text.text != progress) this._Text.text = progress;

        this._BarRoot.SetActive(bar >= 0f);

        float width = bar >= 0f && !string.IsNullOrEmpty(progress) ? this._PlateWidth.x : this._PlateWidth.y;
        if (!Mathf.Approximately(this._Plate.sizeDelta.x, width)) this._Plate.sizeDelta = new Vector2(width, this._Plate.sizeDelta.y);

        if (bar < 0f) return;

        this._BarFill.sizeDelta = new Vector2(this._BarWidth * Mathf.Clamp01(bar), this._BarFill.sizeDelta.y);
        this._BarImage.color = this._BarColor.Evaluate(Mathf.Clamp01(bar));
    }

    protected virtual void ClickCancel()
    {
        if (this._ConfirmTimer <= 0f)
        {
            this._ConfirmTimer = this._ConfirmTime;
            UIToast.ShowKey("quest.cancel");
            return;
        }

        this._ConfirmTimer = 0f;
        QuestManager.Instance.Cancel();
    }
}
