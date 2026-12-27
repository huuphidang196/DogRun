using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Viền sáng của thứ đang được chọn: bật lên thì nảy ra một nhịp, sau đó thở nhẹ để mắt dễ nhận ra.
/// </summary>
public class UIGlowPulse : StandMonoBehaviour
{
    [SerializeField] protected Graphic _Graphic;
    [SerializeField] protected float _Speed = 5f;
    [SerializeField, Range(0f, .2f)] protected float _Scale = .025f;
    [SerializeField, Range(0f, 1f)] protected float _MinAlpha = .93f;

    private float _Time;

    protected override void LoadComponents()
    {
        base.LoadComponents();

        if (this._Graphic == null) this._Graphic = GetComponent<Graphic>();
    }

    protected override void OnEnable()
    {
        base.OnEnable();

        this._Time = 0f;
        this.Apply();
    }

    protected virtual void Update()
    {
        this._Time += Time.unscaledDeltaTime;
        this.Apply();
    }

    protected virtual void Apply()
    {
        float wave = .5f + .5f * Mathf.Sin(this._Time * this._Speed);
        float pop = .12f * Mathf.Exp(-this._Time * 9f);

        this.transform.localScale = Vector3.one * (1f + pop + this._Scale * wave);

        if (this._Graphic == null) return;

        Color color = this._Graphic.color;
        color.a = Mathf.Lerp(1f, this._MinAlpha, wave);
        this._Graphic.color = color;
    }
}
