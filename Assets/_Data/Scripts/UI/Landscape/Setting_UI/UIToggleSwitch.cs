using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Công tắc bật / tắt bằng hai hình có sẵn.
/// </summary>
public class UIToggleSwitch : ButtonUIStandard
{
    [SerializeField] protected Image _Image;
    [SerializeField] protected Sprite _SpriteOn;
    [SerializeField] protected Sprite _SpriteOff;

    [SerializeField] protected bool _IsOn = true;
    public bool IsOn => this._IsOn;

    public event Action<bool> OnValueChanged;

    protected override void LoadComponents()
    {
        base.LoadComponents();

        if (this._Image == null) this._Image = GetComponent<Image>();
    }

    protected override void OnClick()
    {
        this.SetValue(!this._IsOn);
        this.OnValueChanged?.Invoke(this._IsOn);
    }

    /// <summary>Đặt trạng thái từ code, không phát sự kiện.</summary>
    public virtual void SetValue(bool isOn)
    {
        this._IsOn = isOn;

        if (this._Image != null) this._Image.sprite = isOn ? this._SpriteOn : this._SpriteOff;
    }
}
