using UnityEngine;

/// <summary>
/// Phóng hình cho phủ kín khung cha mà không méo, dù màn hình dài hay vuông.
/// </summary>
public class UICover : StandMonoBehaviour
{
    [SerializeField] protected RectTransform _Rect;
    [Tooltip("Rộng chia cao của hình gốc")]
    [SerializeField] protected float _Aspect = 16f / 9f;
    [Tooltip("Phóng dư ra một chút để khi trôi nhẹ không lộ mép")]
    [SerializeField] protected float _Extra = 1.04f;

    private Vector2 _LastSize;

    protected override void LoadComponents()
    {
        base.LoadComponents();
        if (this._Rect == null) this._Rect = this.transform as RectTransform;
    }

    protected virtual void LateUpdate() => this.Apply();

    public virtual void Apply()
    {
        RectTransform parent = this._Rect.parent as RectTransform;
        if (parent == null) return;

        Vector2 size = parent.rect.size;
        if (size == this._LastSize || size.y <= 0f) return;
        this._LastSize = size;

        float width = Mathf.Max(size.x, size.y * this._Aspect) * this._Extra;
        this._Rect.sizeDelta = new Vector2(width, width / this._Aspect);
    }
}
