using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hình đổi theo ngôn ngữ, dùng cho logo: tiếng Việt là "Chạy đi, Cậu Vàng kìa!", tiếng Anh là "Dog Run".
/// Hai hình khác tỉ lệ thì vẫn nằm gọn trong khung, không bị méo (bật Preserve Aspect của Image).
/// </summary>
public class LocalizedImage : StandMonoBehaviour
{
    [SerializeField] protected Image _Image;
    [SerializeField] protected Sprite _Vietnamese;
    [SerializeField] protected Sprite _English;

    protected override void LoadComponents()
    {
        base.LoadComponents();
        if (this._Image == null) this._Image = GetComponent<Image>();
    }

    protected override void OnEnable()
    {
        base.OnEnable();

        LanguageManager.OnLanguageChanged += this.Refresh;
        this.Refresh();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        LanguageManager.OnLanguageChanged -= this.Refresh;
    }

    protected virtual void Refresh()
    {
        Sprite sprite = LanguageManager.Current == GameLanguage.English ? this._English : this._Vietnamese;
        if (this._Image != null && sprite != null) this._Image.sprite = sprite;
    }
}
