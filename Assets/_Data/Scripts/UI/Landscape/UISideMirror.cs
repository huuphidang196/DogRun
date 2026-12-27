using UnityEngine;

/// <summary>
/// Gắn vào các nút ở góc dưới. Joystick nằm bên phải thì nút ở bên trái như đã đặt trong scene;
/// người chơi đổi joystick sang trái trong Cài đặt thì các nút này tự lật sang phải.
/// </summary>
public class UISideMirror : StandMonoBehaviour
{
    [SerializeField] protected RectTransform _Rect;

    private Vector2 _AnchorMin, _AnchorMax, _Pivot, _Position;
    private bool _IsSaved;

    protected override void LoadComponents()
    {
        base.LoadComponents();

        if (this._Rect == null) this._Rect = this.transform as RectTransform;
    }

    protected override void OnEnable()
    {
        base.OnEnable();

        this.SaveOrigin();
        GameSettings.OnChanged += this.Apply;
        this.Apply();
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        GameSettings.OnChanged -= this.Apply;
    }

    protected virtual void SaveOrigin()
    {
        if (this._IsSaved || this._Rect == null) return;

        this._AnchorMin = this._Rect.anchorMin;
        this._AnchorMax = this._Rect.anchorMax;
        this._Pivot = this._Rect.pivot;
        this._Position = this._Rect.anchoredPosition;
        this._IsSaved = true;
    }

    protected virtual void Apply()
    {
        if (!this._IsSaved) return;

        bool isMirror = !GameSettings.JoystickOnRight;

        this._Rect.anchorMin = isMirror ? new Vector2(1f - this._AnchorMax.x, this._AnchorMin.y) : this._AnchorMin;
        this._Rect.anchorMax = isMirror ? new Vector2(1f - this._AnchorMin.x, this._AnchorMax.y) : this._AnchorMax;
        this._Rect.pivot = isMirror ? new Vector2(1f - this._Pivot.x, this._Pivot.y) : this._Pivot;
        this._Rect.anchoredPosition = isMirror ? new Vector2(-this._Position.x, this._Position.y) : this._Position;
    }
}
