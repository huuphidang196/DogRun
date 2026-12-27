using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Nút hành động ở góc nút bấm: đổi hình và chữ theo chỗ Tí đang đứng gần (nói chuyện, trốn, xem bảng tin...).
/// </summary>
public class UIActionButton : StandMonoBehaviour
{
    [SerializeField] protected RectTransform _Root;
    [SerializeField] protected CanvasGroup _Group;
    [SerializeField] protected Button _Button;
    [SerializeField] protected Image _Icon;
    [SerializeField] protected TMP_Text _Text;
    [Tooltip("Nền của dòng chữ, chữ hai dòng thì cao hơn")]
    [SerializeField] protected RectTransform _Plate;
    [SerializeField] protected Vector2 _PlateHeight = new Vector2(58f, 92f);
    [SerializeField] protected Sprite _DefaultIcon;

    private float _Shown;

    protected override void Start()
    {
        base.Start();
        this._Button.onClick.AddListener(this.Click);
        this.Apply();
    }

    protected virtual void Click()
    {
        if (InteractManager.Instance != null) InteractManager.Instance.UseCurrent();
    }

    protected virtual void Update()
    {
        Interactable current = InteractManager.Instance != null ? InteractManager.Instance.Current : null;

        if (current != null)
        {
            this._Icon.sprite = current.Icon != null ? current.Icon : this._DefaultIcon;
            string label = current.LabelText;
            if (this._Text.text != label) this.ShowLabel(label);
        }

        float goal = current != null ? 1f : 0f;
        if (Mathf.Approximately(this._Shown, goal)) return;

        this._Shown = Mathf.MoveTowards(this._Shown, goal, Time.unscaledDeltaTime * 7f);
        this.Apply();
    }

    protected virtual void ShowLabel(string label)
    {
        this._Text.text = label;
        if (this._Plate == null) return;

        float height = label.IndexOf('\n') >= 0 ? this._PlateHeight.y : this._PlateHeight.x;
        this._Plate.sizeDelta = new Vector2(this._Plate.sizeDelta.x, height);
        this._Text.rectTransform.sizeDelta = new Vector2(this._Text.rectTransform.sizeDelta.x, height - 6f);
    }

    protected virtual void Apply()
    {
        this._Group.alpha = this._Shown;
        this._Group.interactable = this._Group.blocksRaycasts = this._Shown > .5f;
        this._Root.localScale = Vector3.one * (this._Shown + .18f * Mathf.Sin(this._Shown * Mathf.PI));
    }
}
