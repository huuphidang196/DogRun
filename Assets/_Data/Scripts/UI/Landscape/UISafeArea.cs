using UnityEngine;

/// <summary>
/// Co khung UI vào vùng an toàn của màn hình (tránh lỗ camera, góc bo), tự cập nhật khi xoay máy.
/// </summary>
public class UISafeArea : StandMonoBehaviour
{
    [SerializeField] protected RectTransform _Rect;

    private Rect _LastSafeArea;
    private Vector2Int _LastScreen;

    protected override void LoadComponents()
    {
        base.LoadComponents();

        if (this._Rect == null) this._Rect = this.transform as RectTransform;
    }

    protected virtual void Update()
    {
        Vector2Int screen = new Vector2Int(Screen.width, Screen.height);

        if (Screen.safeArea == this._LastSafeArea && screen == this._LastScreen) return;

        this._LastSafeArea = Screen.safeArea;
        this._LastScreen = screen;

        this.Apply();
    }

    protected virtual void Apply()
    {
        if (this._Rect == null || this._LastScreen.x <= 0 || this._LastScreen.y <= 0) return;

        Vector2 size = this._LastScreen;

        this._Rect.anchorMin = this._LastSafeArea.min / size;
        this._Rect.anchorMax = this._LastSafeArea.max / size;
        this._Rect.offsetMin = Vector2.zero;
        this._Rect.offsetMax = Vector2.zero;
    }
}
