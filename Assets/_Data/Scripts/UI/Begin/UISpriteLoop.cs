using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Chạy lần lượt các hình trên một Image (hoạt ảnh nhỏ trên giao diện). Dùng thời gian thật nên không bị tạm dừng.
/// </summary>
public class UISpriteLoop : StandMonoBehaviour
{
    [SerializeField] protected Image _Image;
    [SerializeField] protected List<Sprite> _Sprites = new List<Sprite>();
    [Tooltip("Mỗi hình giữ bao lâu (giây). Ít số hơn số hình thì dùng lại số cuối")]
    [SerializeField] protected List<float> _Times = new List<float> { .08f };

    private int _Index;
    private float _Timer;

    protected override void LoadComponents()
    {
        base.LoadComponents();
        if (this._Image == null) this._Image = GetComponent<Image>();
    }

    protected override void OnEnable()
    {
        base.OnEnable();

        this._Index = 0;
        this._Timer = this.GetTime(0);
        if (this._Sprites.Count > 0) this._Image.sprite = this._Sprites[0];
    }

    protected virtual void Update()
    {
        if (this._Sprites.Count < 2) return;

        this._Timer -= Mathf.Min(Time.unscaledDeltaTime, .1f);
        if (this._Timer > 0f) return;

        this._Index = (this._Index + 1) % this._Sprites.Count;
        this._Timer += this.GetTime(this._Index);
        this._Image.sprite = this._Sprites[this._Index];
    }

    protected virtual float GetTime(int index)
    {
        return this._Times.Count == 0 ? .1f : Mathf.Max(.02f, this._Times[Mathf.Min(index, this._Times.Count - 1)]);
    }
}
