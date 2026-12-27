using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Dãy nút chọn một (VD: Trái / Phải). Nút đang chọn hiện nền đậm, chữ sáng.
/// </summary>
public class UISegmentGroup : StandMonoBehaviour
{
    [SerializeField] protected List<Button> _Buttons = new List<Button>();
    [SerializeField] protected List<Image> _Highlights = new List<Image>();
    [SerializeField] protected List<TMP_Text> _Texts = new List<TMP_Text>();

    [SerializeField] protected Color _ColorSelected = Color.white;
    [SerializeField] protected Color _ColorNormal = new Color(.42f, .29f, .16f);

    [SerializeField] protected int _Index;
    public int Index => this._Index;

    public event Action<int> OnValueChanged;

    protected override void Start()
    {
        base.Start();

        for (int i = 0; i < this._Buttons.Count; i++)
        {
            int index = i;
            this._Buttons[i].onClick.AddListener(() => this.Select(index));
        }
    }

    protected virtual void Select(int index)
    {
        if (index == this._Index) return;

        this.SetValue(index);
        this.OnValueChanged?.Invoke(index);
    }

    /// <summary>Đặt lựa chọn từ code, không phát sự kiện.</summary>
    public virtual void SetValue(int index)
    {
        this._Index = index;

        for (int i = 0; i < this._Buttons.Count; i++)
        {
            if (i < this._Highlights.Count) this._Highlights[i].enabled = i == index;
            if (i < this._Texts.Count) this._Texts[i].color = i == index ? this._ColorSelected : this._ColorNormal;
        }
    }
}
