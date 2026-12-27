using UnityEngine;

/// <summary>
/// Món đồ của nhiệm vụ nằm trong sân: nhún nhẹ và có quầng sáng dưới chân để người chơi nhận ra từ xa.
/// </summary>
public class MissionItem : StandMonoBehaviour
{
    [SerializeField] protected SpriteRenderer _Renderer;
    [SerializeField] protected SpriteRenderer _Glow;
    [SerializeField] protected float _BobHeight = .16f;
    [SerializeField] protected float _BobSpeed = 3.2f;

    // Điểm sắp xếp của người, cây, nhà nằm cao hơn chân chừng này
    private const float SORT_OFFSET = 0.95f;

    private float _Time;
    private Vector3 _GlowScale = Vector3.one;

    protected override void Awake()
    {
        base.Awake();
        if (this._Glow != null) this._GlowScale = this._Glow.transform.localScale;
    }

    public virtual void Show(Sprite sprite, float height, Vector2 position)
    {
        // Trục sắp xếp là y + z: nâng z lên cho món đồ được sắp theo chân như người và cây (đứng trước thì che, đứng sau thì bị che)
        this.transform.position = new Vector3(position.x, position.y, SORT_OFFSET);
        this._Renderer.sprite = sprite;
        this._Renderer.transform.localScale = Vector3.one * GetScale(sprite, height);
        this._Time = 0f;

        this.gameObject.SetActive(true);
    }

    public virtual void Hide() => this.gameObject.SetActive(false);

    protected virtual void Update()
    {
        this._Time += Time.deltaTime;

        float wave = Mathf.Sin(this._Time * this._BobSpeed);
        float half = this._Renderer.sprite != null
            ? this._Renderer.sprite.bounds.extents.y * this._Renderer.transform.localScale.y
            : .5f;

        this._Renderer.transform.localPosition = new Vector3(0f, half + this._BobHeight * (.5f + .5f * wave), 0f);

        if (this._Glow != null)
            this._Glow.transform.localScale = this._GlowScale * (1f + .08f * wave);
    }

    public static float GetScale(Sprite sprite, float height)
    {
        return sprite == null ? 1f : height / Mathf.Max(.01f, sprite.bounds.size.y);
    }
}
