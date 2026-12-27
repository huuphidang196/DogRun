using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bảng chỉ dẫn nhỏ: tới gần ruộng, bến câu, chợ, sân chó thì trượt xuống, mũi tên chỉ đúng hướng đi.
/// </summary>
public class UIAreaCard : StandMonoBehaviour
{
    [SerializeField] protected RectTransform _Root;
    [SerializeField] protected CanvasGroup _Group;
    [SerializeField] protected Image _Icon;
    [SerializeField] protected TMP_Text _Text;
    [SerializeField] protected RectTransform _Arrow;
    [SerializeField] protected float _SlideDistance = 60f;
    [SerializeField] protected float _Speed = 4.5f;

    private GuideArea _Area;
    private Vector2 _HomePosition;
    private float _Shown;

    protected override void Awake()
    {
        base.Awake();
        this._HomePosition = this._Root.anchoredPosition;
        this._Group.alpha = 0f;
    }

    public virtual void SetArea(GuideArea area)
    {
        if (area == this._Area) return;

        this._Area = area;
        if (area == null) return;

        this._Icon.sprite = area.CardIcon;
        this._Icon.enabled = area.CardIcon != null;
        this._Text.text = LanguageManager.Get(area.CardKey);
        AudioManager.Play(SoundId.UI_CARD);
    }

    protected virtual void Update()
    {
        bool isShow = this._Area != null && !GamePause.IsPaused;

        this._Shown = Mathf.MoveTowards(this._Shown, isShow ? 1f : 0f, Time.unscaledDeltaTime * this._Speed);

        float smooth = Mathf.SmoothStep(0f, 1f, this._Shown);
        this._Group.alpha = smooth;
        this._Root.anchoredPosition = this._HomePosition + Vector2.up * this._SlideDistance * (1f - smooth);

        if (this._Area == null || PlayerCtrl.Instance == null) return;

        Vector2 direction = this._Area.Point - (Vector2)PlayerCtrl.Instance.transform.position;
        if (direction.sqrMagnitude < .01f) return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        this._Arrow.localRotation = Quaternion.Slerp(
            this._Arrow.localRotation,
            Quaternion.Euler(0f, 0f, angle),
            1f - Mathf.Exp(-10f * Time.unscaledDeltaTime)
        );
    }
}
