using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Dòng quyền riêng tư trong bảng Cài đặt: mở trang chính sách, và cho đổi lại lựa chọn quảng cáo.
/// Nút thứ hai chỉ hiện ở nơi luật bắt buộc (châu Âu...), Google tự cho biết; nơi khác thì nút chính sách nằm một mình.
/// </summary>
public class UIPrivacyButtons : StandMonoBehaviour
{
    [SerializeField] protected Button _ButtonPolicy;
    [SerializeField] protected Button _ButtonAdChoices;
    [SerializeField] protected float _FullWidth = 404f;
    [SerializeField] protected float _Gap = 10f;

    protected override void Start()
    {
        base.Start();
        this._ButtonPolicy.onClick.AddListener(this.OpenPolicy);
        this._ButtonAdChoices.onClick.AddListener(AdsManager.ShowAdChoices);
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        this.Refresh();
    }

    protected virtual void Refresh()
    {
        bool isPolicy = AdsManager.PrivacyUrl != "";
        bool isChoices = AdsManager.CanChangeAdChoices;

        this._ButtonPolicy.gameObject.SetActive(isPolicy);
        this._ButtonAdChoices.gameObject.SetActive(isChoices);

        bool isBoth = isPolicy && isChoices;
        this.Place(this._ButtonPolicy, isBoth, -1f);
        this.Place(this._ButtonAdChoices, isBoth, 1f);
    }

    protected virtual void Place(Button button, bool isHalf, float side)
    {
        RectTransform rect = (RectTransform)button.transform;
        float width = isHalf ? (this._FullWidth - this._Gap) * .5f : this._FullWidth;
        rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
        rect.anchoredPosition = new Vector2(isHalf ? side * (width + this._Gap) * .5f : 0f, rect.anchoredPosition.y);
    }

    protected virtual void OpenPolicy()
    {
        if (AdsManager.PrivacyUrl != "") Application.OpenURL(AdsManager.PrivacyUrl);
    }
}
