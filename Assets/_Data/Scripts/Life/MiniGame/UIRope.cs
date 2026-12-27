using UnityEngine;
using UnityEngine.UI;

/// <summary>Sợi dây cong giữa hai điểm, võng lên hoặc xuống theo SetHeight (-1..1).</summary>
[RequireComponent(typeof(CanvasRenderer))]
public class UIRope : MaskableGraphic
{
    private const int SEGMENTS = 28;

    [SerializeField] protected Vector2 _From = new Vector2(-300f, 0f);
    [SerializeField] protected Vector2 _To = new Vector2(300f, 0f);
    [Tooltip("Điểm giữa cao nhất và thấp nhất so với đường nối hai tay")]
    [SerializeField] protected float _Up = 250f;
    [SerializeField] protected float _Down = 190f;
    [SerializeField] protected float _HandUp = 60f;
    [SerializeField] protected float _Width = 9f;

    private float _Height = 1f;

    public virtual void SetHeight(float height)
    {
        this._Height = height;
        this.SetVerticesDirty();
    }

    public virtual void SetPoints(Vector2 from, Vector2 to)
    {
        this._From = from;
        this._To = to;
        this.SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper helper)
    {
        helper.Clear();
        float bend = this._Height >= 0f ? this._Up * this._Height : this._Down * this._Height;
        Vector2 hand = Vector2.up * this._HandUp * this._Height;
        Vector2 before = Vector2.zero;

        for (int i = 0; i <= SEGMENTS; i++)
        {
            float t = i / (float)SEGMENTS;
            Vector2 point = this.GetPoint(t, bend, hand);
            Vector2 direction = (this.GetPoint(Mathf.Min(1f, t + .02f), bend, hand) - this.GetPoint(Mathf.Max(0f, t - .02f), bend, hand)).normalized;
            Vector2 side = new Vector2(-direction.y, direction.x) * this._Width * .5f;

            helper.AddVert(point + side, this.color, Vector2.zero);
            helper.AddVert(point - side, this.color, Vector2.zero);

            if (i > 0)
            {
                int index = i * 2;
                helper.AddTriangle(index - 2, index - 1, index);
                helper.AddTriangle(index, index - 1, index + 1);
            }

            before = point;
        }
    }

    protected virtual Vector2 GetPoint(float t, float bend, Vector2 hand) =>
        Vector2.Lerp(this._From, this._To, t) + hand + Vector2.up * bend * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * Mathf.PI)), .72f);
}
