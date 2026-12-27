using UnityEngine;

/// <summary>
/// Khung sáng quanh ô ruộng đang chọn: bốn góc vàng có mầm lá nhịp nhẹ ra vào,
/// quầng sáng đổi màu theo việc cần làm (gieo, tưới, gặt).
/// Chuyển sang ô khác hay ô vừa đổi việc thì khung nảy vào một cái cho dễ nhận ra.
/// </summary>
public class PlotFrameFx : FarmingPlantAbstract
{
    [Tooltip("Bốn góc: trên trái, trên phải, dưới trái, dưới phải")]
    [SerializeField] protected SpriteRenderer[] _Corners = new SpriteRenderer[4];
    [SerializeField] protected SpriteRenderer _Glow;

    [Header("Nhịp")]
    [SerializeField] protected float _BreathDistance = 0.07f;
    [SerializeField] protected float _BreathSpeed = 3.6f;
    [SerializeField] protected float _PopTime = 0.3f;
    [SerializeField] protected float _PopDistance = 0.55f;

    [Header("Màu quầng sáng")]
    [SerializeField] protected Color _ColorSow = new Color(1f, 0.95f, 0.6f);
    [SerializeField] protected Color _ColorWater = new Color(0.5f, 0.88f, 1f);
    [SerializeField] protected Color _ColorHarvest = new Color(1f, 0.82f, 0.25f);
    [Range(0f, 1f)]
    [SerializeField] protected float _GlowAlpha = 0.9f;

    private static readonly Vector2[] DIRECTIONS =
    {
        new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(-1f, -1f), new Vector2(1f, -1f)
    };

    private PlotData _Plot;
    private PlotState _State;
    private float _Timer;

    protected override void OnEnable()
    {
        base.OnEnable();

        this._Plot = null;
        this._Timer = 0f;
        this.Refresh();
    }

    protected virtual void LateUpdate() => this.Refresh();

    protected virtual void Refresh()
    {
        PlotData plot = this._FarmingPlantManager != null ? this._FarmingPlantManager.CurrentPlotData : null;
        if (plot == null) return;

        if (plot != this._Plot || plot.State != this._State)
        {
            this._Plot = plot;
            this._State = plot.State;
            this._Timer = 0f;
        }

        this._Timer += Time.deltaTime;

        float pop = Mathf.Clamp01(this._Timer / this._PopTime);
        float breath = 0.5f + 0.5f * Mathf.Sin(this._Timer * this._BreathSpeed);
        float distance = this._PopDistance * (1f - EaseOutBack(pop)) + this._BreathDistance * breath;

        for (int i = 0; i < this._Corners.Length && i < DIRECTIONS.Length; i++)
        {
            if (this._Corners[i] == null) continue;

            this._Corners[i].transform.localPosition = DIRECTIONS[i] * distance;
            this._Corners[i].color = new Color(1f, 1f, 1f, pop);
        }

        if (this._Glow == null) return;

        Color color = this.GetGlowColor(plot.State);
        color.a = this._GlowAlpha * pop * Mathf.Lerp(0.55f, 1f, breath);
        this._Glow.color = color;
    }

    protected virtual Color GetGlowColor(PlotState state)
    {
        switch (state)
        {
            case PlotState.Plowed: return this._ColorWater;
            case PlotState.Harvestable: return this._ColorHarvest;
            default: return this._ColorSow;
        }
    }

    // Vọt quá một chút rồi lùi về
    private static float EaseOutBack(float t)
    {
        const float BACK = 1.70158f;
        t -= 1f;
        return 1f + (BACK + 1f) * t * t * t + BACK * t * t;
    }
}
