using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Thanh mục tiêu dưới ô tiền: đang phải làm gì, còn cách bao xa.
/// </summary>
public class UIObjectiveHud : StandMonoBehaviour
{
    [SerializeField] protected CanvasGroup _Group;
    [SerializeField] protected Image _Icon;
    [SerializeField] protected TMP_Text _TextObjective;
    [SerializeField] protected TMP_Text _TextDistance;

    private int _ShownDistance = -1;
    private float _Punch;

    protected override void OnEnable()
    {
        base.OnEnable();

        MissionManager.OnChanged += this.Refresh;
        Objective.OnChanged += this.Refresh;
        LanguageManager.OnLanguageChanged += this.Refresh;
        this.Refresh();
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        MissionManager.OnChanged -= this.Refresh;
        Objective.OnChanged -= this.Refresh;
        LanguageManager.OnLanguageChanged -= this.Refresh;
    }

    protected virtual void Refresh()
    {
        IObjectiveSource source = Objective.Current;
        bool isShow = source != null && source.IsObjectiveShown;

        this._Group.alpha = isShow ? 1f : 0f;
        if (!isShow) return;

        Sprite icon = source.GetObjectiveIcon();
        string text = source.GetObjectiveText();

        // Chỉ nảy lên khi đổi mục tiêu, không nảy mỗi lần nhặt thêm một món
        if (this._TextObjective.text != text) this._Punch = 1f;

        this._Icon.sprite = icon;
        this._Icon.enabled = icon != null;
        this._TextObjective.text = text;
        this._ShownDistance = -1;
    }

    protected virtual void Update()
    {
        // Đổi mục tiêu thì nảy lên một nhịp cho dễ nhận ra
        this._Punch = Mathf.MoveTowards(this._Punch, 0f, Time.unscaledDeltaTime * 2.2f);
        this.transform.localScale = Vector3.one * (1f + .1f * Mathf.Sin(this._Punch * Mathf.PI));

        IObjectiveSource source = Objective.Current;
        if (source == null || !source.IsObjectiveShown || PlayerCtrl.Instance == null) return;

        int distance = source.TryGetTarget(out Vector2 target)
            ? Mathf.RoundToInt(Vector2.Distance(PlayerCtrl.Instance.transform.position, target))
            : 0;

        if (distance == this._ShownDistance) return;

        this._ShownDistance = distance;
        this._TextDistance.text = distance > 0 ? distance + "m" : "";
    }
}
